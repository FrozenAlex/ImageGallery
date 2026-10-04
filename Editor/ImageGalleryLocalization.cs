/*
 * ImageGallery — Share editor language preferences with Modular Avatar.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using nadena.dev.ndmf.localization;
using nadena.dev.ndmf.ui;

namespace ImageGalleryTools
{
    // Shares the persisted editor language and selector used by Modular Avatar.
    [InitializeOnLoad]
    internal static class ImageGalleryLocalization
    {
        internal static readonly Dictionary<string, (string ja, string ru)> Translations = new Dictionary<string, (string ja, string ru)>
        {
            { "ImageGallery created", ("ImageGalleryを作成しました", "ImageGallery создана") },
            { "The template needs the positioning preview mesh under its EditorOnly helper.", ("テンプレートにはEditorOnlyヘルパーの子として配置確認用のプレビューメッシュが必要です。", "В шаблоне нужна сетка предпросмотра внутри вспомогательного объекта с тегом EditorOnly.") },
            { "In the Hierarchy, drag and drop \"{0}\" onto your avatar's root GameObject.\n\nPosition the gallery if it is out of view.", ("Hierarchyで「{0}」をアバターのルートGameObjectにドラッグ＆ドロップしてください。\n\nギャラリーが見えない場合は、位置を調整してください。", "В окне Hierarchy перетащите «{0}» на корневой GameObject вашего аватара.\n\nЕсли галерею не видно, переместите её.") },
            { "OK", ("OK", "ОК") },
            { "Images per atlas", ("アトラスごとの画像数", "Изображений в атласе") },
            { "Counting images...", ("画像を数えています...", "Подсчёт изображений...") },
            { "Choose an existing image folder to see estimates.", ("推定値を表示するには、既存の画像フォルダーを選択してください。", "Выберите существующую папку с изображениями для расчёта.") },
            { "Could not read the image folder for estimation.", ("推定のために画像フォルダーを読み取れませんでした。", "Не удалось прочитать папку с изображениями для расчёта.") },
            { "Restoring saved SDK session...", ("保存済みSDKセッションを復元中...", "Восстановление сохранённой сессии SDK...") },
            { "Could not restore the saved SDK session. Sign in through the SDK, then return here.", ("保存済みSDKセッションを復元できませんでした。SDKでログインしてから、ここに戻ってください。", "Не удалось восстановить сохранённую сессию SDK. Войдите через SDK и вернитесь сюда.") },
            { "Include subfolders", ("サブフォルダーを含める", "Включать подпапки") },
            { "Atlas size", ("アトラスサイズ", "Размер атласа") },
            { "Unity texture compression", ("Unityテクスチャ圧縮", "Сжатие текстур Unity") },
            { "Uncompressed", ("非圧縮", "Без сжатия") },
            { "Compressed", ("圧縮", "Сжатие") },
            { "JPEG needs a black or white background. Use PNG for transparency.", ("JPEGには黒または白の背景が必要です。透過にはPNGを使用してください。", "Для JPEG нужен чёрный или белый фон. Для прозрачности используйте PNG.") },
            { "Saving atlas {0}...", ("アトラス {0} を保存中...", "Сохранение атласа {0}...") },
            { "Manifest contains no atlases.", ("マニフェストにアトラスがありません。", "В манифесте нет атласов.") },
            { "No populated photo slots.", ("写真が配置されたスロットがありません。", "Нет заполненных слотов фотографий.") },
            { "Atlas not found: {0}", ("アトラスが見つかりません: {0}", "Атлас не найден: {0}") },
            { "Sign in to load your VRChat images.", ("ログインしてVRChat画像を読み込んでください。", "Войдите в аккаунт, чтобы загрузить изображения VRChat.") },
            { "SDK account: {0}", ("SDKアカウント: {0}", "Аккаунт SDK: {0}") },
            { "Sign in through the VRChat SDK", ("VRChat SDKからログイン", "Войти через VRChat SDK") },
            { "Sign in through the VRChat SDK.", ("VRChat SDKからログインしてください。", "Войдите через VRChat SDK.") },
            { "Open SDK account panel", ("SDKアカウント画面を開く", "Открыть аккаунт SDK") },
            { "Open VRChat SDK to sign in", ("VRChat SDKを開いてログイン", "Открыть VRChat SDK для входа") },
            { "Prints", ("プリント", "Принты") },
            { "Gallery photos", ("ギャラリー写真", "Фотографии галереи") },
            { "Load images", ("画像を読み込む", "Загрузить список") },
            { "{0} images • {1} selected", ("画像 {0}枚 • 選択 {1}枚", "Изображений: {0} • Выбрано: {1}") },
            { "All", ("すべて", "Все") },
            { "None", ("選択解除", "Снять выбор") },
            { "Load images to choose what to download.", ("画像を読み込み、ダウンロードするものを選択してください。", "Загрузите список изображений и выберите нужные.") },
            { "Print", ("プリント", "Принт") },
            { "Gallery", ("ギャラリー", "Галерея") },
            { "Download folder", ("保存先フォルダー", "Папка загрузки") },
            { "Browse", ("参照", "Обзор") },
            { "Download VRChat images", ("VRChat画像の保存先", "Папка для изображений VRChat") },
            { "Download selected ({0})", ("選択した画像をダウンロード ({0})", "Скачать выбранное ({0})") },
            { "Cancel", ("キャンセル", "Отмена") },
            { "Cancelling...", ("キャンセル中…", "Отмена…") },
            { "SDK connected. Choose a source and load images.", ("SDKに接続しました。取得元を選んで画像を読み込んでください。", "SDK подключён. Выберите источник и загрузите список.") },
            { "SDK session expired. Sign in again through the SDK account panel.", ("SDKセッションの有効期限が切れました。SDKアカウント画面から再ログインしてください。", "Сессия SDK истекла. Войдите заново через панель аккаунта SDK.") },
            { "VRChat is rate limiting requests. Wait a few minutes, then retry.", ("VRChatのリクエスト制限に達しました。数分待ってから再試行してください。", "VRChat ограничил частоту запросов. Подождите несколько минут и повторите.") },
            { "VRChat denied access to these images (403). Check your SDK account.", ("画像へのアクセスが拒否されました (403)。SDKアカウントを確認してください。", "VRChat отказал в доступе к изображениям (403). Проверьте аккаунт SDK.") },
            { "VRChat request failed (HTTP {0}). Please try again later.", ("VRChatへのリクエストに失敗しました (HTTP {0})。後でもう一度お試しください。", "Ошибка запроса VRChat (HTTP {0}). Повторите позже.") },
            { "Cancelled. Completed downloads are kept.", ("キャンセルしました。ダウンロード済みの画像は保持されます。", "Отменено. Скачанные изображения сохранены.") },
            { "Request timed out. Please try again.", ("リクエストがタイムアウトしました。再試行してください。", "Время ожидания истекло. Повторите попытку.") },
            { "Connection failed. Check your internet connection and retry.", ("接続に失敗しました。インターネット接続を確認して再試行してください。", "Ошибка подключения. Проверьте интернет и повторите.") },
            { "No downloadable images found for the selected sources.", ("選択した取得元にダウンロード可能な画像がありません。", "В выбранных источниках нет доступных изображений.") },
            { "Loaded {0} images. Select images to download.", ("画像を{0}枚読み込みました。ダウンロードする画像を選択してください。", "Найдено изображений: {0}. Выберите нужные для скачивания.") },
            { "Load images for the current SDK account first.", ("現在のSDKアカウントの画像を先に読み込んでください。", "Сначала загрузите список изображений текущего аккаунта SDK.") },
            { "Downloading {0} / {1}...", ("ダウンロード中 {0} / {1}…", "Скачивание {0} / {1}…") },
            { "Downloaded file could not be decoded as an image.", ("ダウンロードしたファイルを画像として読み込めませんでした。", "Не удалось прочитать скачанный файл как изображение.") },
            { "No preview", ("プレビューなし", "Нет превью") },
            { "Loading...", ("読み込み中…", "Загрузка…") },
            { "Choose a folder of downloaded PNG or JPEG images.", ("ダウンロード済みのPNGまたはJPEG画像のフォルダーを選択してください。", "Выберите папку со скачанными изображениями PNG или JPEG.") },
            { "Image folder", ("画像フォルダー", "Папка изображений") },
            { "New atlas folder", ("新しいアトラスフォルダー", "Новая папка атласов") },
            { "Background", ("背景", "Фон") },
            { "Transparent", ("透明", "Прозрачный") },
            { "Black", ("黒", "Чёрный") },
            { "White", ("白", "Белый") },
            { "Sort by", ("並べ替え", "Сортировать по") },
            { "Name", ("名前", "Имени") },
            { "Date modified", ("更新日時", "Дате изменения") },
            { "Descending order", ("降順", "По убыванию") },
            { "Build Atlases", ("アトラスを作成", "Создать атласы") },
            { "Cancelled. No incomplete atlas set was published.", ("キャンセルしました。未完成のアトラスは出力されていません。", "Отменено. Незавершённые атласы не сохранены в папку вывода.") },
            { "Rescan", ("再検索", "Обновить") },
            { "Remove white print border", ("プリントの白枠を削除", "Убрать белую рамку принта") },
            { "Build", ("作成", "Создать") },
            { "SDK account changed or signed out. Sign in through the SDK and load images again.", ("SDKアカウントが変更されたかログアウトしました。SDKでログインし、画像を再読み込みしてください。", "Аккаунт SDK изменён или выполнен выход. Войдите через SDK и загрузите список заново.") },
            { "Loading {0}: {1} images found...", ("{0}を読み込み中: {1}枚見つかりました…", "Загрузка: {0}. Найдено изображений: {1}…") },
            { "Unexpected image list response.", ("画像一覧の応答が不正です。", "Неожиданный ответ со списком изображений.") },
            { "Image list exceeded 20,000 records. Narrow the source and retry.", ("画像が20,000件を超えました。取得元を絞って再試行してください。", "Список превысил 20 000 записей. Сократите выбор источников и повторите.") },
            { "Image has an invalid download URL.", ("画像のダウンロードURLが無効です。", "Некорректный адрес скачивания изображения.") },
            { "Choose a new output folder so existing atlases are preserved.", ("既存アトラスを保持するため、新しい出力フォルダーを指定してください。", "Выберите новую папку вывода, чтобы сохранить существующие атласы.") },
            { "No PNG or JPEG images found in the input folder.", ("入力フォルダーにPNGまたはJPEG画像がありません。", "В папке нет изображений PNG или JPEG.") },
            { "Could not decode image: {0}", ("画像を読み込めません: {0}", "Не удалось прочитать изображение: {0}") },
            { "Packing {0}", ("配置中: {0}", "Упаковка: {0}") },
            { "Packed {0} / {1}", ("配置済み {0} / {1}", "Упаковано {0} / {1}") },
            { "Step 0. Import images from VRC", ("ステップ0. VRCから画像を取り込む", "Шаг 0. Импорт из VRC") },
            { "Step 1. Pack images on atlas", ("ステップ1. 画像をアトラスにまとめる", "Шаг 1. Создание атласов") },
            { "Step 2. Pack atlas on your avatar", ("ステップ2. アバターに追加する", "Шаг 2. Добавление на аватар") },
            { "Optional", ("任意", "Необязательно") },
            { "This reuses your login in VRChat SDK > Show Control Panel > Authentication.", ("VRChat SDK > Show Control Panel > Authentication のログインを使用します。", "Используется вход из VRChat SDK > Show Control Panel > Authentication.") },
            { "Step 0 done. Go to Step 1.", ("ステップ0完了。ステップ1に進んでください。", "Шаг 0 завершён. Перейдите к шагу 1.") },
            { "Step 1 done. Go to Step 2.", ("ステップ1完了。ステップ2に進んでください。", "Шаг 1 завершён. Перейдите к шагу 2.") },
            { "Advanced Settings", ("詳細設定", "Дополнительные настройки") },
            { "Optional Settings", ("オプション設定", "Необязательные настройки") },
            { "Estimated prefab performance", ("プレハブの推定パフォーマンス", "Оценка производительности префаба") },
            { "{0} images · {1} atlases", ("画像{0}枚 · アトラス{1}枚", "{0} изображений · {1} атласов") },
            { "{0} images · {1} atlases ({2}/{3} atlas unused)", ("画像{0}枚 · アトラス{1}枚（空き {2}/{3}枚分）", "{0} изображений · {1} атласов (свободно {2}/{3} атласа)") },
            { "Texture memory: ~{0} · {1}", ("テクスチャメモリ: 約{0} · {1}", "Память текстур: ~{0} · {1}") },
            { "Atlas textures only; desktop texture imports.", ("デスクトップ用のアトラステクスチャのみ。", "Только текстуры атласов с настройками импорта для ПК.") },
            { "{0} × {0} atlas · {1} × {1} per image", ("アトラス {0} × {0} · 画像ごと {1} × {1}", "Атлас {0} × {0} · изображение {1} × {1}") },
            { "Excellent", ("Excellent", "Отлично") },
            { "Good", ("Good", "Хорошо") },
            { "Medium", ("Medium", "Средне") },
            { "Poor", ("Poor", "Плохо") },
            { "VeryPoor", ("Very Poor", "Очень плохо") },
            { "Choose atlas folder", ("アトラスフォルダーを選択", "Выбрать папку атласов") },
            { "Build an atlas set in Step 1.", ("ステップ1でアトラスを作成してください。", "Создайте атласы на шаге 1.") },
            { "{0} images · {1} atlases · {2} × {2}", ("画像{0}枚 · アトラス{1}枚 · {2} × {2}", "{0} изображений · {1} атласов · {2} × {2}") },
            { "Avatar (optional)", ("アバター（任意）", "Аватар (необязательно)") },
            { "Drag your avatar GameObject or prefab here.", ("アバターのGameObjectかプレハブをここにドラッグしてください。", "Перетащите сюда GameObject или префаб аватара.") },
            { "Add grid view (for fun; not recommended for performance)", ("グリッド表示を追加（お楽しみ用・負荷が増えます）", "Добавить сетку (для развлечения; увеличивает нагрузку)") },
            { "Adds 1 mesh and 1 active material slot per atlas.", ("アトラスごとにメッシュ1個と有効なマテリアルスロット1個を追加します。", "Добавляет 1 меш и 1 активный слот материала на каждый атлас.") },
            { "Menu name (optional)", ("メニュー名（任意）", "Название меню (необязательно)") },
            { "Do not armature link/bone proxy to chest", ("胸へのボーン接続を行わない", "Не привязывать к кости груди") },
            { "Removes the chest bone proxy from MainViewerRoot/DefaultPosition. The viewer keeps its authored constraints, but you must position and attach its anchor yourself.", ("MainViewerRoot/DefaultPositionの胸ボーンプロキシを削除します。既存の制約は維持されますが、アンカーの配置と接続は手動で行ってください。", "Удаляет прокси кости груди из MainViewerRoot/DefaultPosition. Ограничения сохраняются, но размещение и привязку опоры нужно настроить самостоятельно.") },
            { "Build ImageGallery", ("ImageGalleryを作成", "Создать ImageGallery") },
            { "Step 2 done. Added to {0}. Prefab: {1}. Position the gallery object if it is out of view.", ("ステップ2完了。{0}に追加しました。プレハブ: {1}。見えない場合はギャラリーの位置を調整してください。", "Шаг 2 завершён. Добавлено на {0}. Префаб: {1}. Если галерею не видно, переместите её объект.") },
            { "Step 2 done. Add {0} to your avatar. Prefab: {1}. Position the gallery object if it is out of view.", ("ステップ2完了。{0}をアバターに追加してください。プレハブ: {1}。見えない場合はギャラリーの位置を調整してください。", "Шаг 2 завершён. Добавьте {0} на аватар. Префаб: {1}. Если галерею не видно, переместите её объект.") },
            { "Unsupported atlas format. Rebuild the atlases in Step 1.", ("未対応のアトラス形式です。ステップ1で作り直してください。", "Формат атласа не поддерживается. Создайте атласы заново на шаге 1.") },
            { "A gallery supports up to 255 images. Split these images into smaller atlas sets.", ("ギャラリーは255枚までです。画像を複数のアトラスセットに分けてください。", "Галерея поддерживает до 255 изображений. Разделите их на несколько наборов атласов.") },
            { "This object has no VRChat avatar descriptor.", ("このオブジェクトにVRChat Avatar Descriptorがありません。", "У объекта нет VRChat Avatar Descriptor.") },
            { "This object contains multiple avatars. Select one avatar.", ("複数のアバターがあります。1体を選択してください。", "Объект содержит несколько аватаров. Выберите один.") },
            { "Choose a scene avatar or an avatar prefab.", ("シーンのアバターかアバタープレハブを選択してください。", "Выберите аватар в сцене или префаб аватара.") },
            { "Choose a folder inside Assets.", ("Assets内のフォルダーを選択してください。", "Выберите папку внутри Assets.") },
            { "Invalid atlas dimensions. Rebuild the atlases in Step 1.", ("アトラスの寸法が不正です。ステップ1で作り直してください。", "Некорректные размеры атласа. Создайте его заново на шаге 1.") },
            { "Invalid atlas slots. Rebuild the atlases in Step 1.", ("アトラスのスロットが不正です。ステップ1で作り直してください。", "Некорректные ячейки атласа. Создайте его заново на шаге 1.") },
            { "Choose a new output folder so existing galleries are preserved.", ("既存のギャラリーを保持するため、新しい出力先を選択してください。", "Выберите новую папку, чтобы сохранить существующие галереи.") },
            { "Could not save the generated prefab.", ("生成したプレハブを保存できませんでした。", "Не удалось сохранить созданный префаб.") },
            { "ImageGallery scripts are missing. Reimport the complete tool.", ("ImageGalleryスクリプトがありません。ツール全体を再インポートしてください。", "Отсутствуют скрипты ImageGallery. Импортируйте инструмент заново целиком.") },
            { "Template for script.prefab is missing. Reimport ImageGallery.", ("Template for script.prefabがありません。ImageGalleryを再インポートしてください。", "Отсутствует Template for script.prefab. Импортируйте ImageGallery заново.") },
            { "The template needs the regular mesh at MainViewerRoot/MainViewerArmature/Bone1/Bone2/MainViewer/default.", ("テンプレートのMainViewerRoot/MainViewerArmature/Bone1/Bone2/MainViewer/defaultに通常のメッシュが必要です。", "В шаблоне нужен обычный меш по пути MainViewerRoot/MainViewerArmature/Bone1/Bone2/MainViewer/default.") },
            { "The template Resize control needs a radial sub-parameter.", ("テンプレートのResizeにラジアル用サブパラメーターが必要です。", "Элемент Resize в шаблоне требует подпараметр радиального меню.") },
            { "The template needs a root MA Menu Item.", ("テンプレートのルートにMA Menu Itemが必要です。", "В корне шаблона нужен MA Menu Item.") },
            { "The template has no MainViewerRoot/DefaultPosition.", ("テンプレートにMainViewerRoot/DefaultPositionがありません。", "В шаблоне нет MainViewerRoot/DefaultPosition.") },
            { "The template has no Grid View.", ("テンプレートにグリッド表示がありません。", "В шаблоне нет сетки изображений.") },
        };
        private static readonly Localizer Localizer = new Localizer("en-US", () =>
            new List<(string, Func<string, string>)>
            {
                ("en-US", key => Translations.ContainsKey(key) ? key : null),
                ("ja-JP", key => Translations.TryGetValue(key, out var value) ? value.ja : null),
                ("ru-RU", key => Translations.TryGetValue(key, out var value) ? value.ru : null),
                ("ko-KR", key => ImageGalleryCjkLocalization.Translations.TryGetValue(key, out var value) ? value.ko : null),
                ("zh-Hans", key => ImageGalleryCjkLocalization.Translations.TryGetValue(key, out var value) ? value.hans : null),
                ("zh-Hant", key => ImageGalleryCjkLocalization.Translations.TryGetValue(key, out var value) ? value.hant : null)
            });
        static ImageGalleryLocalization() { ImageGalleryNewStrings.Register(Translations, ImageGalleryCjkLocalization.Translations); }
        internal static string T(string key) => key != null && Localizer.TryGetLocalizedString(key, out var value) ? value : key ?? "";
        internal static ImageGalleryText F(string key, params object[] args) => new ImageGalleryText(key, args);
        internal static void DrawSelector()
        {
            LanguageSwitcher.DrawImmediate();
            GUI.Label(GUILayoutUtility.GetLastRect(), new GUIContent("", T("Change the installer language.")));
        }
        internal static void Watch(EditorWindow window, string title)
        {
            window.titleContent = new GUIContent(T(title));
            LanguagePrefs.RegisterLanguageChangeCallback(window, target =>
            {
                if (target == null) return;
                target.titleContent = new GUIContent(T(title));
                target.Repaint();
            });
        }
    }

    // Keep progress messages as a key plus values so switching language also
    // updates an existing message, including during downloads and atlas builds.
    internal readonly struct ImageGalleryText
    {
        private readonly string key;
        private readonly object[] args;
        internal ImageGalleryText(string key, params object[] args) { this.key = key; this.args = args; }
        public override string ToString() => args == null || args.Length == 0 ? ImageGalleryLocalization.T(key) :
            string.Format(CultureInfo.CurrentCulture, ImageGalleryLocalization.T(key), args);
        public static implicit operator ImageGalleryText(string key) => new ImageGalleryText(key);
        public static implicit operator string(ImageGalleryText text) => text.ToString();
    }
}
#endif
