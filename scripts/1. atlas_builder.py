#!/usr/bin/env python3
"""
Atlas Builder - VRChat Photo System

Packs a folder of images into 4096x4096 atlases, 4 images per atlas
(one per 2048x2048 quadrant), preserving aspect ratio and centering
each image in its cell. Produces atlas PNGs plus a manifest.json that
uses relative paths only (Unity/VRChat friendly).

Usage:
    python atlas_builder.py

Requires:
    pip install pillow
"""

import json
import os
import queue
import threading
import tkinter as tk
from tkinter import filedialog, messagebox, ttk

from PIL import Image

# ---------------------------------------------------------------------------
# Constants
# ---------------------------------------------------------------------------

ATLAS_SIZE = 4096
CELL_SIZE = 2048
SLOTS_PER_ATLAS = 4

# slot index -> (col, row) in a 2x2 grid, row 0 = top
SLOT_POSITIONS = {
    0: (0, 0),  # top-left
    1: (1, 0),  # top-right
    2: (0, 1),  # bottom-left
    3: (1, 1),  # bottom-right
}

SUPPORTED_EXTENSIONS = {".png", ".jpg", ".jpeg", ".webp", ".bmp"}

BACKGROUND_MODES = {
    "transparent": (0, 0, 0, 0),
    "black": (0, 0, 0, 255),
    "white": (255, 255, 255, 255),
}

ATLAS_SUBFOLDER = "atlases"
MANIFEST_NAME = "manifest.json"


# ---------------------------------------------------------------------------
# Core packing logic (no GUI dependency, importable/testable on its own)
# ---------------------------------------------------------------------------

SORT_FIELDS = ("name", "date")
SORT_ORDERS = ("asc", "desc")


def find_source_images(input_folder, sort_by="name", order="asc"):
    """
    Return a sorted list of absolute paths to supported images in
    input_folder.

    sort_by: "name" (case-insensitive filename) or "date" (file
             modification time - the most reliable cross-platform proxy
             for "when this photo was taken/added", since true creation
             time isn't consistently available on all OSes).
    order:   "asc" or "desc"
    """
    if sort_by not in SORT_FIELDS:
        raise ValueError(f"Unknown sort_by: {sort_by!r} (expected one of {SORT_FIELDS})")
    if order not in SORT_ORDERS:
        raise ValueError(f"Unknown order: {order!r} (expected one of {SORT_ORDERS})")

    files = []
    for name in os.listdir(input_folder):
        ext = os.path.splitext(name)[1].lower()
        if ext in SUPPORTED_EXTENSIONS:
            files.append(os.path.join(input_folder, name))

    if sort_by == "name":
        key = lambda p: os.path.basename(p).lower()
    else:  # "date"
        key = lambda p: os.path.getmtime(p)

    files.sort(key=key, reverse=(order == "desc"))
    return files


def fit_image_into_cell(img, cell_size, background_rgba):
    """
    Resize `img` to fit within cell_size x cell_size, preserving aspect
    ratio (no stretching), and center it on a cell_size x cell_size
    background of the given RGBA color/alpha.
    """
    img = img.convert("RGBA")
    src_w, src_h = img.size
    if src_w == 0 or src_h == 0:
        raise ValueError("Source image has zero width or height")

    scale = min(cell_size / src_w, cell_size / src_h)
    new_w = max(1, round(src_w * scale))
    new_h = max(1, round(src_h * scale))
    resized = img.resize((new_w, new_h), Image.LANCZOS)

    cell = Image.new("RGBA", (cell_size, cell_size), background_rgba)
    offset_x = (cell_size - new_w) // 2
    offset_y = (cell_size - new_h) // 2
    cell.alpha_composite(resized, (offset_x, offset_y))
    return cell


def chunk_list(items, size):
    for i in range(0, len(items), size):
        yield items[i:i + size]


