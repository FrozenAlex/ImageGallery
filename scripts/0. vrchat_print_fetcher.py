#!/usr/bin/env python3
"""
VRChat Print & Photo Fetcher

Logs into the VRChat API with your account, handles 2FA (authenticator app,
email code, or recovery code), then fetches and downloads:
  - Prints (the in-game "Print" camera feature) - via /prints/user/{id}
  - Gallery photos (regular photos uploaded to your online Photo Gallery)
    - via /files?tag=gallery, since VRChat has no separate "photos"
    endpoint; gallery uploads are stored as generic tagged Files.

Both lists are paginated past VRChat's default 10-item-per-page cap.

Note: gallery photos only include ones that were actually uploaded to your
VRChat account (e.g. via the in-game camera's share/upload action).
Screenshots that only exist locally on your PC were never sent to VRChat's
servers and can't be fetched through this or any API.

This uses VRChat's API directly (not an official, documented API - see
https://vrchat.community/ for the community-maintained reference). Per
VRChat's stated API guidelines: don't hammer the API, and be aware
endpoints can change without notice. This script only touches your own
account's data (login, your own prints, your own gallery), nothing else.

Usage:
    pip install requests
    python vrchat_print_fetcher.py

You will need:
    - Your VRChat username/email and password
    - Your 2FA code when prompted (authenticator app or emailed code)
"""

import base64
import json
import os
import queue
import re
import threading
import time
import tkinter as tk
import urllib.parse
from tkinter import filedialog, messagebox, simpledialog, ttk

import requests

API_BASE = "https://api.vrchat.cloud/api/1"

# VRChat requires a descriptive User-Agent identifying your application and
# a way to contact you, or requests may be rejected with 403. Fill in real
# contact info before using this for anything beyond quick personal testing.
DEFAULT_USER_AGENT = "PhotoAtlasPrintFetcher/1.0 (contact: you@example.com)"

TWO_FACTOR_ENDPOINTS = {
    "totp": "auth/twofactorauth/totp/verify",
    "emailOtp": "auth/twofactorauth/emailotp/verify",
    # Recovery-code verification endpoint per community docs; less
    # exercised than totp/emailOtp, double check if VRChat changes this.
    "otp": "auth/twofactorauth/otp/verify",
}

TWO_FACTOR_LABELS = {
    "totp": "Authenticator app (TOTP) code",
    "emailOtp": "Emailed verification code",
    "otp": "Recovery code",
}


class VRChatAuthError(Exception):
    """Raised for login/auth failures (bad credentials, bad 2FA code, etc.)."""


class VRChatApiError(Exception):
    """Raised for other API-level failures (rate limited, server error, etc.)."""


