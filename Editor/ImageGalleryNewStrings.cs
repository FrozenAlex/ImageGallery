#if UNITY_EDITOR
using System.Collections.Generic;
namespace ImageGalleryTools
{
    internal static class ImageGalleryNewStrings
    {
        internal static void Register(Dictionary<string, (string ja, string ru)> primary, Dictionary<string, (string ko, string hans, string hant)> cjk)
        {
            void Add(string en, string ja, string ru, string ko, string hans, string hant)
            { primary[en] = (ja, ru); cjk[en] = (ko, hans, hant); }
            Add("Automatic", "自動", "Автоматически", "자동", "自动", "自動");
            Add("Source material", "コピー元マテリアル", "Исходный материал", "원본 머티리얼", "源材质", "來源材質");
            Add("Atlas set", "アトラスセット", "Набор атласов", "아틀라스 세트", "图集组", "圖集組");
            Add("Use another atlas folder…", "別のアトラスフォルダーを使用…", "Другая папка атласов…", "다른 아틀라스 폴더 사용…", "使用其他图集文件夹…", "使用其他圖集資料夾…");
            Add("Image menu labels", "画像メニューの表示名", "Названия изображений в меню", "이미지 메뉴 이름", "图片菜单名称", "圖片選單名稱");
            Add("Numbers", "番号", "Номера", "번호", "编号", "編號");
            Add("Filenames", "ファイル名", "Имена файлов", "파일 이름", "文件名", "檔案名稱");
            Add("Android atlas maximum", "Androidアトラス最大サイズ", "Максимальный атлас Android", "Android 아틀라스 최대 크기", "Android 图集最大尺寸", "Android 圖集最大尺寸");
            Add("Estimated performance", "パフォーマンスの推定", "Оценка производительности", "예상 성능", "性能估算", "效能估算");
            Add("Overall estimated rating (partial)", "総合推定ランク（一部）", "Общая оценка (неполная)", "전체 예상 등급 (부분)", "整体预估评级（部分）", "整體預估評級（部分）");
            Add("Overall rating", "総合ランク", "Общий рейтинг", "전체 등급", "整体评级", "整體評級");
            Add("Cost details", "負荷の詳細", "Подробности затрат", "비용 상세", "开销详情", "負載詳情");
            Add("Gallery only", "ギャラリーのみ", "Только галерея", "갤러리만", "仅图库", "僅圖庫");
            Add("Whole-avatar estimate", "アバター全体の推定", "Оценка всего аватара", "전체 아바타 예상", "整个化身估算", "整個虛擬人偶估算");
            Add("Verified build", "ビルド検証済み", "Проверенная сборка", "검증된 빌드", "已验证构建", "已驗證建置");
            Add("Unavailable", "取得不可", "Недоступно", "확인 불가", "不可用", "無法取得");
            Add("Very Poor", "非常に悪い", "Очень плохо", "매우 나쁨", "非常差", "非常差");
            Add("Verify Android avatar", "Androidアバターを検証", "Проверить аватар Android", "Android 아바타 검증", "验证 Android 化身", "驗證 Android 虛擬人偶");
            Add("Verifying…", "検証中…", "Проверка…", "검증 중…", "正在验证…", "正在驗證…");
            Add("Images found: {0} · {1}", "見つかった画像: {0} · {1}", "Найдено изображений: {0} · {1}", "찾은 이미지: {0} · {1}", "找到图片：{0} · {1}", "找到圖片：{0} · {1}");
            Add("Select the folder containing your images", "画像が入ったフォルダーを選択", "Выберите папку с изображениями", "이미지가 있는 폴더 선택", "选择包含图片的文件夹", "選擇包含圖片的資料夾");
            Add("Select a folder inside Assets for a new atlas export", "新しいアトラスの保存先をAssets内から選択", "Выберите папку внутри Assets для нового атласа", "새 아틀라스를 저장할 Assets 내부 폴더 선택", "在 Assets 中选择新图集的输出文件夹", "在 Assets 中選擇新圖集的輸出資料夾");
            Add("Select a generated atlas folder containing manifest.json", "manifest.jsonを含む生成済みアトラスフォルダーを選択", "Выберите папку атласов с manifest.json", "manifest.json이 있는 생성된 아틀라스 폴더 선택", "选择包含 manifest.json 的已生成图集文件夹", "選擇包含 manifest.json 的已建立圖集資料夾");
            Add("Select an atlas set to estimate performance.", "推定するアトラスセットを選択してください。", "Выберите набор атласов для оценки.", "성능을 예상할 아틀라스 세트를 선택하세요.", "选择图集组以估算性能。", "選擇圖集組以估算效能。");
            Add("Polygons", "ポリゴン", "Полигоны", "폴리곤", "多边形", "多邊形");
            Add("Skinned meshes", "スキンメッシュ", "Скин-меши", "스킨 메시", "蒙皮网格", "蒙皮網格");
            Add("Meshes", "メッシュ", "Меши", "메시", "网格", "網格");
            Add("Material slots", "マテリアルスロット", "Слоты материалов", "머티리얼 슬롯", "材质槽", "材質槽");
            Add("Texture memory", "テクスチャメモリ", "Память текстур", "텍스처 메모리", "纹理内存", "貼圖記憶體");
            Add("Bounds", "境界サイズ", "Габариты", "경계 크기", "包围盒", "邊界範圍");
            Add("Animators", "Animator数", "Аниматоры", "애니메이터", "动画控制器", "動畫控制器");
            Add("Bones", "ボーン", "Кости", "본", "骨骼", "骨骼");
            Add("PhysBone components", "PhysBoneコンポーネント", "Компоненты PhysBone", "PhysBone 구성 요소", "PhysBone 组件", "PhysBone 元件");
            Add("PhysBone transforms", "PhysBone対象Transform", "Трансформы PhysBone", "PhysBone 트랜스폼", "PhysBone 变换数量", "PhysBone 變換數量");
            Add("PhysBone colliders", "PhysBoneコライダー", "Коллайдеры PhysBone", "PhysBone 콜라이더", "PhysBone 碰撞体", "PhysBone 碰撞器");
            Add("PhysBone collision checks", "PhysBone衝突判定", "Проверки столкновений PhysBone", "PhysBone 충돌 검사", "PhysBone 碰撞检测", "PhysBone 碰撞檢查");
            Add("Non-local contacts", "非ローカルContact", "Нелокальные контакты", "비로컬 컨택트", "非本地接触器", "非本地接觸器");
            Add("Constraints", "コンストレイント", "Ограничители", "컨스트레인트", "约束", "約束");
            Add("Constraint depth", "コンストレイント深度", "Глубина ограничителей", "컨스트레인트 깊이", "约束深度", "約束深度");
            Add("Particle systems", "パーティクルシステム", "Системы частиц", "파티클 시스템", "粒子系统", "粒子系統");
            Add("Particles", "パーティクル数", "Частицы", "파티클", "粒子", "粒子");
            Add("Lights", "ライト", "Источники света", "조명", "灯光", "燈光");
            Add("Audio sources", "Audio Source数", "Источники звука", "오디오 소스", "音频源", "音訊來源");
            Add("Physics colliders", "物理コライダー", "Физические коллайдеры", "물리 콜라이더", "物理碰撞体", "物理碰撞器");
            Add("Rigidbodies", "Rigidbody数", "Твёрдые тела", "리지드바디", "刚体", "剛體");
            Add("Cloth", "クロス", "Ткань", "클로스", "布料", "布料");
            Add("Trail renderers", "Trail Renderer数", "Рендереры следов", "트레일 렌더러", "轨迹渲染器", "軌跡渲染器");
            Add("Line renderers", "Line Renderer数", "Рендереры линий", "라인 렌더러", "线条渲染器", "線條渲染器");
            Add("Adds arrows beside the image that you and other players can touch to move to the next or previous image. Each touch changes one image; the sequence wraps at the ends.", "画像の左右に、自分や他のプレイヤーが触れて前後の画像へ移動できる矢印を追加します。1回触れると1枚移動し、端では最初／最後に戻ります。", "Добавляет стрелки рядом с изображением. Вы и другие игроки можете касаться их для перехода вперёд или назад. Одно касание — одно изображение; на концах список зацикливается.", "이미지 옆에 자신과 다른 플레이어가 터치해 다음 또는 이전 이미지로 이동할 수 있는 화살표를 추가합니다. 한 번 터치하면 한 장 이동하며 끝에서는 순환합니다.", "在图片旁添加自己和其他玩家可触碰的箭头，以切换上一张或下一张。每次触碰切换一张，到达两端时循环。", "在圖片旁加入自己和其他玩家可觸碰的箭頭，以切換上一張或下一張。每次觸碰切換一張，到達兩端時循環。");
            Add("Creates a new folder inside Assets. Existing atlas exports are preserved.", "Assets内に新しいフォルダーを作成します。既存のアトラスは保持されます。", "Создаёт новую папку внутри Assets. Существующие атласы сохраняются.", "Assets 안에 새 폴더를 만듭니다. 기존 아틀라스는 유지됩니다.", "在 Assets 内创建新文件夹，保留已有图集。", "在 Assets 內建立新資料夾，保留現有圖集。");
            Add("More images per atlas use fewer textures, but give each image fewer pixels.", "1枚のアトラスに多くの画像を入れるとテクスチャ数は減りますが、画像あたりの解像度が下がります。", "Больше изображений на атлас — меньше текстур, но ниже разрешение каждого изображения.", "아틀라스당 이미지가 많으면 텍스처 수는 줄지만 각 이미지의 해상도도 낮아집니다.", "每个图集容纳更多图片可减少纹理数量，但会降低每张图片的分辨率。", "每個圖集容納更多圖片可減少貼圖數量，但會降低每張圖片的解析度。");
            Add("Larger atlases improve image resolution but use more texture memory.", "大きなアトラスは解像度が上がりますが、テクスチャメモリを多く使います。", "Большие атласы повышают разрешение, но расходуют больше памяти текстур.", "아틀라스가 크면 해상도가 높아지지만 텍스처 메모리를 더 사용합니다.", "更大的图集可提高分辨率，但占用更多纹理内存。", "較大的圖集可提高解析度，但占用更多貼圖記憶體。");
            Add("Sets the image order used by the menu and next / previous controls.", "メニューと前後操作で使う画像の順序を設定します。", "Задаёт порядок изображений в меню и кнопках перехода.", "메뉴와 다음/이전 조작에 사용할 이미지 순서를 정합니다.", "设置菜单和上一张/下一张控制使用的图片顺序。", "設定選單和上一張/下一張控制使用的圖片順序。");
            Add("Reverses the selected sort order.", "選択した並べ替え順を逆にします。", "Меняет выбранный порядок сортировки на обратный.", "선택한 정렬 순서를 반대로 바꿉니다.", "反转所选排序顺序。", "反轉所選排序順序。");
            Add("Also includes images in folders below the selected image folder.", "選択フォルダー内のサブフォルダーの画像も含めます。", "Включает изображения из вложенных папок.", "선택한 폴더의 하위 폴더 이미지도 포함합니다.", "同时包含所选文件夹的子文件夹中的图片。", "同時包含所選資料夾的子資料夾中的圖片。");
            Add("Crops detected white print borders before packing. Off by default.", "パック前に検出した白いプリント枠を切り取ります。初期値はオフです。", "Обрезает найденные белые рамки перед упаковкой. По умолчанию выключено.", "패킹 전에 감지된 흰색 프린트 테두리를 자릅니다. 기본값은 꺼짐입니다.", "打包前裁剪检测到的白色相纸边框，默认关闭。", "打包前裁剪偵測到的白色相紙邊框，預設關閉。");
            Add("Compressed textures use less memory. Uncompressed textures preserve more detail but are much larger.", "圧縮するとメモリ使用量が減ります。非圧縮は細部を保持しますが、サイズが大きくなります。", "Сжатие экономит память. Несжатые текстуры сохраняют больше деталей, но намного больше по размеру.", "압축 텍스처는 메모리를 절약합니다. 비압축은 디테일을 보존하지만 크기가 훨씬 큽니다.", "压缩纹理更省内存；未压缩纹理保留更多细节，但体积大得多。", "壓縮貼圖更省記憶體；未壓縮貼圖保留更多細節，但體積大得多。");
            Add("Packs 1–255 images into a new atlas set and selects it in Step 2.", "1～255枚の画像を新しいアトラスにパックし、ステップ2で選択します。", "Упаковывает 1–255 изображений в новый набор атласов и выбирает его на шаге 2.", "1~255장의 이미지를 새 아틀라스로 패킹하고 2단계에서 선택합니다.", "将 1–255 张图片打包为新图集组，并在步骤 2 中选中。", "將 1–255 張圖片打包為新圖集組，並在步驟 2 中選取。");
            Add("Image ordering, background, border removal and texture compression.", "画像の順序、背景、枠の削除、テクスチャ圧縮を設定します。", "Порядок изображений, фон, удаление рамок и сжатие текстур.", "이미지 순서, 배경, 테두리 제거 및 텍스처 압축 설정입니다.", "设置图片顺序、背景、去除边框和纹理压缩。", "設定圖片順序、背景、移除邊框和貼圖壓縮。");
            Add("The avatar menu label. Leave empty to use Gallery.", "アバターメニューの表示名です。空欄の場合はGalleryになります。", "Название в меню аватара. Пустое поле означает Gallery.", "아바타 메뉴 이름입니다. 비워 두면 Gallery를 사용합니다.", "化身菜单显示名称，留空时使用 Gallery。", "虛擬人偶選單顯示名稱，留空時使用 Gallery。");
            Add("Refreshes the list of generated atlas sets.", "生成済みアトラスの一覧を更新します。", "Обновляет список созданных наборов атласов.", "생성된 아틀라스 목록을 새로 고칩니다.", "刷新已生成图集组列表。", "重新整理已建立圖集組清單。");
            Add("Select an existing ImageGallery export containing manifest.json. Usually Step 1 selects this for you.", "manifest.jsonを含む既存のImageGallery出力を選択します。通常はステップ1から自動設定されます。", "Выберите экспорт ImageGallery с manifest.json. Обычно шаг 1 выбирает его автоматически.", "manifest.json이 있는 기존 ImageGallery 결과를 선택합니다. 보통 1단계에서 자동 선택됩니다.", "选择包含 manifest.json 的 ImageGallery 导出文件夹。通常步骤 1 会自动选中。", "選擇包含 manifest.json 的 ImageGallery 匯出資料夾。通常步驟 1 會自動選取。");
            Add("Caps the generated Android atlas resolution. Smaller textures reduce memory and download size; PC textures are unchanged.", "Androidアトラスの最大解像度です。小さくするとメモリとダウンロードサイズが減ります。PC用は変わりません。", "Ограничивает разрешение атласов Android. Меньше размер — меньше память и загрузка; текстуры PC не меняются.", "Android 아틀라스 해상도를 제한합니다. 작을수록 메모리와 다운로드 크기가 줄며 PC 텍스처는 유지됩니다.", "限制 Android 图集分辨率。更小的纹理可减少内存和下载大小，PC 纹理保持不变。", "限制 Android 圖集解析度。較小的貼圖可減少記憶體和下載大小，PC 貼圖保持不變。");
            Add("Estimates include hidden components. Only an SDK build can verify the final avatar and download size.", "非表示コンポーネントも推定に含みます。最終アバターとダウンロードサイズはSDKビルドでのみ検証できます。", "Оценка включает скрытые компоненты. Только сборка SDK проверяет итоговый аватар и размер загрузки.", "예상에는 숨겨진 구성 요소도 포함됩니다. 최종 아바타와 다운로드 크기는 SDK 빌드로만 검증할 수 있습니다.", "估算包括隐藏组件。只有 SDK 构建才能验证最终化身和下载大小。", "估算包括隱藏元件。只有 SDK 建置才能驗證最終虛擬人偶和下載大小。");
            Add("Shows atlas sizes, optional feature costs, material assets, shader passes and synchronized parameter bits.", "アトラスサイズ、追加機能の負荷、マテリアル数、シェーダーパス、同期パラメータービット数を表示します。", "Показывает размеры атласов, затраты опций, материалы, проходы шейдера и биты синхронизируемых параметров.", "아틀라스 크기, 추가 기능 비용, 머티리얼 수, 셰이더 패스와 동기화 파라미터 비트를 표시합니다.", "显示图集尺寸、可选功能开销、材质资源、着色器通道和同步参数位数。", "顯示圖集尺寸、選用功能負載、材質資源、著色器通道和同步參數位元數。");
            Add("Creates a new gallery prefab and attaches it to the selected avatar. Existing galleries are preserved.", "新しいギャラリープレハブを作成し、選択したアバターに取り付けます。既存のギャラリーは保持します。", "Создаёт новый префаб галереи и прикрепляет к выбранному аватару. Существующие галереи сохраняются.", "새 갤러리 프리팹을 만들어 선택한 아바타에 부착합니다. 기존 갤러리는 유지됩니다.", "创建新图库预制件并附加到所选化身，保留已有图库。", "建立新圖庫預製物件並附加到所選虛擬人偶，保留現有圖庫。");
            Add("Builds the installed scene avatar with the VRChat SDK without uploading. Requires Android to be the active build target.", "アップロードせずにSDKでシーンのアバターをビルドします。ビルド先をAndroidにする必要があります。", "Собирает установленный аватар сцены через SDK без загрузки на сервер. Активная цель сборки должна быть Android.", "업로드 없이 VRChat SDK로 씬 아바타를 빌드합니다. 활성 빌드 대상이 Android여야 합니다.", "使用 VRChat SDK 构建场景中已安装图库的化身，不上传。当前构建目标必须为 Android。", "使用 VRChat SDK 建置場景中已安裝圖庫的虛擬人偶，不上傳。目前建置目標必須為 Android。");
            Add("Opens a folder picker. You can also type or paste a folder path.", "フォルダー選択画面を開きます。パスの入力や貼り付けも可能です。", "Открывает выбор папки. Путь также можно ввести или вставить.", "폴더 선택 창을 엽니다. 경로를 입력하거나 붙여넣을 수도 있습니다.", "打开文件夹选择器，也可直接输入或粘贴路径。", "開啟資料夾選擇器，也可直接輸入或貼上路徑。");
            Add("Stops the current operation. Completed downloads are kept; incomplete atlas exports are discarded.", "現在の処理を停止します。完了したダウンロードは保持し、未完成のアトラス出力は破棄します。", "Останавливает операцию. Готовые загрузки сохраняются; незавершённые атласы удаляются.", "현재 작업을 중지합니다. 완료된 다운로드는 유지하고 미완성 아틀라스는 삭제합니다.", "停止当前操作。保留已完成的下载，丢弃未完成的图集导出。", "停止目前操作。保留已完成的下載，捨棄未完成的圖集匯出。");
            Add("Include prints saved to your VRChat account.", "VRChatアカウントのプリントを含めます。", "Включить принты вашего аккаунта VRChat.", "VRChat 계정에 저장된 프린트를 포함합니다.", "包含 VRChat 账户中保存的打印照片。", "包含 VRChat 帳戶中儲存的列印照片。");
            Add("Include gallery photos saved to your VRChat account.", "VRChatアカウントのギャラリー写真を含めます。", "Включить фотографии галереи вашего аккаунта VRChat.", "VRChat 계정의 갤러리 사진을 포함합니다.", "包含 VRChat 账户中的图库照片。", "包含 VRChat 帳戶中的圖庫照片。");
            Add("Loads available images using your existing VRChat SDK login. Select images before downloading.", "既存のSDKログインで画像一覧を取得します。ダウンロード前に画像を選択してください。", "Загружает список через текущий вход SDK. Выберите изображения перед скачиванием.", "현재 SDK 로그인으로 이미지 목록을 불러옵니다. 다운로드할 이미지를 선택하세요.", "使用已有 SDK 登录加载图片列表，请先选择要下载的图片。", "使用既有 SDK 登入載入圖片清單，請先選擇要下載的圖片。");
            Add("Selects every listed image for download.", "一覧の全画像をダウンロード対象にします。", "Выбирает все изображения для скачивания.", "목록의 모든 이미지를 다운로드 대상으로 선택합니다.", "选择列表中的所有图片以下载。", "選取清單中的所有圖片以下載。");
            Add("Clears the current download selection.", "ダウンロード対象の選択を解除します。", "Снимает выбор изображений для скачивания.", "다운로드 선택을 모두 해제합니다.", "清除当前下载选择。", "清除目前下載選取。");
            Add("Local destination for downloaded images. Completed downloads become the Step 1 input folder.", "画像のローカル保存先です。完了後、ステップ1の入力先になります。", "Локальная папка загрузки. После скачивания становится входной папкой шага 1.", "다운로드 이미지의 로컬 저장 위치입니다. 완료 후 1단계 입력 폴더로 사용됩니다.", "下载图片的本地保存位置，完成后作为步骤 1 的输入文件夹。", "下載圖片的本地儲存位置，完成後作為步驟 1 的輸入資料夾。");
            Add("Downloads selected images to the local folder. Already downloaded files are kept.", "選択した画像を保存します。ダウンロード済みのファイルは保持します。", "Скачивает выбранные изображения. Уже скачанные файлы сохраняются.", "선택한 이미지를 로컬 폴더에 다운로드합니다. 기존 파일은 유지됩니다.", "将所选图片下载到本地文件夹，保留已下载的文件。", "將所選圖片下載到本地資料夾，保留已下載的檔案。");
            Add("Optional: import images from VRChat, or go straight to Step 1 with your own image folder.", "このステップは任意です。VRChatから取得するか、自分の画像フォルダーでステップ1へ進めます。", "Необязательно: импортируйте из VRChat или сразу перейдите к шагу 1 со своей папкой изображений.", "선택 사항: VRChat에서 가져오거나 자신의 이미지 폴더로 바로 1단계를 시작하세요.", "此步骤可选：从 VRChat 导入，或使用自己的图片文件夹直接进入步骤 1。", "此步驟可選：從 VRChat 匯入，或使用自己的圖片資料夾直接進入步驟 1。");
            Add("Transparent materials can have sorting issues and overdraw.", "透明マテリアルは描画順の問題や重ね描きによる負荷が発生する場合があります。", "Прозрачные материалы могут иметь проблемы порядка отрисовки и повышенный overdraw.", "투명 머티리얼은 정렬 문제와 오버드로가 발생할 수 있습니다.", "透明材质可能出现渲染顺序问题和重复绘制开销。", "透明材質可能出現繪製順序問題和重複繪製負載。");
            Add("Opaque materials write depth.", "不透明マテリアルは深度を書き込みます。", "Непрозрачные материалы записывают глубину.", "불투명 머티리얼은 깊이를 기록합니다.", "不透明材质写入深度。", "不透明材質寫入深度。");
            Add("Android atlases: ASTC 6×6, opaque.", "Androidアトラス: ASTC 6×6、不透明。", "Атласы Android: ASTC 6×6, непрозрачные.", "Android 아틀라스: ASTC 6×6, 불투명.", "Android 图集：ASTC 6×6，不透明。", "Android 圖集：ASTC 6×6，不透明。");
            Add("Some texture formats are unavailable; texture memory is a partial estimate.", "一部の形式を取得できないため、テクスチャメモリは部分的な推定です。", "Некоторые форматы недоступны; оценка памяти текстур неполная.", "일부 텍스처 형식을 확인할 수 없어 메모리 예상은 부분적입니다.", "部分纹理格式不可用，纹理内存仅为部分估算。", "部分貼圖格式無法取得，貼圖記憶體僅為部分估算。");
            Add("Base: 1 mesh · Grid: +{0} meshes · Controls: +{1} meshes, +{2} local contacts", "基本: メッシュ1 · グリッド: +{0} · 操作: メッシュ+{1}、ローカルContact+{2}", "Основа: 1 меш · Сетка: +{0} мешей · Управление: +{1} мешей, +{2} локальных контактов", "기본: 메시 1개 · 격자: +{0}개 · 조작: 메시 +{1}개, 로컬 컨택트 +{2}개", "基础：1 个网格 · 网格视图：+{0} 个 · 控制：+{1} 个网格、+{2} 个本地接触器", "基礎：1 個網格 · 網格檢視：+{0} 個 · 控制：+{1} 個網格、+{2} 個本地接觸器");
            Add("Materials: {0} assets · Shader passes: {1} · Synced parameters: {2} bits", "マテリアル: {0} · シェーダーパス: {1} · 同期パラメーター: {2}ビット", "Материалы: {0} · Проходы шейдера: {1} · Синхронизация: {2} бит", "머티리얼: {0}개 · 셰이더 패스: {1} · 동기화 파라미터: {2}비트", "材质：{0} 个 · 着色器通道：{1} · 同步参数：{2} 位", "材質：{0} 個 · 著色器通道：{1} · 同步參數：{2} 位元");
            Add("Android upload limits: 10 MB download, 40 MB uncompressed bundle. Texture memory is a separate performance metric.", "Androidアップロード上限: ダウンロード10 MB、非圧縮バンドル40 MB。テクスチャメモリは別の指標です。", "Лимиты Android: 10 МБ загрузки, 40 МБ несжатого пакета. Память текстур — отдельный показатель.", "Android 업로드 제한: 다운로드 10 MB, 비압축 번들 40 MB. 텍스처 메모리는 별도 지표입니다.", "Android 上传限制：下载 10 MB，未压缩资源包 40 MB。纹理内存是单独的性能指标。", "Android 上傳限制：下載 10 MB，未壓縮資源包 40 MB。貼圖記憶體是獨立的效能指標。");
            Add("Build and attach the gallery to a scene avatar, then switch Unity to Android to verify.", "ギャラリーをシーンのアバターに取り付け、UnityをAndroidに切り替えて検証してください。", "Создайте галерею на аватаре сцены и переключите Unity на Android для проверки.", "갤러리를 씬 아바타에 부착한 후 Unity를 Android로 전환해 검증하세요.", "将图库生成并附加到场景化身，再将 Unity 切换到 Android 以验证。", "將圖庫建立並附加到場景虛擬人偶，再將 Unity 切換到 Android 以驗證。");
            Add("Download: {0} / {1} · Uncompressed: {2} / {3}", "ダウンロード: {0} / {1} · 非圧縮: {2} / {3}", "Загрузка: {0} / {1} · Без сжатия: {2} / {3}", "다운로드: {0} / {1} · 비압축: {2} / {3}", "下载：{0} / {1} · 未压缩：{2} / {3}", "下載：{0} / {1} · 未壓縮：{2} / {3}");
            Add("Android upload size limits exceeded.", "Androidのアップロードサイズ上限を超えています。", "Превышены лимиты размера Android.", "Android 업로드 크기 제한을 초과했습니다.", "超过 Android 上传大小限制。", "超過 Android 上傳大小限制。");
            Add("Android upload size limits passed.", "Androidのアップロードサイズ上限内です。", "Размер соответствует лимитам Android.", "Android 업로드 크기 제한을 통과했습니다.", "符合 Android 上传大小限制。", "符合 Android 上傳大小限制。");
            Add("Select this image for download.", "この画像をダウンロード対象にします。", "Выбрать изображение для скачивания.", "이 이미지를 다운로드 대상으로 선택합니다.", "选择下载此图片。", "選擇下載此圖片。");
            Add("Preview of the image to download.", "ダウンロードする画像のプレビュー。", "Предпросмотр скачиваемого изображения.", "다운로드할 이미지 미리보기입니다.", "待下载图片的预览。", "待下載圖片的預覽。");
            Add("Switch Unity to Android before verification.", "検証前にUnityをAndroidに切り替えてください。", "Перед проверкой переключите Unity на Android.", "검증 전에 Unity를 Android로 전환하세요.", "验证前请将 Unity 切换到 Android。", "驗證前請將 Unity 切換到 Android。");
            Add("Select a scene avatar before verification.", "検証するシーン上のアバターを選択してください。", "Выберите аватар сцены для проверки.", "검증할 씬 아바타를 선택하세요.", "请选择场景化身进行验证。", "請選擇場景虛擬人偶進行驗證。");
            Add("Open the VRChat SDK Builder panel before verification.", "検証前にVRChat SDKのBuilderパネルを開いてください。", "Откройте панель Builder SDK VRChat перед проверкой.", "검증 전에 VRChat SDK Builder 패널을 여세요.", "验证前请打开 VRChat SDK Builder 面板。", "驗證前請開啟 VRChat SDK Builder 面板。");
            Add("The SDK did not return an avatar bundle.", "SDKからアバターバンドルが返されませんでした。", "SDK не вернул пакет аватара.", "SDK가 아바타 번들을 반환하지 않았습니다.", "SDK 未返回化身资源包。", "SDK 未回傳虛擬人偶資源包。");
            Add("The SDK did not provide complete build measurements. Verification is unavailable.", "SDKのビルド測定が不完全です。検証結果は利用できません。", "SDK не предоставил полных измерений сборки. Проверка недоступна.", "SDK 빌드 측정값이 불완전하여 검증할 수 없습니다.", "SDK 未提供完整的构建测量结果，无法验证。", "SDK 未提供完整的建置測量結果，無法驗證。");
            Add("The avatar changed during verification. Run verification again.", "検証中にアバターが変更されました。再検証してください。", "Аватар изменился во время проверки. Повторите её.", "검증 중 아바타가 변경되었습니다. 다시 검증하세요.", "验证期间化身发生变化，请重新验证。", "驗證期間虛擬人偶發生變更，請重新驗證。");
            Add("Choose a source material to copy.", "コピー元のマテリアルを選択してください。", "Выберите исходный материал для копирования.", "복사할 원본 머티리얼을 선택하세요.", "请选择要复制的源材质。", "請選擇要複製的來源材質。");
            Add("The selected shader is not installed.", "選択したシェーダーがありません。", "Выбранный шейдер не установлен.", "선택한 셰이더가 설치되지 않았습니다.", "未安装所选着色器。", "未安裝所選著色器。");
            Add("The prefab template needs its authored MA Menu Installer.", "テンプレートに設定済みのMA Menu Installerが必要です。", "В шаблоне нужен настроенный MA Menu Installer.", "템플릿에 설정된 MA Menu Installer가 필요합니다.", "模板需要已配置的 MA Menu Installer。", "範本需要已設定的 MA Menu Installer。");
            Add("Change the installer language.", "インストーラーの言語を変更します。", "Изменить язык установщика.", "설치 도구 언어를 변경합니다.", "更改安装工具的语言。", "變更安裝工具的語言。");
            Add("Select an atlas set and resolve the errors above before building.", "ビルド前にアトラスを選択し、上のエラーを解消してください。", "Выберите атлас и исправьте ошибки выше перед сборкой.", "빌드 전에 아틀라스를 선택하고 위의 오류를 해결하세요.", "构建前请选择图集并解决上述错误。", "建置前請選擇圖集並解決上述錯誤。");
            Add("Wait for scanning, then choose a folder with 1–255 images.", "スキャン完了を待ち、1～255枚の画像フォルダーを選択してください。", "Дождитесь сканирования и выберите папку с 1–255 изображениями.", "검색이 끝나면 1~255개의 이미지가 있는 폴더를 선택하세요.", "请等待扫描完成并选择包含 1–255 张图片的文件夹。", "請等待掃描完成並選擇包含 1–255 張圖片的資料夾。");
            Add("Cloth vertices", "クロス頂点数", "Вершины ткани", "클로스 정점", "布料顶点", "布料頂點");
            Add("Particle mesh polygons", "パーティクルメッシュポリゴン数", "Полигоны мешей частиц", "파티클 메시 폴리곤", "粒子网格多边形", "粒子網格多邊形");
            Add("Particle trails", "パーティクルトレイル", "Следы частиц", "파티클 트레일", "粒子拖尾", "粒子拖尾");
            Add("Particle collision", "パーティクル衝突", "Столкновения частиц", "파티클 충돌", "粒子碰撞", "粒子碰撞");
            Add("Enabled", "有効", "Включено", "활성", "已启用", "已啟用");
            Add("Disabled", "無効", "Выключено", "비활성", "已禁用", "已停用");
            Add("Texture formats", "テクスチャ形式", "Форматы текстур", "텍스처 형식", "纹理格式", "貼圖格式");
            Add("Generated atlas output must be inside this Unity project's Assets folder.", "生成するアトラスの保存先は、このUnityプロジェクトのAssetsフォルダー内にしてください。", "Атласы нужно сохранять внутри папки Assets этого проекта Unity.", "생성할 아틀라스는 이 Unity 프로젝트의 Assets 폴더 안에 저장해야 합니다.", "生成的图集必须保存在此 Unity 项目的 Assets 文件夹中。", "產生的圖集必須儲存在此 Unity 專案的 Assets 資料夾中。");
            // Step 1
            Add("PC performance estimate", "PCパフォーマンスの推定", "Оценка производительности для PC", "PC 성능 예상", "PC 性能估算", "PC 效能估算");
            Add("Atlas textures only; desktop texture imports. Step 2 estimates the whole gallery.", "デスクトップ用のアトラステクスチャのみ。ギャラリー全体はステップ2で推定します。", "Только текстуры атласов с настройками для ПК. Всю галерею оценивает шаг 2.", "데스크톱용 아틀라스 텍스처만 계산합니다. 갤러리 전체는 2단계에서 예상합니다.", "仅计算桌面端图集纹理。整个图库在步骤 2 中估算。", "僅計算桌面端圖集貼圖。整個圖庫在步驟 2 中估算。");
            Add("Material slots: {0}", "マテリアルスロット: {0}", "Слоты материалов: {0}", "머티리얼 슬롯: {0}", "材质槽：{0}", "材質槽：{0}");
            Add(ImageGalleryAtlasPanel.SlotHelp,
                "すべての画像はビューアーの1つのマテリアルスロットを共有し、画像を選ぶとその中身が切り替わります。ステップ2では、次へ／前への矢印で2スロット、グリッド表示でアトラスごとに1スロット増えます。",
                "Все изображения используют один слот материала просмотра; выбор изображения меняет то, что в нём показано. На шаге 2 стрелки «вперёд / назад» добавляют 2 слота, а сетка — по 1 на атлас.",
                "모든 이미지는 뷰어의 머티리얼 슬롯 하나를 공유하며, 이미지를 선택하면 그 안의 내용이 바뀝니다. 2단계에서 다음/이전 화살표는 슬롯 2개를, 격자 보기는 아틀라스마다 1개를 추가합니다.",
                "所有图片共用查看器的一个材质槽，选择图片时会切换其中显示的内容。在步骤 2 中，上一张/下一张箭头增加 2 个槽，网格视图每个图集增加 1 个槽。",
                "所有圖片共用檢視器的一個材質槽，選擇圖片時會切換其中顯示的內容。在步驟 2 中，上一張/下一張箭頭增加 2 個槽，網格檢視每個圖集增加 1 個槽。");
            Add(ImageGalleryHelp.ImageFolder, "PC内のどこにあるPNGまたはJPEG画像のフォルダーでも選択できます。Unityへの事前インポートは不要です。", "Выберите папку с PNG или JPEG в любом месте компьютера. Импортировать изображения в Unity заранее не нужно.", "컴퓨터 어디에 있든 PNG 또는 JPEG 이미지 폴더를 선택하세요. Unity에 미리 가져올 필요가 없습니다.", "可选择电脑上任意位置的 PNG 或 JPEG 图片文件夹，无需先导入 Unity。", "可選擇電腦上任意位置的 PNG 或 JPEG 圖片資料夾，無需先匯入 Unity。");
            Add("Fills unused image space. Transparent backgrounds need transparent PC materials, which can have sorting issues and overdraw; Quest uses an opaque background.", "画像の余白を埋めます。透明背景はPCの透明マテリアルを使用し、描画順の問題や重ね描きの負荷が出ることがあります。Questでは不透明になります。", "Заполняет пустое пространство. Прозрачный фон требует прозрачного материала на PC, который может давать проблемы порядка отрисовки и overdraw; Quest использует непрозрачный фон.", "이미지 여백을 채웁니다. 투명 배경은 PC 투명 머티리얼이 필요하며 정렬 문제와 오버드로가 생길 수 있습니다. Quest는 불투명 배경을 사용합니다.", "填充图片空白区域。透明背景需要 PC 透明材质，可能出现渲染顺序问题和重复绘制开销；Quest 使用不透明背景。", "填充圖片空白區域。透明背景需要 PC 透明材質，可能出現繪製順序問題和重複繪製負載；Quest 使用不透明背景。");
            Add("Preview of the last atlas. Cells show its images; gray cells are unused.", "最後のアトラスのプレビューです。セルに画像が表示され、灰色は未使用です。", "Предпросмотр последнего атласа. В ячейках его изображения, серые ячейки свободны.", "마지막 아틀라스 미리보기입니다. 셀에 이미지가 표시되며 회색 셀은 비어 있습니다.", "最后一个图集的预览。单元中显示其图片，灰色单元未使用。", "最後一個圖集的預覽。格子中顯示其圖片，灰色格子未使用。");
            // Step 2
            Add("Add next/previous control buttons", "次へ／前へボタンを追加", "Добавить кнопки «вперёд / назад»", "다음 / 이전 버튼 추가", "添加上一张 / 下一张按钮", "加入上一張 / 下一張按鈕");
            Add("Click an atlas set to use it. Step 1 selects its completed export automatically.", "使うアトラスセットをクリックしてください。ステップ1の完了時に自動で選択されます。", "Нажмите на набор атласов, чтобы выбрать его. Готовый экспорт из шага 1 выбирается автоматически.", "사용할 아틀라스 세트를 클릭하세요. 1단계에서 완료한 결과가 자동 선택됩니다.", "点击要使用的图集组。步骤 1 完成后会自动选中导出的结果。", "點擊要使用的圖集組。步驟 1 完成後會自動選取匯出的結果。");
            Add("{0} images · {1} × {1} per atlas", "画像{0}枚 · アトラスごとに{1} × {1}", "{0} изображений · {1} × {1} на атлас", "이미지 {0}장 · 아틀라스당 {1} × {1}", "{0} 张图片 · 每个图集 {1} × {1}", "{0} 張圖片 · 每個圖集 {1} × {1}");
            Add("{0} images", "画像{0}枚", "{0} изображений", "이미지 {0}장", "{0} 张图片", "{0} 張圖片");
            Add("{0} atlases · {1} px", "アトラス{0}枚 · {1} px", "{0} атласов · {1} px", "아틀라스 {0}개 · {1} px", "{0} 个图集 · {1} px", "{0} 個圖集 · {1} px");
            Add("More Optional Settings", "その他のオプション設定", "Дополнительные необязательные настройки", "추가 선택 설정", "更多可选设置", "更多選用設定");
            Add("Image menu labels, menu name, material, Grid View, attachment, physics and the Syncing Tips menu.", "画像メニュー名、メニュー名、マテリアル、グリッド表示、取り付け、物理、同期のヒントメニューを設定します。", "Названия изображений, имя меню, материал, сетка, крепление, физика и меню советов по синхронизации.", "이미지 메뉴 이름, 메뉴 이름, 머티리얼, 격자 보기, 부착, 물리 및 동기화 팁 메뉴를 설정합니다.", "图片菜单名称、菜单名称、材质、网格视图、附着、物理和同步提示菜单。", "圖片選單名稱、選單名稱、材質、網格檢視、附著、物理和同步提示選單。");
            Add("Material / shader of viewer", "ビューアーのマテリアル／シェーダー", "Материал / шейдер просмотра", "뷰어 머티리얼 / 셰이더", "查看器材质 / 着色器", "檢視器材質 / 著色器");
            Add("Chooses the PC material appearance. Automatic prefers lilToon when installed; Quest always uses opaque Mobile Toon Lit. Transparent atlas backgrounds use transparent materials, which can have sorting issues and overdraw.", "PC用の見た目を選択します。自動は導入済みのlilToonを優先します。Questは常に不透明のMobile Toon Litです。透明背景のアトラスは透明マテリアルを使い、描画順の問題や重ね描きの負荷が出ることがあります。", "Выбирает материал PC. Автоматический режим предпочитает установленный lilToon; Quest всегда использует непрозрачный Mobile Toon Lit. Прозрачный фон атласа требует прозрачных материалов, которые могут давать проблемы порядка отрисовки и overdraw.", "PC 머티리얼을 선택합니다. 자동은 설치된 lilToon을 우선하며 Quest는 항상 불투명 Mobile Toon Lit를 사용합니다. 투명 배경 아틀라스는 투명 머티리얼을 사용하며 정렬 문제와 오버드로가 생길 수 있습니다.", "选择 PC 材质外观。自动模式优先使用已安装的 lilToon；Quest 始终使用不透明 Mobile Toon Lit。透明背景图集使用透明材质，可能出现渲染顺序问题和重复绘制开销。", "選擇 PC 材質外觀。自動模式優先使用已安裝的 lilToon；Quest 一律使用不透明 Mobile Toon Lit。透明背景圖集使用透明材質，可能出現繪製順序問題和重複繪製負載。");
            Add("Copy My Material (experiment)", "自分のマテリアルをコピー（実験的）", "Копировать мой материал (эксперимент)", "내 머티리얼 복사 (실험)", "复制我的材质（实验）", "複製我的材質（實驗）");
            Add(ImageGalleryHelp.CopyMaterial,
                "自分のマテリアルをコピーし、コピー側の画像だけを差し替えます。変更されるのは次の項目だけです: _MainTex とそのタイリング／オフセット、Poiyomi の _MainTexUV, _MainTexPan, _MainTexStochastic, _MainPixelMode, _MainIgnoreTexAlpha, _EnableUVManipulation, _ParallaxEnabled, _EnableParallax, _UVSettings…0、lilToon の _MainTex_ScrollRotate, _ShiftBackfaceUV, _UseParallax, _UsePOM, _MainTexUVMode。元のマテリアルは変更されません。",
                "Копирует ваш материал и заменяет в копии только изображение. Меняются только эти поля: _MainTex и его тайлинг/смещение; Poiyomi _MainTexUV, _MainTexPan, _MainTexStochastic, _MainPixelMode, _MainIgnoreTexAlpha, _EnableUVManipulation, _ParallaxEnabled, _EnableParallax, _UVSettings…0; lilToon _MainTex_ScrollRotate, _ShiftBackfaceUV, _UseParallax, _UsePOM, _MainTexUVMode. Исходный материал не меняется.",
                "내 머티리얼을 복사하고 복사본의 이미지만 바꿉니다. 변경되는 항목은 다음뿐입니다: _MainTex와 타일링/오프셋, Poiyomi _MainTexUV, _MainTexPan, _MainTexStochastic, _MainPixelMode, _MainIgnoreTexAlpha, _EnableUVManipulation, _ParallaxEnabled, _EnableParallax, _UVSettings…0, lilToon _MainTex_ScrollRotate, _ShiftBackfaceUV, _UseParallax, _UsePOM, _MainTexUVMode. 원본 머티리얼은 변경되지 않습니다.",
                "复制你的材质，并只替换副本上的图片。只会修改以下字段：_MainTex 及其平铺/偏移；Poiyomi 的 _MainTexUV, _MainTexPan, _MainTexStochastic, _MainPixelMode, _MainIgnoreTexAlpha, _EnableUVManipulation, _ParallaxEnabled, _EnableParallax, _UVSettings…0；lilToon 的 _MainTex_ScrollRotate, _ShiftBackfaceUV, _UseParallax, _UsePOM, _MainTexUVMode。源材质不会被修改。",
                "複製你的材質，並只替換副本上的圖片。只會修改以下欄位：_MainTex 及其平鋪/偏移；Poiyomi 的 _MainTexUV, _MainTexPan, _MainTexStochastic, _MainPixelMode, _MainIgnoreTexAlpha, _EnableUVManipulation, _ParallaxEnabled, _EnableParallax, _UVSettings…0；lilToon 的 _MainTex_ScrollRotate, _ShiftBackfaceUV, _UseParallax, _UsePOM, _MainTexUVMode。來源材質不會被修改。");
            Add(ImageGalleryHelp.CopyMaterialNote,
                "自分のマテリアルをコピー: 変わるのは画像だけです。つまりメインテクスチャ（_MainTex）、そのタイリング／オフセット、画像をずらすメインテクスチャのスクロール／UV効果です。それ以外はそのままコピーされます。元のマテリアルは変更されません。",
                "Копировать мой материал: меняется только изображение — основная текстура (_MainTex), её тайлинг/смещение и прокрутка/UV-эффекты, которые сдвигали бы её. Всё остальное копируется как есть. Исходный материал не меняется.",
                "내 머티리얼 복사: 바뀌는 것은 이미지뿐입니다. 즉 메인 텍스처(_MainTex), 그 타일링/오프셋, 이미지를 움직이는 메인 텍스처 스크롤/UV 효과입니다. 나머지는 그대로 복사됩니다. 원본 머티리얼은 변경되지 않습니다.",
                "复制我的材质：唯一的改动是图片，即主纹理（_MainTex）、其平铺/偏移，以及会让图片移动的主纹理滚动/UV 效果。其他设置原样复制。源材质不会被修改。",
                "複製我的材質：唯一的變更是圖片，即主貼圖（_MainTex）、其平鋪/偏移，以及會讓圖片移動的主貼圖捲動/UV 效果。其他設定原樣複製。來源材質不會被修改。");
            Add("Grid View", "グリッド表示", "Сетка", "격자 보기", "网格视图", "網格檢視");
            Add("Shows all images together. Adds one mesh and material slot per atlas. Hidden meshes still count toward the avatar performance rank.", "全画像を一覧表示します。アトラスごとにメッシュとマテリアルスロットを1つ追加します。非表示でもパフォーマンスランクに数えられます。", "Показывает все изображения вместе. Добавляет меш и слот материала на каждый атлас. Скрытые меши тоже учитываются в рейтинге.", "모든 이미지를 함께 표시합니다. 아틀라스마다 메시와 머티리얼 슬롯을 하나 추가합니다. 숨겨진 메시도 성능 등급에 포함됩니다.", "同时显示所有图片。每个图集增加一个网格和材质槽，隐藏网格也计入性能评级。", "同時顯示所有圖片。每個圖集增加一個網格和材質槽，隱藏網格也計入效能評級。");
            Add("Do not add hand constraint", "手へのコンストレイントを追加しない", "Не добавлять привязку к руке", "손 컨스트레인트를 추가하지 않음", "不添加手部约束", "不加入手部約束");
            Add("Removes the Hand Constraint menu toggle and the right-hand bone proxy on MainViewerRoot/RightHandPosition. The viewer always stays at its chest position.", "Hand Constraintのメニューと、MainViewerRoot/RightHandPositionの右手ボーンプロキシを削除します。ビューアーは常に胸の位置に留まります。", "Удаляет переключатель Hand Constraint и прокси кости правой руки на MainViewerRoot/RightHandPosition. Просмотр всегда остаётся у груди.", "Hand Constraint 메뉴 토글과 MainViewerRoot/RightHandPosition의 오른손 본 프록시를 제거합니다. 뷰어는 항상 가슴 위치에 있습니다.", "移除 Hand Constraint 菜单开关和 MainViewerRoot/RightHandPosition 上的右手骨骼代理。查看器始终停留在胸前位置。", "移除 Hand Constraint 選單開關和 MainViewerRoot/RightHandPosition 上的右手骨骼代理。檢視器一律停留在胸前位置。");
            Add("Remove PhysBone", "PhysBoneを削除", "Удалить PhysBone", "PhysBone 제거", "移除 PhysBone", "移除 PhysBone");
            Add("Removes the PhysBone on MainViewerRoot/MainViewerArmature/Bone1, reducing physics cost. The viewer no longer swings or responds to PhysBone grabbing.", "MainViewerRoot/MainViewerArmature/Bone1のPhysBoneを削除して物理負荷を減らします。揺れやPhysBoneによる掴み操作はなくなります。", "Удаляет PhysBone на MainViewerRoot/MainViewerArmature/Bone1, снижая нагрузку физики. Просмотр больше не качается и не реагирует на захват PhysBone.", "MainViewerRoot/MainViewerArmature/Bone1의 PhysBone을 제거해 물리 비용을 줄입니다. 흔들림과 PhysBone 잡기 반응이 사라집니다.", "移除 MainViewerRoot/MainViewerArmature/Bone1 上的 PhysBone 以减少物理开销。查看器不再摆动或响应 PhysBone 抓取。", "移除 MainViewerRoot/MainViewerArmature/Bone1 上的 PhysBone 以減少物理負載。檢視器不再擺動或回應 PhysBone 抓取。");
            Add("Filenames omit extensions and shorten long or duplicate labels without changing parameters. Numbers show the image order instead.", "ファイル名は拡張子を除き、長い名前や重複を整理します。パラメーターは変わりません。番号は画像順を表示します。", "Имена файлов отображаются без расширений, длинные и повторяющиеся сокращаются; параметры не меняются. Номера показывают порядок изображений.", "파일 이름은 확장자를 빼고 긴 이름과 중복을 정리하며 파라미터는 바꾸지 않습니다. 번호는 이미지 순서를 표시합니다.", "文件名会移除扩展名并缩短过长或重复的名称，不改变参数。编号则显示图片顺序。", "檔名會移除副檔名並縮短過長或重複的名稱，不改變參數。編號則顯示圖片順序。");
            Add("Quest", "Quest", "Quest", "Quest", "Quest", "Quest");
            Add(ImageGalleryHelp.Quest, "Quest専用のマテリアルを作成します。Quest対応は実験的で未検証です。ワールドドロップなど多くの機能がQuestでは動作せず、今後Quest向けの機能追加は予定していません。", "Создаёт материалы только для Quest. Поддержка Quest экспериментальная и не проверена: многие функции, например фиксация в мире, на Quest не работают, и новых функций для Quest не планируется.", "Quest 전용 머티리얼을 만듭니다. Quest 지원은 실험적이며 검증되지 않았습니다. 월드 드롭 등 많은 기능이 Quest에서 작동하지 않으며 앞으로 Quest 기능은 추가되지 않습니다.", "生成仅限 Quest 的材质。Quest 支持为实验性且未经测试：世界放置等许多功能在 Quest 上无法使用，今后也不会再增加 Quest 功能。", "產生僅限 Quest 的材質。Quest 支援為實驗性且未經測試：世界放置等許多功能在 Quest 上無法使用，今後也不會再增加 Quest 功能。");
            Add("Turn black filler background white", "黒い余白を白にする", "Сделать чёрный фон-заполнитель белым", "검은 여백 배경을 흰색으로", "将黑色填充背景改为白色", "將黑色填充背景改為白色");
            Add("Quest materials are opaque, so transparent atlas areas are filled with black. This fills them with white instead.", "Questのマテリアルは不透明なので、アトラスの透明部分は黒で埋められます。これをオンにすると白で埋めます。", "Материалы Quest непрозрачны, поэтому прозрачные области атласа заполняются чёрным. Эта опция заполняет их белым.", "Quest 머티리얼은 불투명하므로 아틀라스의 투명 영역이 검정으로 채워집니다. 이 옵션은 흰색으로 채웁니다.", "Quest 材质不透明，因此图集的透明区域会填充为黑色。启用后改为填充白色。", "Quest 材質不透明，因此圖集的透明區域會填充為黑色。啟用後改為填充白色。");
            Add("I understand how world drop and syncing works", "ワールドドロップと同期の仕組みを理解しています", "Я понимаю, как работают фиксация в мире и синхронизация", "월드 드롭과 동기화 방식을 이해했습니다", "我了解世界放置和同步的工作方式", "我了解世界放置和同步的運作方式");
            Add("Removes the Syncing Tips submenu from Settings. Leave this off to keep the in-menu reminders about world drop and late joiners.", "Settingsから「同期のヒント」サブメニューを削除します。ワールドドロップや途中参加者についてのメニュー内の注意を残す場合はオフのままにしてください。", "Удаляет подменю «Советы по синхронизации» из Settings. Оставьте выключенным, чтобы сохранить в меню подсказки о фиксации в мире и поздно подключившихся игроках.", "Settings에서 동기화 팁 하위 메뉴를 제거합니다. 월드 드롭과 늦게 들어온 플레이어에 대한 메뉴 안의 안내를 유지하려면 꺼 두세요.", "从 Settings 中移除同步提示子菜单。保持关闭可在菜单中保留关于世界放置和后加入玩家的提醒。", "從 Settings 中移除同步提示子選單。保持關閉可在選單中保留關於世界放置和後加入玩家的提醒。");
            Add(ImageGalleryHelp.Performance,
                "非表示コンポーネントも推定に含みます。最終アバターとダウンロードサイズはSDKビルドでのみ検証できます。\n\n（+値）はこのギャラリーによる推定増加分です。共有テクスチャは1回だけ数えます。バウンズと有効／無効の項目は加算されません。ギャラリーが変える項目だけを表示します。\n\n実際のパフォーマンスを測るには、anatawa12のActual Performance Window（vpm.anatawa12.com/gists/en/docs/reference/actual-performance-window/）などを使ってください。",
                "Оценка включает скрытые компоненты. Только сборка SDK проверяет итоговый аватар и размер загрузки.\n\n(+значение) — предполагаемый вклад этой галереи в аватар. Общие текстуры учитываются один раз. Габариты и флаги включения не суммируются. Показаны только показатели, которые меняет галерея.\n\nДля измерения фактической производительности используйте, например, Actual Performance Window от anatawa12 (vpm.anatawa12.com/gists/en/docs/reference/actual-performance-window/).",
                "예상에는 숨겨진 구성 요소도 포함됩니다. 최종 아바타와 다운로드 크기는 SDK 빌드로만 검증할 수 있습니다.\n\n(+값)은 이 갤러리로 인한 예상 증가량입니다. 공유 텍스처는 한 번만 계산합니다. 바운드와 활성화 여부는 더해지지 않습니다. 갤러리가 바꾸는 항목만 표시합니다.\n\n실제 성능을 측정하려면 anatawa12의 Actual Performance Window(vpm.anatawa12.com/gists/en/docs/reference/actual-performance-window/) 같은 도구를 사용하세요.",
                "估算包括隐藏组件。只有 SDK 构建才能验证最终化身和下载大小。\n\n（+数值）是此图库带来的预计增量。共享纹理仅计算一次。包围盒与启用/禁用状态不作加法计算。仅列出图库会改变的项目。\n\n要测量实际性能，请使用 anatawa12 的 Actual Performance Window（vpm.anatawa12.com/gists/en/docs/reference/actual-performance-window/）等工具。",
                "估算包括隱藏元件。只有 SDK 建置才能驗證最終虛擬人偶和下載大小。\n\n（+數值）是此圖庫帶來的預估增量。共用貼圖僅計算一次。邊界框與啟用/停用狀態不作加法計算。僅列出圖庫會改變的項目。\n\n要測量實際效能，請使用 anatawa12 的 Actual Performance Window（vpm.anatawa12.com/gists/en/docs/reference/actual-performance-window/）等工具。");
            Add(ImageGalleryPerformance.SkippedPlatform, "このアバターには、このプラットフォーム用に作成されていないギャラリーがあります。現在のマテリアルで推定しています。", "На аватаре есть галерея, созданная не для этой платформы; она оценивается с текущими материалами.", "이 아바타에 이 플랫폼용으로 만들지 않은 갤러리가 있습니다. 현재 머티리얼로 예상합니다.", "此化身上有未针对此平台生成的图库，按其当前材质估算。", "此虛擬人偶上有未針對此平台建立的圖庫，按其目前材質估算。");
            Add(ImageGalleryBuildPanel.AddedMessage,
                "ステップ2完了。{0}に追加しました。プレハブ: {1}。Gesture Managerで試して位置がおかしい場合は、{2}/MainViewerRoot にある「DefaultPosition」（胸の位置）と「RightHandPosition」を動かしてください。",
                "Шаг 2 завершён. Добавлено на {0}. Префаб: {1}. Если после проверки в Gesture Manager положение неудачное, переместите «DefaultPosition» (позиция у груди) и «RightHandPosition» в {2}/MainViewerRoot.",
                "2단계 완료. {0}에 추가했습니다. 프리팹: {1}. Gesture Manager에서 테스트한 뒤 위치가 어색하면 {2}/MainViewerRoot의 \"DefaultPosition\"(가슴 위치)과 \"RightHandPosition\"을 옮기세요.",
                "步骤 2 已完成。已添加到 {0}。预制件：{1}。如果在 Gesture Manager 中测试后位置不合适，请移动 {2}/MainViewerRoot 下的“DefaultPosition”（胸前位置）和“RightHandPosition”。",
                "步驟 2 已完成。已新增至 {0}。Prefab：{1}。如果在 Gesture Manager 中測試後位置不合適，請移動 {2}/MainViewerRoot 下的「DefaultPosition」（胸前位置）和「RightHandPosition」。");
            Add(ImageGalleryBuildPanel.AddMessage,
                "ステップ2完了。{0}をアバターに追加してください。プレハブ: {1}。Gesture Managerで試して位置がおかしい場合は、{2}/MainViewerRoot にある「DefaultPosition」（胸の位置）と「RightHandPosition」を動かしてください。",
                "Шаг 2 завершён. Добавьте {0} на аватар. Префаб: {1}. Если после проверки в Gesture Manager положение неудачное, переместите «DefaultPosition» (позиция у груди) и «RightHandPosition» в {2}/MainViewerRoot.",
                "2단계 완료. {0}을(를) 아바타에 추가하세요. 프리팹: {1}. Gesture Manager에서 테스트한 뒤 위치가 어색하면 {2}/MainViewerRoot의 \"DefaultPosition\"(가슴 위치)과 \"RightHandPosition\"을 옮기세요.",
                "步骤 2 已完成。请将 {0} 添加到化身。预制件：{1}。如果在 Gesture Manager 中测试后位置不合适，请移动 {2}/MainViewerRoot 下的“DefaultPosition”（胸前位置）和“RightHandPosition”。",
                "步驟 2 已完成。請將 {0} 新增至虛擬人偶。Prefab：{1}。如果在 Gesture Manager 中測試後位置不合適，請移動 {2}/MainViewerRoot 下的「DefaultPosition」（胸前位置）和「RightHandPosition」。");
            Add(ImageGalleryBuildPanel.CreatedMessage,
                "Hierarchyで「{0}」をアバターのルートGameObjectにドラッグ＆ドロップしてください。\n\nGesture Managerで試して位置がおかしい場合は、{0}/MainViewerRoot にある「DefaultPosition」（胸の位置）と「RightHandPosition」を動かしてください。",
                "В окне Hierarchy перетащите «{0}» на корневой GameObject вашего аватара.\n\nЕсли после проверки в Gesture Manager положение неудачное, переместите «DefaultPosition» (позиция у груди) и «RightHandPosition» в {0}/MainViewerRoot.",
                "Hierarchy에서 \"{0}\"을(를) 아바타의 루트 GameObject로 끌어다 놓으세요.\n\nGesture Manager에서 테스트한 뒤 위치가 어색하면 {0}/MainViewerRoot의 \"DefaultPosition\"(가슴 위치)과 \"RightHandPosition\"을 옮기세요.",
                "在 Hierarchy 中将“{0}”拖放到化身的根 GameObject 上。\n\n如果在 Gesture Manager 中测试后位置不合适，请移动 {0}/MainViewerRoot 下的“DefaultPosition”（胸前位置）和“RightHandPosition”。",
                "在 Hierarchy 中將「{0}」拖放到虛擬人偶的根 GameObject 上。\n\n如果在 Gesture Manager 中測試後位置不合適，請移動 {0}/MainViewerRoot 下的「DefaultPosition」（胸前位置）和「RightHandPosition」。");
            Add("This Poiyomi version could not switch the material to Transparent. Use a black or white atlas background, or another shader.",
                "このPoiyomiのバージョンではマテリアルを透明に切り替えられませんでした。黒または白のアトラス背景にするか、別のシェーダーを使ってください。",
                "Эта версия Poiyomi не смогла переключить материал в прозрачный режим. Используйте чёрный или белый фон атласа или другой шейдер.",
                "이 Poiyomi 버전에서는 머티리얼을 투명으로 전환할 수 없습니다. 검정 또는 흰색 아틀라스 배경이나 다른 셰이더를 사용하세요.",
                "此 Poiyomi 版本无法将材质切换为透明。请使用黑色或白色图集背景，或改用其他着色器。",
                "此 Poiyomi 版本無法將材質切換為透明。請使用黑色或白色圖集背景，或改用其他著色器。");
            // Avatar menu titles, translated at build time
            Add("Settings", "設定", "Настройки", "설정", "设置", "設定");
            Add("Hide Images", "画像を隠す", "Скрыть изображения", "이미지 숨기기", "隐藏图片", "隱藏圖片");
            Add("Hand Constraint", "手に固定", "Привязка к руке", "손에 고정", "固定到手上", "固定到手上");
            Add("Resize", "サイズ変更", "Размер", "크기 조절", "调整大小", "調整大小");
            Add("World Drop", "ワールドに置く", "Оставить в мире", "월드에 두기", "放置到世界", "放置到世界");
            Add("Grid World Drop", "グリッドをワールドに置く", "Оставить сетку в мире", "격자를 월드에 두기", "将网格放置到世界", "將網格放置到世界");
            Add("Disable Next/Previous Contacts", "次へ／前へのタッチを無効化", "Отключить касания «вперёд / назад»", "다음/이전 터치 끄기", "禁用上一张/下一张触碰", "停用上一張/下一張觸碰");
            // Syncing Tips: authored in the template; only the text after each rich-text prefix is translated.
            Add("Syncing Tips", "同期のヒント", "Советы по синхронизации", "동기화 팁", "同步提示", "同步提示");
            Add("After using world drop, stay still for about 1 second. If you move right away, the object may end up in a different position for other players.",
                "ワールドドロップの後は約1秒間じっとしてください。すぐに動くと、他のプレイヤーには違う位置に見えることがあります。",
                "После фиксации в мире постойте неподвижно около 1 секунды. Если сразу двинуться, другие игроки могут увидеть объект в другом месте.",
                "월드 드롭 후 약 1초 동안 움직이지 마세요. 바로 움직이면 다른 플레이어에게는 다른 위치에 보일 수 있습니다.",
                "放置到世界后请保持静止约 1 秒。如果立即移动，其他玩家看到的位置可能会不同。",
                "放置到世界後請保持靜止約 1 秒。如果立即移動，其他玩家看到的位置可能會不同。");
            Add("Players who load your avatar late may see the ImageGallery in a different position. If that happens, world drop again so it syncs for them.",
                "後からアバターを読み込んだプレイヤーには、ImageGalleryが違う位置に見えることがあります。その場合はもう一度ワールドドロップすると同期されます。",
                "Игроки, которые загрузят ваш аватар позже, могут увидеть ImageGallery в другом месте. В этом случае зафиксируйте её в мире ещё раз, чтобы она синхронизировалась.",
                "아바타를 늦게 불러온 플레이어에게는 ImageGallery가 다른 위치에 보일 수 있습니다. 그럴 때는 다시 월드 드롭하면 동기화됩니다.",
                "较晚加载你化身的玩家可能会看到 ImageGallery 在不同的位置。遇到这种情况时，再放置到世界一次即可同步。",
                "較晚載入你虛擬人偶的玩家可能會看到 ImageGallery 在不同的位置。遇到這種情況時，再放置到世界一次即可同步。");
            Add("Made by jwwwun and frozenalex", "制作: jwwwun、frozenalex", "Авторы: jwwwun и frozenalex", "제작: jwwwun, frozenalex", "制作：jwwwun、frozenalex", "製作：jwwwun、frozenalex");
        }
    }
}
#endif