def build_atlases(input_folder, output_folder, background_mode,
                   sort_by="name", order="asc",
                   progress_cb=None, log_cb=None):
    """
    Build atlases from all supported images in input_folder, writing
    results into output_folder/atlases/ and output_folder/manifest.json.

    sort_by/order control the order images are assigned to slots (and
    therefore atlas/slot index) - see find_source_images().
    progress_cb(current, total) and log_cb(message) are optional callbacks
    for GUI feedback. Returns the manifest dict that was written.
    """
    if background_mode not in BACKGROUND_MODES:
        raise ValueError(f"Unknown background mode: {background_mode}")
    background_rgba = BACKGROUND_MODES[background_mode]

    def log(msg):
        if log_cb:
            log_cb(msg)

    source_paths = find_source_images(input_folder, sort_by=sort_by, order=order)
    if not source_paths:
        raise ValueError("No supported images found in input folder "
                          f"(looked for {sorted(SUPPORTED_EXTENSIONS)})")

    log(f"Found {len(source_paths)} source image(s). "
        f"Sorted by {sort_by} ({order}ending).")

    atlases_dir = os.path.join(output_folder, ATLAS_SUBFOLDER)
    os.makedirs(atlases_dir, exist_ok=True)

    manifest = {
        "atlas_size": ATLAS_SIZE,
        "cell_size": CELL_SIZE,
        "slots_per_atlas": SLOTS_PER_ATLAS,
        "background_mode": background_mode,
        "sort_by": sort_by,
        "sort_order": order,
        "atlases": [],
    }

    groups = list(chunk_list(source_paths, SLOTS_PER_ATLAS))
    total = len(source_paths)
    done = 0

    for atlas_index, group in enumerate(groups):
        atlas_img = Image.new("RGBA", (ATLAS_SIZE, ATLAS_SIZE), background_rgba)
        slot_entries = []

        for slot_index in range(SLOTS_PER_ATLAS):
            if slot_index < len(group):
                src_path = group[slot_index]
                log(f"Atlas {atlas_index:03d} slot {slot_index}: "
                    f"{os.path.basename(src_path)}")
                with Image.open(src_path) as src_img:
                    cell = fit_image_into_cell(src_img, CELL_SIZE, background_rgba)
                col, row = SLOT_POSITIONS[slot_index]
                atlas_img.alpha_composite(cell, (col * CELL_SIZE, row * CELL_SIZE))
                slot_entries.append({
                    "index": slot_index,
                    "source": os.path.basename(src_path),
                })
                done += 1
                if progress_cb:
                    progress_cb(done, total)
            else:
                # empty slot, leave as background
                slot_entries.append({"index": slot_index, "source": None})

        atlas_filename = f"atlas_{atlas_index:03d}.png"
        atlas_path = os.path.join(atlases_dir, atlas_filename)

        # atlases with a "black"/"white" background don't need an alpha
        # channel; keep RGBA only for transparent mode to keep files smaller
        if background_mode == "transparent":
            atlas_img.save(atlas_path)
        else:
            atlas_img.convert("RGB").save(atlas_path)

        manifest["atlases"].append({
            # relative path only, as required for Unity/VRChat portability
            "file": f"{ATLAS_SUBFOLDER}/{atlas_filename}",
            "slots": slot_entries,
        })
        log(f"Wrote {atlas_path}")

    manifest_path = os.path.join(output_folder, MANIFEST_NAME)
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2)
    log(f"Wrote manifest: {manifest_path}")
    log(f"Done. {len(groups)} atlas(es) for {total} image(s).")

    return manifest


# ---------------------------------------------------------------------------
# GUI
# ---------------------------------------------------------------------------