class VRChatClient:
    """Thin wrapper around the bits of the VRChat API this tool needs:
    login, 2FA verification, listing own prints, and downloading files.
    Holds an authenticated requests.Session (cookies persist across calls).
    """

    def __init__(self, user_agent):
        self.session = requests.Session()
        self.session.headers.update({"User-Agent": user_agent})
        self.current_user_id = None
        self.display_name = None

    # -- Auth -------------------------------------------------------------

    def begin_login(self, username, password):
        """
        Performs the initial login call. Returns a list of required 2FA
        method names (e.g. ["totp"], ["emailOtp"]), or an empty list if
        login completed without needing 2FA (e.g. a previously trusted
        session cookie is still valid).
        """
        # VRChat expects the username/password percent-encoded before
        # base64-encoding for the Basic auth header (handles special
        # characters safely).
        user_enc = urllib.parse.quote(username, safe="")
        pass_enc = urllib.parse.quote(password, safe="")
        token = base64.b64encode(f"{user_enc}:{pass_enc}".encode()).decode()

        resp = self.session.get(
            f"{API_BASE}/auth/user",
            headers={"Authorization": f"Basic {token}"},
            timeout=20,
        )
        self._check_status(resp)
        data = resp.json()

        methods = data.get("requiresTwoFactorAuth")
        if methods:
            return methods

        # No 2FA needed - already have the full CurrentUser object.
        self._store_current_user(data)
        return []

    def verify_two_factor(self, method, code):
        """Submit a 2FA code for the given method ('totp', 'emailOtp', 'otp')."""
        path = TWO_FACTOR_ENDPOINTS.get(method)
        if not path:
            raise VRChatAuthError(f"Unsupported 2FA method: {method}")

        resp = self.session.post(
            f"{API_BASE}/{path}", json={"code": code}, timeout=20)
        self._check_status(resp)
        data = resp.json()
        if not data.get("verified", False):
            raise VRChatAuthError("That code was not accepted. Please try again.")

        # Now that we're fully authenticated, fetch our own user info.
        resp2 = self.session.get(f"{API_BASE}/auth/user", timeout=20)
        self._check_status(resp2)
        self._store_current_user(resp2.json())

    def _store_current_user(self, data):
        user_id = data.get("id")
        if not user_id:
            raise VRChatAuthError(
                "Login appeared to succeed but no user ID was returned.")
        self.current_user_id = user_id
        self.display_name = data.get("displayName", "")

    # -- Prints -------------------------------------------------------------

    def get_own_prints_page(self, n=100, offset=0):
        """
        Fetch a single page of the logged-in user's prints. The `/prints`
        endpoint isn't documented as paginated, but VRChat's API defaults
        every list endpoint to a max of 10 results unless you pass `n`/
        `offset` explicitly - passing them here even though the community
        spec doesn't list them for this endpoint is what actually gets you
        more than 10 back.
        """
        if not self.current_user_id:
            raise VRChatAuthError("Not logged in yet.")
        resp = self.session.get(
            f"{API_BASE}/prints/user/{self.current_user_id}",
            params={"n": n, "offset": offset}, timeout=30)
        self._check_status(resp)
        prints = resp.json()
        if not isinstance(prints, list):
            raise VRChatApiError(f"Unexpected response for prints list: {prints!r}")
        return prints

    def get_own_prints_all(self, page_size=100, log_cb=None, delay_seconds=0.0):
        """
        Pages through all of the logged-in user's prints, deduplicating by
        print id. Stops when a page comes back short (normal end-of-list),
        when a page returns nothing new (meaning the API is silently
        ignoring the offset param), or after a generous safety cap of
        pages, to avoid ever looping forever against a quirky endpoint.
        """
        return self._paginate_all(
            fetch_page=lambda offset: self.get_own_prints_page(page_size, offset),
            get_id=lambda item: item.get("id"),
            page_size=page_size, log_cb=log_cb, delay_seconds=delay_seconds,
            item_label="print")

    # -- Gallery photos (regular Photos, distinct from Prints) ------------

    def get_gallery_files_page(self, n=100, offset=0):
        """
        Fetch a page of the logged-in user's uploaded Files tagged
        "gallery" - this is what VRChat's regular in-game Photo Gallery
        feature uploads to when you share/upload a photo (as opposed to
        Prints, which have their own dedicated endpoint). There is no
        separate "photos" endpoint; photos live in the generic Files API.
        """
        resp = self.session.get(
            f"{API_BASE}/files", params={"tag": "gallery", "n": n, "offset": offset},
            timeout=30)
        self._check_status(resp)
        files = resp.json()
        if not isinstance(files, list):
            raise VRChatApiError(f"Unexpected response for files list: {files!r}")
        return files

    def get_gallery_files_all(self, page_size=100, log_cb=None, delay_seconds=0.0):
        return self._paginate_all(
            fetch_page=lambda offset: self.get_gallery_files_page(page_size, offset),
            get_id=lambda item: item.get("id"),
            page_size=page_size, log_cb=log_cb, delay_seconds=delay_seconds,
            item_label="gallery photo")

    def _paginate_all(self, fetch_page, get_id, page_size, log_cb, delay_seconds,
                       item_label, max_pages=200):
        def log(msg):
            if log_cb:
                log_cb(msg)

        seen_ids = set()
        results = []
        offset = 0

        for page_num in range(max_pages):
            page = fetch_page(offset)
            new_items = [item for item in page if get_id(item) not in seen_ids]

            log(f"Fetched page at offset {offset}: {len(page)} {item_label}(s), "
                f"{len(new_items)} new.")

            if not page:
                break  # normal end of list

            for item in new_items:
                seen_ids.add(get_id(item))
                results.append(item)

            if not new_items:
                # The API returned the same items again despite a different
                # offset - it's ignoring our pagination params. Stop here
                # rather than looping forever re-fetching the same page.
                log("No new items on this page - server may be ignoring "
                    "pagination params, stopping.")
                break

            if len(page) < page_size:
                break  # short page = end of list

            offset += page_size
            if delay_seconds > 0:
                time.sleep(delay_seconds)
        else:
            log(f"Hit the {max_pages}-page safety cap - stopping early. "
                f"If you have more {item_label}s than this, let me know and "
                f"I'll raise the cap.")

        return results

    def download_file(self, url, dest_path):
        resp = self.session.get(url, timeout=60, stream=True)
        self._check_status(resp)
        with open(dest_path, "wb") as f:
            for chunk in resp.iter_content(chunk_size=65536):
                if chunk:
                    f.write(chunk)

    # -- Helpers -------------------------------------------------------------

    def _check_status(self, resp):
        if resp.status_code == 401:
            raise VRChatAuthError(
                "401 Unauthorized - invalid username/password, or your "
                "session expired. Try logging in again.")
        if resp.status_code == 403:
            raise VRChatApiError(
                "403 Forbidden - VRChat rejected this request. This often "
                "means the User-Agent header needs to look like a real "
                "app with contact info; edit DEFAULT_USER_AGENT or the "
                "User-Agent field in the GUI.")
        if resp.status_code == 429:
            raise VRChatApiError(
                "429 Too Many Requests - you're being rate limited. "
                "Wait a bit before trying again.")
        try:
            resp.raise_for_status()
        except requests.HTTPError as e:
            raise VRChatApiError(f"API error: {e}") from e


