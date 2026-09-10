#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using nadena.dev.ndmf.localization;
using nadena.dev.ndmf.ui;

namespace PhotoSystemTools
{
    // Shares the persisted editor language and selector used by Modular Avatar.
    [InitializeOnLoad]
    internal static class PSGLocalization
    {
        internal static readonly Dictionary<string, (string ja, string ru)> Translations = new Dictionary<string, (string ja, string ru)>
        {
            { "Packs four images per atlas, preserving proportions.", ("比率を保ち、アトラスごとに画像を4枚配置します。", "Размещает по четыре изображения в атласе, сохраняя пропорции.") },
            { "Images per atlas", ("アトラスごとの画像数", "Изображений в атласе") },
            { "Pack photos into square grids, preserving proportions.", ("比率を保ち、写真を正方形のグリッドに配置します。", "Размещайте фото в квадратной сетке с сохранением пропорций.") },
            { "Estimated atlas size", ("アトラスの推定サイズ", "Примерный размер атласов") },
            { "Counting images...", ("画像を数えています...", "Подсчёт изображений...") },
            { "Choose an existing image folder to see estimates.", ("推定値を表示するには、既存の画像フォルダーを選択してください。", "Выберите существующую папку с изображениями для расчёта.") },
            { "Could not read the image folder for estimation.", ("推定のために画像フォルダーを読み取れませんでした。", "Не удалось прочитать папку с изображениями для расчёта.") },
            { "{0} images → {1} atlases • {2} unused slots", ("画像 {0} 枚 → アトラス {1} 枚 • 空きスロット {2}", "{0} изображений → {1} атласов • {2} пустых ячеек") },
            { "PC texture memory: ~{0} total ({1} per atlas)", ("PCテクスチャメモリ: 合計 約{0}（アトラスごとに{1}）", "Память текстур на ПК: всего ~{0} ({1} на атлас)") },
            { "{0} files: roughly {1}–{2} total", ("{0}ファイル: 合計 約{1}～{2}", "Файлы {0}: всего примерно {1}–{2}") },
            { "Crunch texture data: roughly {0}–{1} total", ("Crunchテクスチャデータ: 合計 約{0}～{1}", "Данные текстур Crunch: всего примерно {0}–{1}") },
            { "Atlas textures only, using PC defaults without mipmaps. File ranges vary with image detail and cropping; avatar download size may differ.", ("PCの既定設定・ミップマップなしのアトラステクスチャのみ。ファイルサイズは画像の細かさや切り抜きによって変わり、アバターのダウンロードサイズとは異なる場合があります。", "Только текстуры атласов, стандартные настройки ПК без mipmaps. Размер файлов зависит от деталей и обрезки; размер загрузки аватара может отличаться.") },
            { "Estimated avatar impact", ("アバターへの推定影響", "Оценка размера для аватара") },
            { "Atlas download contribution: roughly {0}–{1}", ("アトラスのダウンロード容量: 約{0}～{1}", "Атласы в загрузке аватара: примерно {0}–{1}") },
            { "Atlas textures only, using PC defaults without mipmaps. Download is a rough planning range; image content and avatar build compression determine the actual size.", ("PCの既定設定・ミップマップなしのアトラスのみ。ダウンロード容量は目安です。実際の容量は画像の内容とアバタービルド時の圧縮によって決まります。", "Только атласы, стандартные настройки ПК без mipmaps. Размер загрузки ориентировочный: он зависит от содержимого изображений и сжатия при сборке аватара.") },
            { "Each photo fits within {0} × {0} pixels. Smaller atlases reduce avatar memory and download size.", ("各写真は {0} × {0} ピクセル以内に収まります。小さいアトラスはアバターのメモリとダウンロード容量を削減します。", "Каждое фото помещается в {0} × {0} пикселей. Меньшие атласы уменьшают память и размер загрузки аватара.") },
            { "Compression reduces avatar texture memory. Crunch further compresses the download with the same texture memory, but takes longer to import.", ("圧縮はアバターのテクスチャメモリを削減します。Crunchはメモリ使用量を変えずにダウンロード容量をさらに削減しますが、インポートに時間がかかります。", "Сжатие уменьшает память текстур аватара. Crunch дополнительно сжимает загрузку при том же объёме памяти, но импорт занимает больше времени.") },
            { "Restoring saved SDK session...", ("保存済みSDKセッションを復元中...", "Восстановление сохранённой сессии SDK...") },
            { "Retry saved SDK session", ("保存済みSDKセッションを再試行", "Повторить вход через сохранённую сессию SDK") },
            { "Could not restore the saved SDK session. Sign in through the SDK, then return here.", ("保存済みSDKセッションを復元できませんでした。SDKでログインしてから、ここに戻ってください。", "Не удалось восстановить сохранённую сессию SDK. Войдите через SDK и вернитесь сюда.") },
            { "Restores your saved SDK login automatically. New logins and two-factor authentication use the SDK panel.", ("保存済みのSDKログインを自動復元します。新規ログインと二段階認証にはSDKパネルを使用します。", "Сохранённый вход SDK восстанавливается автоматически. Новый вход и двухфакторная аутентификация выполняются в панели SDK.") },
            { "Include subfolders", ("サブフォルダーを含める", "Включать подпапки") },
            { "No images found. Choose a prints/photos folder or enable Include subfolders.", ("画像がありません。prints/photosフォルダーを選ぶか、サブフォルダーを含めてください。", "Изображения не найдены. Выберите папку prints/photos или включите подпапки.") },
            { "PhotoSystem.prefab is missing. Import the complete Photo System package, including its template prefab.", ("PhotoSystem.prefabがありません。テンプレートプレハブを含むPhoto Systemパッケージ全体をインポートしてください。", "PhotoSystem.prefab отсутствует. Импортируйте полный пакет Photo System вместе с шаблоном префаба.") },
            { "Atlas size", ("アトラスサイズ", "Размер атласа") },
            { "Each photo fits within {0} × {0} pixels. Smaller atlases use less memory and disk space.", ("各写真は {0} × {0} ピクセル以内に収まります。小さいアトラスほどメモリとディスク容量を節約できます。", "Каждое фото помещается в {0} × {0} пикселей. Меньшие атласы занимают меньше памяти и места на диске.") },
            { "Unity texture compression", ("Unityテクスチャ圧縮", "Сжатие текстур Unity") },
            { "Uncompressed", ("非圧縮", "Без сжатия") },
            { "Compressed", ("圧縮", "Сжатие") },
            { "Crunch (smaller download)", ("Crunch（ダウンロード容量削減）", "Crunch (меньше загрузка)") },
            { "Crunch quality", ("Crunch品質", "Качество Crunch") },
            { "Texture compression reduces avatar texture memory. Crunch also reduces download size but takes longer to import; it does not shrink the source image file.", ("テクスチャ圧縮はアバターのテクスチャメモリを削減します。Crunchはダウンロード容量も削減しますが、インポートに時間がかかります。元の画像ファイルの容量は変わりません。", "Сжатие уменьшает память текстур аватара. Crunch также уменьшает размер загрузки, но импорт занимает больше времени. Размер исходного файла не меняется.") },
            { "Image file format", ("画像ファイル形式", "Формат файла изображения") },
            { "PNG (lossless, transparency)", ("PNG（可逆圧縮・透過対応）", "PNG (без потерь, прозрачность)") },
            { "JPEG (smaller, opaque)", ("JPEG（小容量・透過なし）", "JPEG (меньше размер, без прозрачности)") },
            { "JPEG quality", ("JPEG品質", "Качество JPEG") },
            { "JPEG needs a black or white background. Use PNG for transparency.", ("JPEGには黒または白の背景が必要です。透過にはPNGを使用してください。", "Для JPEG нужен чёрный или белый фон. Для прозрачности используйте PNG.") },
            { "Saving atlas {0}...", ("アトラス {0} を保存中...", "Сохранение атласа {0}...") },
            { "Manifest contains no atlases.", ("マニフェストにアトラスがありません。", "В манифесте нет атласов.") },
            { "No populated photo slots.", ("写真が配置されたスロットがありません。", "Нет заполненных слотов фотографий.") },
            { "Prefab has no child named 'MainViewer'.", ("プレハブに「MainViewer」という子オブジェクトがありません。", "В префабе нет дочернего объекта MainViewer.") },
            { "'MainViewer' has no MeshRenderer or SkinnedMeshRenderer.", ("MainViewerにMeshRendererまたはSkinnedMeshRendererがありません。", "У MainViewer отсутствует MeshRenderer или SkinnedMeshRenderer.") },
            { "Prefab has no child named 'GridView'. (Add one, or untick Add Grid View.)", ("プレハブにGridViewがありません。追加するか、グリッド表示をオフにしてください。", "В префабе нет GridView. Добавьте его или отключите добавление сетки.") },
            { "MainViewer needs a skinned mesh with a Shrink blendshape.", ("MainViewerにはShrinkブレンドシェイプ付きのスキンメッシュが必要です。", "Для MainViewer нужен skinned mesh с блендшейпом Shrink.") },
            { "MainViewer mesh has no Shrink blendshape.", ("MainViewerのメッシュにShrinkブレンドシェイプがありません。", "У меша MainViewer нет блендшейпа Shrink.") },
            { "Atlas not found: {0}", ("アトラスが見つかりません: {0}", "Атлас не найден: {0}") },
            { "Could not decode atlas: {0}", ("アトラスを読み込めません: {0}", "Не удалось прочитать атлас: {0}") },
            { "Prefab not found at {0}. Update PrefabPath in PSG_Build.cs.", ("{0}にプレハブが見つかりません。PSG_Build.csのPrefabPathを更新してください。", "Префаб не найден: {0}. Обновите PrefabPath в PSG_Build.cs.") },
            { "Photo System", ("フォトシステム", "Фотосистема") },
            { "Photo System - Error", ("フォトシステム — エラー", "Фотосистема — ошибка") },
            { "Photo Atlases", ("フォトアトラス", "Фотоатласы") },
            { "VRChat Images", ("VRChat画像", "Изображения VRChat") },
            { "VRChat Image Downloader", ("VRChat画像ダウンローダー", "Загрузка изображений VRChat") },
            { "Photo Atlas Builder", ("フォトアトラス作成", "Создание фотоатласов") },
            { "Download your prints and uploaded gallery photos for the atlas builder.", ("アトラス用のプリントとアップロード済みギャラリー写真をダウンロードします。", "Загрузите принты и фотографии из галереи для создания атласов.") },
            { "Sign in to load your VRChat images.", ("ログインしてVRChat画像を読み込んでください。", "Войдите в аккаунт, чтобы загрузить изображения VRChat.") },
            { "SDK account: {0}", ("SDKアカウント: {0}", "Аккаунт SDK: {0}") },
            { "Sign in through the VRChat SDK", ("VRChat SDKからログイン", "Войти через VRChat SDK") },
            { "Sign in through the VRChat SDK.", ("VRChat SDKからログインしてください。", "Войдите через VRChat SDK.") },
            { "Uses the SDK's existing login and two-factor authentication.", ("SDKのログイン状態と二段階認証を使用します。", "Используется вход и двухфакторная аутентификация SDK.") },
            { "Open SDK account panel", ("SDKアカウント画面を開く", "Открыть аккаунт SDK") },
            { "Open VRChat SDK to sign in", ("VRChat SDKを開いてログイン", "Открыть VRChat SDK для входа") },
            { "Prints", ("プリント", "Принты") },
            { "Gallery photos", ("ギャラリー写真", "Фотографии галереи") },
            { "Load images", ("画像を読み込む", "Загрузить список") },
            { "Gallery includes uploaded images; local camera screenshots are not available through the API.", ("ギャラリーはアップロード済み画像のみです。ローカルのカメラ写真はAPIから取得できません。", "В галерее доступны загруженные изображения. Локальные снимки камеры недоступны через API.") },
            { "{0} images • {1} selected", ("画像 {0}枚 • 選択 {1}枚", "Изображений: {0} • Выбрано: {1}") },
            { "All", ("すべて", "Все") },
            { "None", ("選択解除", "Снять выбор") },
            { "Load images to choose what to download.", ("画像を読み込み、ダウンロードするものを選択してください。", "Загрузите список изображений и выберите нужные.") },
            { "Print", ("プリント", "Принт") },
            { "Gallery", ("ギャラリー", "Галерея") },
            { "Download folder", ("保存先フォルダー", "Папка загрузки") },
            { "Browse", ("参照", "Обзор") },
            { "Download VRChat images", ("VRChat画像の保存先", "Папка для изображений VRChat") },
            { "Saved by account into prints / photos folders. Existing PNGs are skipped.", ("アカウント別のprints / photosフォルダーに保存します。既存のPNGはスキップします。", "Файлы сохраняются по аккаунтам в папки prints / photos. Существующие PNG пропускаются.") },
            { "Download selected ({0})", ("選択した画像をダウンロード ({0})", "Скачать выбранное ({0})") },
            { "Cancel", ("キャンセル", "Отмена") },
            { "Cancelling...", ("キャンセル中…", "Отмена…") },
            { "Open download folder", ("保存先を開く", "Открыть папку загрузки") },
            { "Open Atlas Builder", ("アトラス作成を開く", "Создать атлас") },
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
            { "Done: {0} downloaded, {1} already saved. Use the account's prints or photos folder as the atlas input.", ("完了: {0}枚をダウンロード、{1}枚は保存済みです。アカウントのprintsまたはphotosフォルダーをアトラスの入力に指定してください。", "Готово: скачано {0}, уже сохранено {1}. Выберите папку prints или photos этого аккаунта для создания атласа.") },
            { "No preview", ("プレビューなし", "Нет превью") },
            { "Loading...", ("読み込み中…", "Загрузка…") },
            { "Choose a folder of downloaded PNG or JPEG images.", ("ダウンロード済みのPNGまたはJPEG画像のフォルダーを選択してください。", "Выберите папку со скачанными изображениями PNG или JPEG.") },
            { "Packs four images per 4096 × 4096 atlas, preserving proportions and transparency.", ("比率と透明度を保ち、4096 × 4096のアトラスに画像を4枚ずつ配置します。", "Размещает по четыре изображения в атласе 4096 × 4096, сохраняя пропорции и прозрачность.") },
            { "Image folder", ("画像フォルダー", "Папка изображений") },
            { "PNG and JPEG • Choose the account's prints or photos folder.", ("PNG / JPEG • アカウントのprintsまたはphotosフォルダーを選択してください。", "PNG и JPEG • Выберите папку prints или photos нужного аккаунта.") },
            { "New atlas folder", ("新しいアトラスフォルダー", "Новая папка атласов") },
            { "Use a new folder under Assets/jwwwun. Existing atlases are preserved.", ("Assets/jwwwun内の新しいフォルダーを使用してください。既存のアトラスは保持されます。", "Выберите новую папку внутри Assets/jwwwun. Существующие атласы сохранятся.") },
            { "Background", ("背景", "Фон") },
            { "Transparent", ("透明", "Прозрачный") },
            { "Black", ("黒", "Чёрный") },
            { "White", ("白", "Белый") },
            { "Sort by", ("並べ替え", "Сортировать по") },
            { "Name", ("名前", "Имени") },
            { "Date modified", ("更新日時", "Дате изменения") },
            { "Descending order", ("降順", "По убыванию") },
            { "Remove print borders before packing. Originals are preserved.", ("アトラスに配置する前にプリントの枠を削除します。元画像は保持されます。", "Убирает рамки принтов перед упаковкой. Оригиналы сохраняются.") },
            { "Build Atlases", ("アトラスを作成", "Создать атласы") },
            { "Build Photo System", ("フォトシステムを作成", "Создать фотосистему") },
            { "Choose a new output folder inside Assets/jwwwun.", ("Assets/jwwwun内に新しい出力フォルダーを指定してください。", "Выберите новую папку вывода внутри Assets/jwwwun.") },
            { "Built {0} atlas(es) in {1}. Ready for Photo System Builder.", ("{1}にアトラスを{0}枚作成しました。フォトシステムを作成できます。", "Создано атласов: {0}. Папка: {1}. Можно создавать фотосистему.") },
            { "Cancelled. No incomplete atlas set was published.", ("キャンセルしました。未完成のアトラスは出力されていません。", "Отменено. Незавершённые атласы не сохранены в папку вывода.") },
            { "Detected folders containing manifest.json under {0}:\nSelect one, choose options, then Build.", ("{0}内のmanifest.jsonを含むフォルダー:\nフォルダーとオプションを選択して作成してください。", "Папки с manifest.json внутри {0}:\nВыберите папку, задайте параметры и нажмите «Создать».") },
            { "Rescan", ("再検索", "Обновить") },
            { "Create Atlases", ("アトラスを作成", "Создать атласы") },
            { "  (no folders with manifest.json found)", ("  (manifest.jsonを含むフォルダーが見つかりません)", "  (папки с manifest.json не найдены)") },
            { "Add Grid View (extra mesh + materials per atlas)", ("グリッド表示を追加（アトラスごとにメッシュとマテリアルを追加）", "Добавить сетку (меш и материалы для каждого атласа)") },
            { "Remove white print border", ("プリントの白枠を削除", "Убрать белую рамку принта") },
            { "Remove the standard print frame, or detect white frames on other sizes. Applies to viewer, grid and thumbnails; originals are preserved.", ("標準プリントの枠を削除し、他のサイズでは白枠を検出します。ビューアー・グリッド・サムネイルに適用し、元画像は保持します。", "Убирает стандартную рамку принта или распознаёт белую рамку у других размеров. Применяется к просмотру, сетке и миниатюрам. Оригиналы сохраняются.") },
            { "Removes the standard print frame while preserving white areas inside the photo. Other sizes use automatic frame detection. Originals stay unchanged.", ("写真内の白い部分を保ったまま標準プリントの枠を削除します。他のサイズは自動検出を使用します。元画像は変更しません。", "Убирает стандартную рамку, сохраняя белые области фотографии. Для других размеров используется автоопределение. Оригиналы не изменяются.") },
            { "Build", ("作成", "Создать") },
            { "Generated '{0}'.\nPrefab: {1}\nDrop it under your avatar root.", ("「{0}」を作成しました。\nプレハブ: {1}\nアバターのルート直下に配置してください。", "Создано: «{0}».\nПрефаб: {1}\nПоместите его внутрь корневого объекта аватара.") },
            { "OK", ("OK", "ОК") },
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
        };
        private static readonly Localizer Localizer = new Localizer("en-US", () =>
            new List<(string, Func<string, string>)>
            {
                ("en-US", key => Translations.ContainsKey(key) ? key : null),
                ("ja-JP", key => Translations.TryGetValue(key, out var value) ? value.ja : null),
                ("ru-RU", key => Translations.TryGetValue(key, out var value) ? value.ru : null),
                ("ko-KR", key => PSGCjkLocalization.Translations.TryGetValue(key, out var value) ? value.ko : null),
                ("zh-Hans", key => PSGCjkLocalization.Translations.TryGetValue(key, out var value) ? value.hans : null),
                ("zh-Hant", key => PSGCjkLocalization.Translations.TryGetValue(key, out var value) ? value.hant : null)
            });
        static PSGLocalization() { }
        internal static string T(string key) => key != null && Localizer.TryGetLocalizedString(key, out var value) ? value : key ?? "";
        internal static PSGText F(string key, params object[] args) => new PSGText(key, args);
        internal static void DrawSelector() => LanguageSwitcher.DrawImmediate();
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
    internal readonly struct PSGText
    {
        private readonly string key;
        private readonly object[] args;
        internal PSGText(string key, params object[] args) { this.key = key; this.args = args; }
        public override string ToString() => args == null || args.Length == 0 ? PSGLocalization.T(key) :
            string.Format(CultureInfo.CurrentCulture, PSGLocalization.T(key), args);
        public static implicit operator PSGText(string key) => new PSGText(key);
        public static implicit operator string(PSGText text) => text.ToString();
    }
}
#endif