class AtlasBuilderApp:
    def __init__(self, root):
        self.root = root
        self.root.title("VRChat Photo Atlas Builder")
        self.root.geometry("640x480")
        self.root.minsize(560, 420)

        self.input_folder = tk.StringVar()
        self.output_folder = tk.StringVar()
        self.background_mode = tk.StringVar(value="transparent")
        self.sort_by = tk.StringVar(value="name")
        self.sort_order = tk.StringVar(value="asc")
        self.status_text = tk.StringVar(value="Ready.")

        self._log_queue = queue.Queue()
        self._build_thread = None

        self._build_ui()
        self.root.after(100, self._poll_log_queue)

    def _build_ui(self):
        pad = {"padx": 8, "pady": 6}

        frame_io = ttk.Frame(self.root)
        frame_io.pack(fill="x", **pad)

        ttk.Label(frame_io, text="Input folder:").grid(row=0, column=0, sticky="w")
        ttk.Entry(frame_io, textvariable=self.input_folder).grid(
            row=0, column=1, sticky="ew", padx=4)
        ttk.Button(frame_io, text="Browse...", command=self._pick_input).grid(
            row=0, column=2)

        ttk.Label(frame_io, text="Output folder:").grid(row=1, column=0, sticky="w")
        ttk.Entry(frame_io, textvariable=self.output_folder).grid(
            row=1, column=1, sticky="ew", padx=4)
        ttk.Button(frame_io, text="Browse...", command=self._pick_output).grid(
            row=1, column=2)

        frame_io.columnconfigure(1, weight=1)

        frame_bg = ttk.LabelFrame(self.root, text="Background mode")
        frame_bg.pack(fill="x", **pad)
        for mode in ("transparent", "black", "white"):
            ttk.Radiobutton(
                frame_bg, text=mode.capitalize(), value=mode,
                variable=self.background_mode,
            ).pack(side="left", padx=12, pady=4)

        frame_sort = ttk.LabelFrame(self.root, text="Slot order")
        frame_sort.pack(fill="x", **pad)

        sort_by_frame = ttk.Frame(frame_sort)
        sort_by_frame.pack(fill="x", pady=2)
        ttk.Label(sort_by_frame, text="Sort by:").pack(side="left", padx=(4, 8))
        ttk.Radiobutton(
            sort_by_frame, text="Name", value="name",
            variable=self.sort_by).pack(side="left", padx=8)
        ttk.Radiobutton(
            sort_by_frame, text="Date modified", value="date",
            variable=self.sort_by).pack(side="left", padx=8)

        sort_order_frame = ttk.Frame(frame_sort)
        sort_order_frame.pack(fill="x", pady=2)
        ttk.Label(sort_order_frame, text="Order:").pack(side="left", padx=(4, 8))
        ttk.Radiobutton(
            sort_order_frame, text="Ascending", value="asc",
            variable=self.sort_order).pack(side="left", padx=8)
        ttk.Radiobutton(
            sort_order_frame, text="Descending", value="desc",
            variable=self.sort_order).pack(side="left", padx=8)

        frame_build = ttk.Frame(self.root)
        frame_build.pack(fill="x", **pad)
        self.build_button = ttk.Button(
            frame_build, text="Build Atlases", command=self._on_build_clicked)
        self.build_button.pack(side="left")
        ttk.Label(frame_build, textvariable=self.status_text).pack(
            side="left", padx=12)

        self.progress = ttk.Progressbar(self.root, orient="horizontal",
                                         mode="determinate")
        self.progress.pack(fill="x", **pad)

        frame_log = ttk.LabelFrame(self.root, text="Log")
        frame_log.pack(fill="both", expand=True, **pad)

        self.log_widget = tk.Text(frame_log, height=12, state="disabled",
                                   wrap="word")
        log_scroll = ttk.Scrollbar(frame_log, orient="vertical",
                                    command=self.log_widget.yview)
        self.log_widget.configure(yscrollcommand=log_scroll.set)
        self.log_widget.pack(side="left", fill="both", expand=True)
        log_scroll.pack(side="right", fill="y")

    def _pick_input(self):
        folder = filedialog.askdirectory(title="Select input image folder")
        if folder:
            self.input_folder.set(folder)

    def _pick_output(self):
        folder = filedialog.askdirectory(title="Select output folder")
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

    def _on_build_clicked(self):
        input_folder = self.input_folder.get().strip()
        output_folder = self.output_folder.get().strip()

        if not input_folder or not os.path.isdir(input_folder):
            messagebox.showerror("Error", "Please choose a valid input folder.")
            return
        if not output_folder:
            messagebox.showerror("Error", "Please choose an output folder.")
            return

        if self._build_thread and self._build_thread.is_alive():
            return

        self.build_button.configure(state="disabled")
        self.status_text.set("Building...")
        self.progress.configure(value=0, maximum=100)

        self._build_thread = threading.Thread(
            target=self._run_build,
            args=(input_folder, output_folder, self.background_mode.get(),
                  self.sort_by.get(), self.sort_order.get()),
            daemon=True,
        )
        self._build_thread.start()

    def _run_build(self, input_folder, output_folder, background_mode,
                    sort_by, sort_order):
        def progress_cb(done, total):
            self.progress.configure(maximum=max(total, 1), value=done)

        def log_cb(msg):
            self._append_log(msg)

        try:
            build_atlases(input_folder, output_folder, background_mode,
                           sort_by=sort_by, order=sort_order,
                           progress_cb=progress_cb, log_cb=log_cb)
            self.status_text.set("Done.")
        except Exception as exc:  # noqa: BLE001
            self._append_log(f"ERROR: {exc}")
            self.status_text.set("Failed - see log.")
            messagebox.showerror("Build failed", str(exc))
        finally:
            self.build_button.configure(state="normal")


def main():
    root = tk.Tk()
    AtlasBuilderApp(root)
    root.mainloop()


if __name__ == "__main__":
    main()