def sanitize_filename(name):
    name = re.sub(r'[<>:"/\\|?*]', "_", name)
    return name.strip() or "file"


def build_print_filename(print_obj, index):
    """Build a stable, readable filename for a print's downloaded image."""
    print_id = print_obj.get("id", f"print_{index:04d}")
    timestamp = print_obj.get("timestamp") or print_obj.get("createdAt") or ""
    timestamp = timestamp.replace(":", "-")  # keep filesystem-safe
    base = f"{index:04d}_{timestamp}_{print_id}" if timestamp else f"{index:04d}_{print_id}"
    return sanitize_filename(base) + ".png"


def get_best_file_version(file_obj):
    """
    Given a VRChat File object (as returned by GET /files), return the
    download URL and extension for its most recent, non-deleted, complete
    version. Returns (url, extension) or (None, None) if nothing usable.
    """
    versions = file_obj.get("versions") or []
    usable = [
        v for v in versions
        if not v.get("deleted") and (v.get("file") or {}).get("url")
        and v.get("status", "complete") == "complete"
    ]
    if not usable:
        return None, None
    best = max(usable, key=lambda v: v.get("version", 0))
    url = best["file"]["url"]
    file_name = best["file"].get("fileName", "")
    ext = os.path.splitext(file_name)[1] if file_name else ""
    if not ext:
        # Fall back to the File object's mimeType, images downloaded via
        # this endpoint often don't carry an extension in fileName.
        mime = (file_obj.get("mimeType") or "").lower()
        ext = {"image/png": ".png", "image/jpeg": ".jpg", "image/webp": ".webp"}.get(mime, ".png")
    return url, ext


def build_gallery_filename(file_obj, index, ext):
    file_id = file_obj.get("id", f"file_{index:04d}")
    name = file_obj.get("name") or ""
    base = f"{index:04d}_{file_id}" + (f"_{sanitize_filename(name)}" if name else "")
    return sanitize_filename(base) + ext


def _download_items(client, items, output_folder, delay_seconds,
                     build_filename, get_url_and_ext, build_manifest_entry,
                     progress_cb, log_cb, kind_label):
    def log(msg):
        if log_cb:
            log_cb(msg)

    os.makedirs(output_folder, exist_ok=True)
    total = len(items)
    manifest = []
    downloaded = 0
    skipped = 0

    for i, item in enumerate(items):
        url, ext = get_url_and_ext(item)
        filename = build_filename(item, i, ext)
        dest_path = os.path.join(output_folder, filename)

        manifest.append(build_manifest_entry(item, filename))

        if not url:
            log(f"[{i + 1}/{total}] {filename}: no downloadable file found, skipping.")
            skipped += 1
        elif os.path.exists(dest_path):
            log(f"[{i + 1}/{total}] {filename}: already downloaded, skipping.")
            skipped += 1
        else:
            log(f"[{i + 1}/{total}] Downloading {filename}...")
            client.download_file(url, dest_path)
            downloaded += 1

        if progress_cb:
            progress_cb(i + 1, total)
        if delay_seconds > 0 and i < total - 1:
            time.sleep(delay_seconds)

    manifest_path = os.path.join(output_folder, f"{kind_label}_manifest.json")
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2)
    log(f"Wrote {manifest_path}")
    log(f"{kind_label.capitalize()}: downloaded {downloaded}, skipped {skipped} "
        f"(of {total} total).")

    return downloaded, skipped


def fetch_and_download_prints(client, output_folder, delay_seconds,
                               progress_cb=None, log_cb=None):
    """
    Fetches ALL of the logged-in user's prints (paginating past the
    default 10-item cap) and downloads each one's image to output_folder.
    Skips files that already exist (safe to re-run).
    Returns (downloaded_count, skipped_count).
    """
    def log(msg):
        if log_cb:
            log_cb(msg)

    log("Fetching print list (paginating)...")
    prints = client.get_own_prints_all(log_cb=log_cb)
    log(f"Found {len(prints)} print(s) total.")

    return _download_items(
        client, prints, output_folder, delay_seconds,
        build_filename=lambda p, i, ext=None: build_print_filename(p, i),
        get_url_and_ext=lambda p: ((p.get("files") or {}).get("image"), None),
        build_manifest_entry=lambda p, filename: {
            "id": p.get("id"),
            "note": p.get("note"),
            "timestamp": p.get("timestamp"),
            "worldName": p.get("worldName"),
            "file": filename,
        },
        progress_cb=progress_cb, log_cb=log_cb, kind_label="prints")


def fetch_and_download_gallery_photos(client, output_folder, delay_seconds,
                                       progress_cb=None, log_cb=None):
    """
    Fetches ALL of the logged-in user's uploaded Gallery photos (Files
    tagged "gallery") and downloads each one. Note: this only covers
    photos that were uploaded to your online VRChat Gallery (e.g. via the
    in-game camera's share/upload action) - screenshots that only ever
    existed locally on your PC were never sent to VRChat's servers and
    can't be fetched this way.
    Returns (downloaded_count, skipped_count).
    """
    def log(msg):
        if log_cb:
            log_cb(msg)

    log("Fetching gallery photo list (paginating)...")
    files = client.get_gallery_files_all(log_cb=log_cb)
    log(f"Found {len(files)} gallery photo(s) total.")

    def get_url_and_ext(file_obj):
        return get_best_file_version(file_obj)

    return _download_items(
        client, files, output_folder, delay_seconds,
        build_filename=lambda f, i, ext: build_gallery_filename(f, i, ext or ".png"),
        get_url_and_ext=get_url_and_ext,
        build_manifest_entry=lambda f, filename: {
            "id": f.get("id"),
            "name": f.get("name"),
            "ownerId": f.get("ownerId"),
            "file": filename,
        },
        progress_cb=progress_cb, log_cb=log_cb, kind_label="gallery_photos")


# ---------------------------------------------------------------------------
# GUI
# ---------------------------------------------------------------------------

class TwoFactorDialog(simpledialog.Dialog):
    """Modal dialog prompting for a 2FA code, with a method chooser if more
    than one method is available."""

    def __init__(self, parent, methods):
        self.methods = methods
        self.selected_method = tk.StringVar(value=methods[0])
        self.code_var = tk.StringVar()
        self.result_code = None
        self.result_method = None
        super().__init__(parent, title="VRChat Two-Factor Authentication")

    def body(self, master):
        row = 0
        if len(self.methods) > 1:
            ttk.Label(master, text="Verification method:").grid(
                row=row, column=0, sticky="w", pady=4)
            method_menu = ttk.OptionMenu(
                master, self.selected_method, self.methods[0], *self.methods,
                command=lambda _=None: None)
            method_menu.grid(row=row, column=1, sticky="ew", pady=4)
            row += 1
        else:
            self.selected_method.set(self.methods[0])

        label_text = TWO_FACTOR_LABELS.get(self.methods[0], "2FA code")
        ttk.Label(master, text=f"{label_text}:").grid(
            row=row, column=0, sticky="w", pady=4)
        entry = ttk.Entry(master, textvariable=self.code_var)
        entry.grid(row=row, column=1, sticky="ew", pady=4)
        return entry

    def apply(self):
        self.result_code = self.code_var.get().strip()
        self.result_method = self.selected_method.get()


class PrintFetcherApp:
    def __init__(self, root):
        self.root = root
        self.root.title("VRChat Print Fetcher")
        self.root.geometry("640x520")
        self.root.minsize(560, 440)

        self.username = tk.StringVar()
        self.password = tk.StringVar()
        self.user_agent = tk.StringVar(value=DEFAULT_USER_AGENT)
        self.output_folder = tk.StringVar()
        self.delay_seconds = tk.StringVar(value="1.0")
        self.status_text = tk.StringVar(value="Not logged in.")
        self.fetch_prints = tk.BooleanVar(value=True)
        self.fetch_photos = tk.BooleanVar(value=True)

        self.client = None
        self._log_queue = queue.Queue()
        self._worker_thread = None

        self._build_ui()
        self.root.after(100, self._poll_log_queue)

    def _build_ui(self):
        pad = {"padx": 8, "pady": 6}

        frame_login = ttk.LabelFrame(self.root, text="Login")
        frame_login.pack(fill="x", **pad)

        ttk.Label(frame_login, text="Username/Email:").grid(row=0, column=0, sticky="w")
        ttk.Entry(frame_login, textvariable=self.username).grid(
            row=0, column=1, sticky="ew", padx=4)

        ttk.Label(frame_login, text="Password:").grid(row=1, column=0, sticky="w")
        ttk.Entry(frame_login, textvariable=self.password, show="*").grid(
            row=1, column=1, sticky="ew", padx=4)

        ttk.Label(frame_login, text="User-Agent:").grid(row=2, column=0, sticky="w")
        ttk.Entry(frame_login, textvariable=self.user_agent).grid(
            row=2, column=1, sticky="ew", padx=4)

        frame_login.columnconfigure(1, weight=1)

        self.login_button = ttk.Button(
            frame_login, text="Log In", command=self._on_login_clicked)
        self.login_button.grid(row=3, column=0, columnspan=2, pady=6)

        frame_fetch = ttk.LabelFrame(self.root, text="Fetch")
        frame_fetch.pack(fill="x", **pad)

        ttk.Label(frame_fetch, text="Output folder:").grid(row=0, column=0, sticky="w")
        ttk.Entry(frame_fetch, textvariable=self.output_folder).grid(
            row=0, column=1, sticky="ew", padx=4)
        ttk.Button(frame_fetch, text="Browse...", command=self._pick_output).grid(
            row=0, column=2)

        ttk.Label(frame_fetch, text="Delay between downloads (sec):").grid(
            row=1, column=0, sticky="w")
        ttk.Entry(frame_fetch, textvariable=self.delay_seconds, width=8).grid(
            row=1, column=1, sticky="w", padx=4)

        frame_types = ttk.Frame(frame_fetch)
        frame_types.grid(row=2, column=0, columnspan=3, sticky="w", pady=4)
        ttk.Checkbutton(frame_types, text="Prints", variable=self.fetch_prints).pack(
            side="left", padx=(0, 16))
        ttk.Checkbutton(
            frame_types, text="Gallery photos", variable=self.fetch_photos
        ).pack(side="left")

        frame_fetch.columnconfigure(1, weight=1)

        self.fetch_button = ttk.Button(
            frame_fetch, text="Fetch & Download",
            command=self._on_fetch_clicked, state="disabled")
        self.fetch_button.grid(row=3, column=0, columnspan=3, pady=6)

        frame_status = ttk.Frame(self.root)
        frame_status.pack(fill="x", **pad)
        ttk.Label(frame_status, textvariable=self.status_text).pack(side="left")

        self.progress = ttk.Progressbar(self.root, orient="horizontal", mode="determinate")
        self.progress.pack(fill="x", **pad)

        frame_log = ttk.LabelFrame(self.root, text="Log")
        frame_log.pack(fill="both", expand=True, **pad)

        self.log_widget = tk.Text(frame_log, height=14, state="disabled", wrap="word")
        log_scroll = ttk.Scrollbar(frame_log, orient="vertical", command=self.log_widget.yview)
        self.log_widget.configure(yscrollcommand=log_scroll.set)
        self.log_widget.pack(side="left", fill="both", expand=True)
        log_scroll.pack(side="right", fill="y")

    def _pick_output(self):
        folder = filedialog.askdirectory(title="Select output folder for downloaded prints")
        if folder:
            self.output_folder.set(folder)

    def _append_log(self, message):
        self._log_queue.put(message)

    def _poll_log_queue(self):
        try:
            while True:
                message = self._log_queue.get_nowait()
                self.log_widget.configure(state="normal")
                self.log_widget.insert("end", message + "\n")
                self.log_widget.see("end")
                self.log_widget.configure(state="disabled")
        except queue.Empty:
            pass
        self.root.after(100, self._poll_log_queue)

    # -- Login flow -------------------------------------------------------------

    def _on_login_clicked(self):
        username = self.username.get().strip()
        password = self.password.get()
        user_agent = self.user_agent.get().strip() or DEFAULT_USER_AGENT

        if not username or not password:
            messagebox.showerror("Error", "Please enter both username and password.")
            return

        if self._worker_thread and self._worker_thread.is_alive():
            return

        self.login_button.configure(state="disabled")
        self.status_text.set("Logging in...")

        self._worker_thread = threading.Thread(
            target=self._run_login, args=(username, password, user_agent), daemon=True)
        self._worker_thread.start()

    def _run_login(self, username, password, user_agent):
        try:
            self.client = VRChatClient(user_agent)
            methods = self.client.begin_login(username, password)

            if methods:
                self._append_log(f"2FA required: {', '.join(methods)}")
                # Must run the modal dialog on the main thread.
                result = {}
                done = threading.Event()

                def ask():
                    dialog = TwoFactorDialog(self.root, methods)
                    result["code"] = dialog.result_code
                    result["method"] = dialog.result_method
                    done.set()

                self.root.after(0, ask)
                done.wait()

                if not result.get("code"):
                    self._append_log("2FA cancelled.")
                    self.status_text.set("Login cancelled.")
                    return

                self.client.verify_two_factor(result["method"], result["code"])

            self._append_log(
                f"Logged in as {self.client.display_name} "
                f"(userId: {self.client.current_user_id})")
            self.status_text.set(f"Logged in as {self.client.display_name}.")
            self.fetch_button.configure(state="normal")

        except (VRChatAuthError, VRChatApiError) as exc:
            self._append_log(f"Login failed: {exc}")
            self.status_text.set("Login failed - see log.")
            messagebox.showerror("Login failed", str(exc))
        except Exception as exc:  # noqa: BLE001
            self._append_log(f"Unexpected error: {exc}")
            self.status_text.set("Login failed - see log.")
            messagebox.showerror("Unexpected error", str(exc))
        finally:
            self.login_button.configure(state="normal")

    # -- Fetch flow -------------------------------------------------------------

    def _on_fetch_clicked(self):
        if not self.client or not self.client.current_user_id:
            messagebox.showerror("Error", "Please log in first.")
            return

        output_folder = self.output_folder.get().strip()
        if not output_folder:
            messagebox.showerror("Error", "Please choose an output folder.")
            return

        if not self.fetch_prints.get() and not self.fetch_photos.get():
            messagebox.showerror("Error", "Select at least one of Prints / Gallery photos.")
            return

        try:
            delay = float(self.delay_seconds.get())
        except ValueError:
            delay = 1.0

        if self._worker_thread and self._worker_thread.is_alive():
            return

        self.fetch_button.configure(state="disabled")
        self.status_text.set("Fetching...")
        self.progress.configure(value=0, maximum=100)

        self._worker_thread = threading.Thread(
            target=self._run_fetch, args=(output_folder, delay), daemon=True)
        self._worker_thread.start()

    def _run_fetch(self, output_folder, delay):
        def progress_cb(done, total):
            self.progress.configure(maximum=max(total, 1), value=done)

        def log_cb(msg):
            self._append_log(msg)

        totals = {"downloaded": 0, "skipped": 0}
        try:
            if self.fetch_prints.get():
                self.status_text.set("Fetching prints...")
                d, s = fetch_and_download_prints(
                    self.client, os.path.join(output_folder, "prints"), delay,
                    progress_cb=progress_cb, log_cb=log_cb)
                totals["downloaded"] += d
                totals["skipped"] += s

            if self.fetch_photos.get():
                self.status_text.set("Fetching gallery photos...")
                d, s = fetch_and_download_gallery_photos(
                    self.client, os.path.join(output_folder, "photos"), delay,
                    progress_cb=progress_cb, log_cb=log_cb)
                totals["downloaded"] += d
                totals["skipped"] += s

            self.status_text.set(
                f"Done. Downloaded {totals['downloaded']}, skipped {totals['skipped']}.")
        except (VRChatAuthError, VRChatApiError) as exc:
            self._append_log(f"Fetch failed: {exc}")
            self.status_text.set("Fetch failed - see log.")
            messagebox.showerror("Fetch failed", str(exc))
        except Exception as exc:  # noqa: BLE001
            self._append_log(f"Unexpected error: {exc}")
            self.status_text.set("Fetch failed - see log.")
            messagebox.showerror("Unexpected error", str(exc))
        finally:
            self.fetch_button.configure(state="normal")


def main():
    root = tk.Tk()
    PrintFetcherApp(root)
    root.mainloop()


if __name__ == "__main__":
    main()
