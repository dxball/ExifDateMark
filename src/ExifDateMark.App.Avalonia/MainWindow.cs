using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using ExifDateMark.Core;
using ExifDateMark.Imaging.Magick;

namespace ExifDateMark.App.Avalonia;

public sealed class MainWindow : Window
{
    private static readonly string[] PhotoExtensions =
        [".jpg", ".jpeg", ".png", ".webp", ".tif", ".tiff", ".bmp", ".heic", ".heif"];

    internal static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Text =
        new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["zh-TW"] = new Dictionary<string, string>
            {
                ["Filter"]="篩選",["All"]="全部",["Processable"]="可處理",["Skipped"]="已跳過",["SelectProcessable"]="全選可處理",["SelectNone"]="全不選",["Invert"]="反選",["Counts"]="共 {0}，勾選 {1}，可處理 {2}，問題 {3}",["SortBy"]="排序",["SortName"]="檔名",["SortFormat"]="格式",["SortSize"]="尺寸",["SortTime"]="EXIF 時間",["SortSource"]="來源",["SortStatus"]="狀態",["RetryFailed"]="重試失敗",["ExportReport"]="匯出報告",["OpenOutputFolder"]="開啟輸出資料夾",["OpenOriginalFolder"]="開啟原圖所在資料夾",["CopyPath"]="複製完整路徑",["Rescan"]="重新掃描 EXIF",["OpenOutputLocation"]="開啟輸出檔案位置",["RemoveFromList"]="從清單移除",["NoProcessable"]="沒有可處理的照片。",["MissingCount"]="有 {0} 張原始照片已不存在，請重新掃描或移除後再處理。",["NoOutputFolder"]="尚未選擇輸出資料夾。",["OutputNotWritable"]="輸出資料夾無法寫入：{0}（{1}）",["DiskSpace"]="磁碟空間可能不足：預估需要約 {0} MB，{1} 剩餘約 {2} MB。",["ReportExported"]="報告已匯出：{0}",
                ["Title"] = "ExifDateMark－照片日期時間浮水印", ["AddPhotos"] = "加入照片",
                ["AddFolder"] = "加入資料夾", ["IncludeSubfolders"] = "含子資料夾",
                ["RemoveSelected"] = "移除選取", ["Clear"] = "清除清單", ["Photos"] = "照片",
                ["Preview"] = "預覽", ["Settings"] = "設定", ["SectionWatermarkStyle"] = "浮水印樣式", ["SectionOutput"] = "輸出", ["SectionAdvancedPrivacy"] = "進階與隱私", ["Shadow"] = "陰影",
                ["Outline"] = "外框 %", ["PreserveExif"] = "保留 EXIF", ["RemoveGps"] = "移除 GPS",
                ["SetFileTime"] = "輸出檔案時間設為拍攝時間", ["Quality"] = "品質",
                ["OutputFormat"] = "輸出格式", ["KeepOriginal"] = "保持原格式",
                ["OutputLocation"] = "輸出位置", ["OriginalFolder"] = "原資料夾",
                ["Timestamped"] = "timestamped 子資料夾", ["CustomFolder"] = "自訂資料夾",
                ["ChooseFolder"] = "選擇…", ["ProcessCurrent"] = "處理目前照片",
                ["ProcessChecked"] = "▶ 開始處理勾選照片", ["Cancel"] = "取消", ["Fit"] = "符合視窗", ["ViewWatermark"] = "檢視浮水印", ["Original"] = "原圖對照",
                ["Language"] = "語言", ["FollowWindows"] = "跟隨 Windows",
                ["Theme"] = "主題", ["ThemeSystem"] = "跟隨系統", ["ThemeDark"] = "深色", ["ThemeLight"] = "淺色",
                ["TextColor"] = "文字顏色", ["ShadowColor"] = "陰影顏色", ["OutlineColor"] = "外框顏色", ["Preset"] = "顏色組合",
                ["Custom"] = "自訂", ["Ready"] = "就緒", ["NoExif"] = "無 EXIF 時間",
                ["Unsupported"] = "不支援", ["Missing"] = "檔案不存在", ["Failed"] = "失敗",
                ["Completed"] = "完成", ["Processing"] = "處理中", ["Scanning"] = "掃描中",
                ["Done"] = "完成 {0}、失敗 {1}、取消 {2}", ["Eta"] = "預估剩餘 {0}",
                ["Calculating"] = "計算中…", ["About"] = "關於", ["Version"] = "版本", ["Author"] = "作者",
                ["OfflineExplanation"] = "ExifDateMark 完全離線處理照片，不會連網或上傳照片。",
                ["ThirdPartyLicenses"] = "第三方授權", ["OpenSettingsFolder"] = "開啟設定資料夾",
                ["OpenLogsFolder"] = "開啟記錄資料夾", ["CopyDiagnostics"] = "複製診斷資訊", ["Close"] = "關閉",
                ["OutputFileNameFormat"] = "輸出檔名格式", ["FileNameExample"] = "範例",
                ["FileNameFormatEmptyFallback"] = "空白將使用預設 %name_timestamp",
                ["FileNameFormatUnknownTokens"] = "未知代碼",
                ["FileNameFormatHelp"] = "可用代碼（日期時間取自 EXIF）：\n%name　原檔名（不含副檔名）\n%date　日期 yyyyMMdd\n%time　時間 HHmmss（24 小時制）\n%yyyy　年（4 位）　%yy　年（2 位）\n%MM　月　%dd　日\n%hh　時（24 小時制）　%mm　分　%ss　秒\n※ %MM 是月、%mm 是分，大小寫不同\n%no　流水號（至少 2 位，如 01）；%no3 為 3 位（如 001）\n%ext　原副檔名（不含點）\n%%　百分號 %\n副檔名依輸出格式自動加上，不用寫在格式裡。\n預設：%name_timestamp\n範例：%date_%time_%name_%no → 20261220_093538_IMG_1606_01.jpg",
            },
            ["en-US"] = new Dictionary<string, string>
            {
                ["Filter"]="Filter",["All"]="All",["Processable"]="Processable",["Skipped"]="Skipped",["SelectProcessable"]="Select processable",["SelectNone"]="Select none",["Invert"]="Invert",["Counts"]="Total {0}, checked {1}, processable {2}, problems {3}",["SortBy"]="Sort by",["SortName"]="Name",["SortFormat"]="Format",["SortSize"]="Dimensions",["SortTime"]="EXIF time",["SortSource"]="Source",["SortStatus"]="Status",["RetryFailed"]="Retry failed",["ExportReport"]="Export report",["OpenOutputFolder"]="Open output folder",["OpenOriginalFolder"]="Open original folder",["CopyPath"]="Copy full path",["Rescan"]="Rescan EXIF",["OpenOutputLocation"]="Open output location",["RemoveFromList"]="Remove from list",["NoProcessable"]="No processable photos.",["MissingCount"]="{0} original photo(s) no longer exist. Rescan or remove them first.",["NoOutputFolder"]="No output folder selected.",["OutputNotWritable"]="Output folder is not writable: {0} ({1})",["DiskSpace"]="Disk space may be insufficient: estimated {0} MB needed, {1} has about {2} MB free.",["ReportExported"]="Report exported: {0}",
                ["Title"] = "ExifDateMark – Photo Date & Time Watermark", ["AddPhotos"] = "Add photos",
                ["AddFolder"] = "Add folder", ["IncludeSubfolders"] = "Include subfolders",
                ["RemoveSelected"] = "Remove selected", ["Clear"] = "Clear list", ["Photos"] = "Photos",
                ["Preview"] = "Preview", ["Settings"] = "Settings", ["SectionWatermarkStyle"] = "Watermark style", ["SectionOutput"] = "Output", ["SectionAdvancedPrivacy"] = "Advanced & privacy", ["Shadow"] = "Shadow",
                ["Outline"] = "Outline %", ["PreserveExif"] = "Preserve EXIF", ["RemoveGps"] = "Remove GPS",
                ["SetFileTime"] = "Set output file time to capture time", ["Quality"] = "Quality",
                ["OutputFormat"] = "Output format", ["KeepOriginal"] = "Keep original",
                ["OutputLocation"] = "Output location", ["OriginalFolder"] = "Original folder",
                ["Timestamped"] = "timestamped subfolder", ["CustomFolder"] = "Custom folder",
                ["ChooseFolder"] = "Choose…", ["ProcessCurrent"] = "Process current photo",
                ["ProcessChecked"] = "▶ Start processing checked photos", ["Cancel"] = "Cancel", ["Fit"] = "Fit window", ["ViewWatermark"] = "View watermark", ["Original"] = "Hold: original",
                ["Language"] = "Language", ["FollowWindows"] = "Follow Windows",
                ["Theme"] = "Theme", ["ThemeSystem"] = "System", ["ThemeDark"] = "Dark", ["ThemeLight"] = "Light",
                ["TextColor"] = "Text color", ["ShadowColor"] = "Shadow color", ["OutlineColor"] = "Outline color", ["Preset"] = "Color preset",
                ["Custom"] = "Custom", ["Ready"] = "Ready", ["NoExif"] = "No EXIF time",
                ["Unsupported"] = "Unsupported", ["Missing"] = "File missing", ["Failed"] = "Failed",
                ["Completed"] = "Completed", ["Processing"] = "Processing", ["Scanning"] = "Scanning",
                ["Done"] = "Done {0}, failed {1}, cancelled {2}", ["Eta"] = "ETA {0}",
                ["Calculating"] = "Calculating…", ["About"] = "About", ["Version"] = "Version", ["Author"] = "Author",
                ["OfflineExplanation"] = "ExifDateMark processes photos fully offline. It does not connect to the internet or upload photos.",
                ["ThirdPartyLicenses"] = "Third-party licenses", ["OpenSettingsFolder"] = "Open settings folder",
                ["OpenLogsFolder"] = "Open logs folder", ["CopyDiagnostics"] = "Copy diagnostics", ["Close"] = "Close",
                ["OutputFileNameFormat"] = "Output file name format", ["FileNameExample"] = "Example",
                ["FileNameFormatEmptyFallback"] = "Empty uses the default %name_timestamp",
                ["FileNameFormatUnknownTokens"] = "Unknown tokens",
                ["FileNameFormatHelp"] = "Tokens (date/time come from EXIF):\n%name　original file name (no extension)\n%date　date yyyyMMdd\n%time　time HHmmss (24-hour)\n%yyyy　year (4 digits)　%yy　year (2 digits)\n%MM　month　%dd　day\n%hh　hour (24-hour)　%mm　minute　%ss　second\nNote: %MM is month, %mm is minute (case matters)\n%no　sequence number (at least 2 digits, e.g. 01); %no3 = 3 digits (e.g. 001)\n%ext　original extension (no dot)\n%%　percent sign %\nThe extension is added automatically from the output format; do not include it.\nDefault: %name_timestamp\nExample: %date_%time_%name_%no → 20261220_093538_IMG_1606_01.jpg",
            },
            ["ja-JP"] = new Dictionary<string, string>
            {
                ["Filter"]="フィルター",["All"]="すべて",["Processable"]="処理可能",["Skipped"]="スキップ",["SelectProcessable"]="処理可能を全選択",["SelectNone"]="選択解除",["Invert"]="選択を反転",["Counts"]="合計 {0}、チェック {1}、処理可能 {2}、問題 {3}",["SortBy"]="並べ替え",["SortName"]="ファイル名",["SortFormat"]="形式",["SortSize"]="サイズ",["SortTime"]="EXIF 日時",["SortSource"]="ソース",["SortStatus"]="状態",["RetryFailed"]="失敗を再試行",["ExportReport"]="レポートを出力",["OpenOutputFolder"]="出力フォルダーを開く",["OpenOriginalFolder"]="元のフォルダーを開く",["CopyPath"]="フルパスをコピー",["Rescan"]="EXIF を再スキャン",["OpenOutputLocation"]="出力ファイルの場所を開く",["RemoveFromList"]="リストから削除",["NoProcessable"]="処理可能な写真がありません。",["MissingCount"]="元の写真 {0} 枚が存在しません。再スキャンするか削除してください。",["NoOutputFolder"]="出力フォルダーが選択されていません。",["OutputNotWritable"]="出力フォルダーに書き込めません：{0}（{1}）",["DiskSpace"]="ディスク容量が不足している可能性があります：約 {0} MB 必要、{1} の空きは約 {2} MB。",["ReportExported"]="レポートを出力しました：{0}",
                ["Title"] = "ExifDateMark – 写真日時透かし", ["AddPhotos"] = "写真を追加",
                ["AddFolder"] = "フォルダーを追加", ["IncludeSubfolders"] = "サブフォルダーを含む",
                ["RemoveSelected"] = "選択を削除", ["Clear"] = "リストをクリア", ["Photos"] = "写真",
                ["Preview"] = "プレビュー", ["Settings"] = "設定", ["SectionWatermarkStyle"] = "透かしスタイル", ["SectionOutput"] = "出力", ["SectionAdvancedPrivacy"] = "詳細とプライバシー", ["Shadow"] = "影",
                ["Outline"] = "輪郭 %", ["PreserveExif"] = "EXIF を保持", ["RemoveGps"] = "GPS を削除",
                ["SetFileTime"] = "出力ファイル時刻を撮影時刻にする", ["Quality"] = "品質",
                ["OutputFormat"] = "出力形式", ["KeepOriginal"] = "元の形式を保持",
                ["OutputLocation"] = "出力先", ["OriginalFolder"] = "元のフォルダー",
                ["Timestamped"] = "timestamped サブフォルダー", ["CustomFolder"] = "カスタムフォルダー",
                ["ChooseFolder"] = "選択…", ["ProcessCurrent"] = "現在の写真を処理",
                ["ProcessChecked"] = "▶ チェックした写真の処理を開始", ["Cancel"] = "キャンセル",
                ["Fit"] = "ウィンドウに合わせる", ["ViewWatermark"] = "透かしを表示", ["Original"] = "長押し：原画", ["Language"] = "言語",
                ["FollowWindows"] = "Windows に従う", ["Theme"] = "テーマ", ["ThemeSystem"] = "システム", ["ThemeDark"] = "ダーク", ["ThemeLight"] = "ライト", ["TextColor"] = "文字色",
                ["ShadowColor"] = "影の色", ["OutlineColor"] = "輪郭色", ["Preset"] = "色の組み合わせ", ["Custom"] = "カスタム",
                ["Ready"] = "準備完了", ["NoExif"] = "EXIF 時刻なし", ["Unsupported"] = "未対応",
                ["Missing"] = "ファイルがありません", ["Failed"] = "失敗", ["Completed"] = "完了",
                ["Processing"] = "処理中", ["Scanning"] = "スキャン中",
                ["Done"] = "完了 {0}、失敗 {1}、キャンセル {2}", ["Eta"] = "残り約 {0}",
                ["Calculating"] = "計算中…", ["About"] = "このアプリについて", ["Version"] = "バージョン", ["Author"] = "作者",
                ["OfflineExplanation"] = "ExifDateMark は写真を完全にオフラインで処理します。インターネット接続や写真のアップロードは行いません。",
                ["ThirdPartyLicenses"] = "サードパーティライセンス", ["OpenSettingsFolder"] = "設定フォルダーを開く",
                ["OpenLogsFolder"] = "ログフォルダーを開く", ["CopyDiagnostics"] = "診断情報をコピー", ["Close"] = "閉じる",
                ["OutputFileNameFormat"] = "出力ファイル名形式", ["FileNameExample"] = "例",
                ["FileNameFormatEmptyFallback"] = "空欄の場合は既定の %name_timestamp を使用",
                ["FileNameFormatUnknownTokens"] = "不明なコード",
                ["FileNameFormatHelp"] = "コード（日時は EXIF から取得）：\n%name　元のファイル名（拡張子なし）\n%date　日付 yyyyMMdd\n%time　時刻 HHmmss（24時間）\n%yyyy　年（4桁）　%yy　年（2桁）\n%MM　月　%dd　日\n%hh　時（24時間）　%mm　分　%ss　秒\n※ %MM は月、%mm は分（大文字・小文字が異なります）\n%no　連番（2桁以上、例 01）；%no3 は3桁（例 001）\n%ext　元の拡張子（ドットなし）\n%%　パーセント %\n拡張子は出力形式に応じて自動で付くため、形式に書く必要はありません。\n既定：%name_timestamp\n例：%date_%time_%name_%no → 20261220_093538_IMG_1606_01.jpg",
            },
        };

    private sealed class PhotoItem(PhotoScanResult scan) : INotifyPropertyChanged
    {
        private bool _isChecked = scan.CanProcess;
        private PhotoScanResult _scan = scan;
        public event PropertyChangedEventHandler? PropertyChanged;
        public PhotoScanResult Scan => _scan;
        public bool IsChecked
        {
            get => _isChecked;
            set { _isChecked = value; PropertyChanged?.Invoke(this, new(nameof(IsChecked))); }
        }
        public string? OutputPath { get; set; }
        public string Display =>
            $"{_scan.FileName}  {_scan.Format}  {_scan.Width}×{_scan.Height}  " +
            $"{(_scan.ExifTime?.ToString("yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture) ?? "—")}  " +
            $"[{_scan.TimeSource}]  {_scan.Status}{(_scan.Message is null ? "" : "  " + _scan.Message)}";
        public void Update(PhotoScanResult scan)
        {
            _scan = scan;
            PropertyChanged?.Invoke(this, new(nameof(Display)));
        }
    }

    private readonly PhotoScanner _scanner = new();
    private readonly MagickImageProcessor _processor = new();
    private readonly SettingsStore _settingsStore = new(
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ExifDateMark", "settings.json"),
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "PhotoDateMark", "settings.json"));
    private readonly List<PhotoItem> _allItems = [];
    private readonly ObservableCollection<PhotoItem> _items = [];
    private readonly ComboBox _filter = new() { Width = 150 };
    private readonly ComboBox _sort = new() { Width = 150 };
    private readonly TextBlock _counts = new();
    private readonly Button _retryButton = new() { IsEnabled = false };
    private readonly Button _exportButton = new() { IsEnabled = false };
    private readonly Button _openOutputButton = new() { IsEnabled = false };
    private readonly List<ProcessingReportEntry> _lastReport = [];
    private string? _lastOutputFolder;
    private int _sortColumn = -1;
    private bool _sortAscending = true;
    private readonly ListBox _photoList = new() { BorderThickness = new Thickness(1) };
    private readonly PreviewControl _previewImage = new();
    private Bitmap? _watermarkBitmap;
    private Bitmap? _originalBitmap;
    private readonly TextBlock _status = new();
    private readonly TextBlock _eta = new();
    private readonly TextBlock _zoomLabel = new() { Text = "100%" };
    private readonly ProgressBar _progress = new() { Minimum = 0, Maximum = 1 };
    private readonly Dictionary<string, Control> _localized = [];
    private readonly ComboBox _preset = new() { Width = 200 };
    private readonly TextBox _textColorBox = new() { Width = 90 };
    private readonly TextBox _shadowColorBox = new() { Width = 90 };
    private readonly TextBox _outlineColorBox = new() { Width = 90 };
    private readonly ColorPicker _textColorPicker = new() { Width = 120 };
    private readonly ColorPicker _shadowColorPicker = new() { Width = 120 };
    private readonly ColorPicker _outlineColorPicker = new() { Width = 120 };
    private readonly CheckBox _shadow = new();
    private readonly CheckBox _preserveExif = new();
    private readonly CheckBox _removeGps = new();
    private readonly CheckBox _setFileTime = new();
    private readonly CheckBox _includeSubfolders = new();
    private readonly NumericUpDown _outline = new()
        { Minimum = 0, Maximum = 12, Increment = 0.5m, FormatString = "0.0", Width = 110 };
    private readonly NumericUpDown _quality = new()
        { Minimum = 70, Maximum = 100, Increment = 1, FormatString = "0", Width = 110 };
    private readonly ComboBox _outputFormat = new() { Width = 200 };
    private readonly ComboBox _outputLocation = new() { Width = 220 };
    private readonly ComboBox _language = new() { Width = 230 };
    private readonly ComboBox _theme = new() { Width = 120 };
    private bool _updatingThemeItems;
    private readonly TextBox _fileNameFormat = new() { Width = 300 };
    private readonly TextBlock _fileNameFormatInfo = new()
    {
        Text = "ⓘ",
        FontSize = 16,
        FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI, Inter"),
        Foreground = Brushes.DodgerBlue,
        Background = Brushes.Transparent,
        Padding = new Thickness(2, 0),
        VerticalAlignment = VerticalAlignment.Center,
        Cursor = new Cursor(StandardCursorType.Help),
    };
    private readonly TextBlock _fileNamePreview = new()
        { VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 520 };
    private readonly Button _cancelButton = new() { IsEnabled = false };
    private Button? _processCurrentButton;
    private Button? _processCheckedButton;
    private readonly Border _previewBorder;
    private Grid? _splitGrid;
    private AppSettings _settings = AppSettings.Default;
    private string _languageCode = "zh-TW";
    private bool _loading = true;
    private bool _busy;
    private CancellationTokenSource? _cancellation;
    private int _previewVersion;
    private CancellationTokenSource? _previewCts;
    private string? _originalCachePath;
    private readonly Border _previewBusy = new()
    {
        IsVisible = false, HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10),
        CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 4),
        Background = new SolidColorBrush(Color.FromArgb(180, 0, 0, 0)),
        Child = new TextBlock { Text = "更新預覽中…", Foreground = Brushes.White },
    };

    public MainWindow() : this(null)
    {
    }

    public MainWindow(IEnumerable<string>? initialPaths)
    {
        Width = 1280; Height = 800; MinWidth = 1000; MinHeight = 640;
        Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://ExifDateMark/Assets/ExifDateMark.png")));
        _settings = _settingsStore.Load().Settings;
        _languageCode = ResolveLanguage(_settings.Language);
        ApplyThemePreference(_settings.ThemePreference);
        Width = Math.Max(1000, _settings.WindowWidth);
        Height = Math.Max(640, _settings.WindowHeight);
        if (_settings.WindowLeft is { } winLeft && _settings.WindowTop is { } winTop)
        {
            // Only restore a position that intersects a current screen, so a
            // removed monitor cannot strand the window off-screen.
            var onScreen = Screens.All.Any(screen =>
                new PixelRect(winLeft, winTop, (int)Width, (int)Height).Intersects(screen.WorkingArea));
            if (onScreen) Position = new PixelPoint(winLeft, winTop);
        }
        if (_settings.WindowMaximized) WindowState = WindowState.Maximized;

        var addPhotos = LocalizedButton("AddPhotos");
        addPhotos.Click += async (_, _) => await AddPhotosAsync();
        var addFolder = LocalizedButton("AddFolder");
        addFolder.Click += async (_, _) => await AddFolderAsync();
        var remove = LocalizedButton("RemoveSelected");
        remove.Click += (_, _) => RemoveSelected();
        var clear = LocalizedButton("Clear");
        clear.Click += (_, _) => { _allItems.Clear(); RefreshList(); _previewImage.Source = null; UpdateStatus(); };
        var processCurrent = LocalizedButton("ProcessCurrent");
        _processCurrentButton = processCurrent;
        processCurrent.Click += async (_, _) =>
        {
            if (_photoList.SelectedItem is PhotoItem item) await ProcessAsync([item]);
        };
        var processChecked = LocalizedButton("ProcessChecked");
        _processCheckedButton = processChecked;
        processChecked.Classes.Add("primary");
        processChecked.Click += async (_, _) =>
            await ProcessAsync(_allItems.Where(i => i.IsChecked).ToList());
        var about = LocalizedButton("About");
        about.Click += async (_, _) =>
            await new AboutWindow(_languageCode).ShowDialog(this);
        Localized(_cancelButton, "Cancel");
        _cancelButton.Click += (_, _) => _cancellation?.Cancel();

        _language.ItemsSource = new[]
        {
            "跟隨 Windows / Follow Windows", "繁體中文（台灣） [zh-TW]",
            "English [en-US]", "日本語 [ja-JP]",
        };
        _language.SelectedIndex = _settings.Language switch
        { "zh-TW" => 1, "en-US" => 2, "ja-JP" => 3, _ => 0 };
        _language.SelectionChanged += (_, _) =>
        {
            var lang = _language.SelectedIndex switch
            { 1 => "zh-TW", 2 => "en-US", 3 => "ja-JP", _ => "FollowWindows" };
            _languageCode = ResolveLanguage(lang);
            ApplyLanguage();
            SaveSettings();
        };
        _theme.SelectedIndex = (int)_settings.ThemePreference;
        _theme.SelectionChanged += (_, _) =>
        {
            if (_loading || _updatingThemeItems || _theme.SelectedIndex < 0) return;
            ApplyThemePreference((ThemePreference)_theme.SelectedIndex);
            SaveSettings();
        };

        // Fluent spacing: 8 within a group, 16+separator between groups,
        // 16 from the surface edge. One accent (primary) action only.
        // Primary action lives only in the sticky bottom action bar so it
        // is always in the same, unmissable place.
        processCurrent.MinHeight = 44;
        processCurrent.Padding = new Thickness(16, 10);
        processCurrent.FontSize = 14;
        processChecked.MinHeight = 44;
        processChecked.MinWidth = 240;
        processChecked.Padding = new Thickness(24, 10);
        processChecked.FontSize = 15;
        processChecked.FontWeight = FontWeight.SemiBold;
        _language.Width = 200;
        static Border ToolbarSeparator() => new()
        {
            Width = 1, Height = 24, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 12, 8),
            Classes = { "separator" },
        };
        var toolbarLeft = new WrapPanel();
        foreach (var child in new Control[]
        {
            addPhotos, addFolder, LocalizedCheckBox(_includeSubfolders, "IncludeSubfolders"),
            ToolbarSeparator(), remove, clear,
        })
        {
            if (child is not Border) child.Margin = new Thickness(0, 0, 8, 8);
            if (child is Button or CheckBox) child.MinHeight = 32;
            toolbarLeft.Children.Add(child);
        }
        var toolbarRight = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            VerticalAlignment = VerticalAlignment.Top,
            Children = { LocalizedLabel("Language"), _language, LocalizedLabel("Theme"), _theme, about },
        };
        about.MinHeight = 32;
        _language.MinHeight = 32;
        _theme.MinHeight = 32;
        var toolbar = new Grid
        {
            Margin = new Thickness(16, 12, 16, 4),
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
        };
        Grid.SetColumn(toolbarLeft, 0);
        Grid.SetColumn(toolbarRight, 1);
        toolbar.Children.Add(toolbarLeft);
        toolbar.Children.Add(toolbarRight);

        _photoList.ItemsSource = _items;
        _photoList.ItemTemplate = new FuncDataTemplate<PhotoItem>((item, _) =>
        {
            // VirtualizingStackPanel may rebuild a recycled container with null
            // data while clearing; never dereference a null item.
            if (item is null) return new Border();
            var check = new CheckBox { IsChecked = item.IsChecked, IsEnabled = item.Scan.CanProcess };
            check.IsCheckedChanged += (_, _) => item.IsChecked = check.IsChecked == true;
            var text = new TextBlock { Text = item.Display, VerticalAlignment = VerticalAlignment.Center };
            item.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(PhotoItem.Display)) text.Text = item.Display;
                if (e.PropertyName == nameof(PhotoItem.IsChecked)) check.IsChecked = item.IsChecked;
            };
            return new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 6,
                Children = { check, text },
            };
        });
        _photoList.SelectionChanged += async (_, _) =>
        {
            UpdateFileNamePreview();
            await RefreshPreviewAsync();
        };
        _photoList.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Delete && !_busy) { RemoveSelected(); e.Handled = true; }
        };
        _photoList.ContextMenu = BuildContextMenu();
        _filter.SelectionChanged += (_, _) => { if (!_loading) RefreshList(); };
        _sort.SelectionChanged += (_, _) => { if (!_loading && _sort.SelectedIndex >= 0) SortByColumn(_sort.SelectedIndex); };
        var selectProcessable = LocalizedButton("SelectProcessable");
        selectProcessable.Click += (_, _) => SetChecked(i => i.Scan.CanProcess);
        var selectNone = LocalizedButton("SelectNone");
        selectNone.Click += (_, _) => SetChecked(_ => false);
        var invert = LocalizedButton("Invert");
        invert.Click += (_, _) => SetChecked(i => i.Scan.CanProcess && !i.IsChecked);
        Localized(_retryButton, "RetryFailed");
        _retryButton.Click += async (_, _) =>
            await ProcessAsync(_allItems.Where(i => i.Scan.Status == PhotoStatus.Failed).ToList());
        Localized(_exportButton, "ExportReport");
        _exportButton.Click += async (_, _) => await ExportReportAsync();
        Localized(_openOutputButton, "OpenOutputFolder");
        _openOutputButton.Click += (_, _) =>
        { if (_lastOutputFolder is not null) OpenFolder(_lastOutputFolder); };
        _filter.Width = 140; _filter.MinHeight = 32;
        _sort.Width = 140; _sort.MinHeight = 32;
        foreach (var b in new[] { selectProcessable, selectNone, invert, _retryButton, _exportButton, _openOutputButton })
        { b.MinHeight = 32; b.Margin = new Thickness(0, 0, 8, 8); }
        var filterRow = new WrapPanel();
        foreach (var c in new Control[]
            { LocalizedLabel("Filter"), _filter, LocalizedLabel("SortBy"), _sort })
        { c.Margin = new Thickness(0, 0, 8, 8); filterRow.Children.Add(c); }
        var selectionRow = new WrapPanel
            { Children = { selectProcessable, selectNone, invert } };
        var listToolbar = new StackPanel
        {
            Spacing = 0, Margin = new Thickness(0, 8, 0, 4),
            Children = { filterRow, selectionRow },
        };

        var left = new DockPanel { Margin = new Thickness(16, 4, 8, 12) };
        var photosLabel = LocalizedLabel("Photos");
        photosLabel.FontSize = 15;
        photosLabel.FontWeight = FontWeight.SemiBold;
        _counts.FontSize = 12;
        _counts.Classes.Add("secondary");
        _counts.Margin = new Thickness(0, 8, 0, 0);
        DockPanel.SetDock(photosLabel, Dock.Top);
        DockPanel.SetDock(listToolbar, Dock.Top);
        DockPanel.SetDock(_counts, Dock.Bottom);
        left.Children.Add(photosLabel);
        left.Children.Add(listToolbar);
        left.Children.Add(_counts);
        left.Children.Add(_photoList);

        var zoomIn = new Button { Content = "+" };
        var zoomOut = new Button { Content = "−" };
        var fit = LocalizedButton("Fit");
        var viewWatermark = LocalizedButton("ViewWatermark");
        var original = LocalizedButton("Original");
        zoomIn.Click += (_, _) => _previewImage.ZoomBy(1.25);
        zoomOut.Click += (_, _) => _previewImage.ZoomBy(1 / 1.25);
        fit.Click += (_, _) => _previewImage.Fit();
        viewWatermark.Click += (_, _) => _previewImage.ViewWatermark();
        original.AddHandler(PointerPressedEvent, (_, _) =>
        { if (_originalBitmap is not null) _previewImage.Source = _originalBitmap; },
            global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
        original.AddHandler(PointerReleasedEvent, (_, _) =>
        { if (_watermarkBitmap is not null) _previewImage.Source = _watermarkBitmap; },
            global::Avalonia.Interactivity.RoutingStrategies.Tunnel);
        _previewImage.ZoomChanged += zoom => _zoomLabel.Text = $"{zoom:P0}";
        var previewLabel = LocalizedLabel("Preview");
        previewLabel.FontSize = 15;
        previewLabel.FontWeight = FontWeight.SemiBold;
        _zoomLabel.Width = 48;
        _zoomLabel.TextAlignment = TextAlignment.Center;
        _zoomLabel.VerticalAlignment = VerticalAlignment.Center;
        foreach (var b in new[] { zoomOut, zoomIn, fit, viewWatermark, original })
        { b.MinHeight = 32; b.Padding = new Thickness(12, 6); }
        zoomOut.Width = 36; zoomIn.Width = 36;
        var previewToolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            Children =
            {
                previewLabel, ToolbarSeparator(), zoomOut, _zoomLabel, zoomIn,
                ToolbarSeparator(), fit, viewWatermark, original,
            },
        };
        foreach (var child in previewToolbar.Children)
            if (child is Border) child.Margin = new Thickness(4, 0, 4, 0);

        _previewBorder = new Border
        {
            Margin = new Thickness(0, 8, 0, 0), CornerRadius = new CornerRadius(12),
            ClipToBounds = true, Background = Brushes.DimGray,
            BorderThickness = new Thickness(1), Classes = { "card" },
            Child = new Grid { Children = { _previewImage, _previewBusy } },
        };

        _preset.ItemsSource = WatermarkColors.Presets.Select(p => p.Name)
            .Append("自訂 / Custom").ToList();
        _preset.SelectionChanged += async (_, _) =>
        {
            if (_loading || _preset.SelectedIndex < 0 ||
                _preset.SelectedIndex >= WatermarkColors.Presets.Count) return;
            var colors = WatermarkColors.Presets[_preset.SelectedIndex].Colors;
            _textColorBox.Text = colors.Text.ToHex();
            _shadowColorBox.Text = colors.Shadow.ToHex();
            _outlineColorBox.Text = colors.OutlineColor.ToHex();
            SyncColorPickers();
            SaveSettings();
            await RefreshPreviewAsync();
        };
        _textColorBox.LostFocus += async (_, _) => await OnCustomColorAsync();
        _shadowColorBox.LostFocus += async (_, _) => await OnCustomColorAsync();
        _outlineColorBox.LostFocus += async (_, _) => await OnCustomColorAsync();
        _textColorPicker.ColorChanged += async (_, e) =>
        {
            if (_loading) return;
            _textColorBox.Text = $"#{e.NewColor.R:X2}{e.NewColor.G:X2}{e.NewColor.B:X2}";
            await OnCustomColorAsync();
        };
        _shadowColorPicker.ColorChanged += async (_, e) =>
        {
            if (_loading) return;
            _shadowColorBox.Text = $"#{e.NewColor.R:X2}{e.NewColor.G:X2}{e.NewColor.B:X2}";
            await OnCustomColorAsync();
        };
        _outlineColorPicker.ColorChanged += async (_, e) =>
        {
            if (_loading) return;
            _outlineColorBox.Text = $"#{e.NewColor.R:X2}{e.NewColor.G:X2}{e.NewColor.B:X2}";
            await OnCustomColorAsync();
        };
        _shadow.IsCheckedChanged += async (_, _) => { SaveSettings(); await RefreshPreviewAsync(); };
        _outline.ValueChanged += async (_, _) => { SaveSettings(); await RefreshPreviewAsync(); };
        _preserveExif.IsCheckedChanged += (_, _) =>
        { _removeGps.IsEnabled = _preserveExif.IsChecked == true; SaveSettings(); };
        _removeGps.IsCheckedChanged += (_, _) => SaveSettings();
        _setFileTime.IsCheckedChanged += (_, _) => SaveSettings();
        _includeSubfolders.IsCheckedChanged += (_, _) => SaveSettings();
        _quality.ValueChanged += (_, _) => SaveSettings();
        _outputFormat.SelectionChanged += (_, _) => { SaveSettings(); UpdateFileNamePreview(); };
        _fileNameFormat.TextChanged += (_, _) => { SaveSettings(); UpdateFileNamePreview(); };
        _outputLocation.SelectionChanged += (_, _) => SaveSettings();

        var chooseFolder = LocalizedButton("ChooseFolder");
        chooseFolder.Click += async (_, _) =>
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(
                new FolderPickerOpenOptions { AllowMultiple = false });
            if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path)
            {
                _settings = _settings with { CustomOutputFolder = path };
                _outputLocation.SelectedIndex = 2;
                SaveSettings();
            }
        };

        // Settings: three titled cards across the full width (Gestalt
        // proximity + common region). Label column is a shared 104px edge,
        // 12px label-to-control, 8px between rows, 16px between cards,
        // uniform 32px control height.
        foreach (var c in new Control[]
        {
            _preset, _textColorPicker, _shadowColorPicker, _outlineColorPicker,
            _textColorBox, _shadowColorBox, _outlineColorBox, _shadow, _outline,
            _outputFormat, _outputLocation, chooseFolder, _quality,
            _preserveExif, _removeGps, _setFileTime, _fileNameFormat,
        }) { c.MinHeight = 32; c.VerticalAlignment = VerticalAlignment.Center; }
        foreach (var combo in new[] { _preset, _outputFormat, _outputLocation })
        { combo.Width = double.NaN; combo.HorizontalAlignment = HorizontalAlignment.Stretch; }
        foreach (var picker in new[] { _textColorPicker, _shadowColorPicker, _outlineColorPicker })
        { picker.Width = double.NaN; picker.MinWidth = 72; picker.HorizontalAlignment = HorizontalAlignment.Stretch; }
        foreach (var box in new[] { _textColorBox, _shadowColorBox, _outlineColorBox })
            box.Width = 88;
        _outline.Width = 104; _quality.Width = 104;
        _outline.HorizontalAlignment = HorizontalAlignment.Left;
        _quality.HorizontalAlignment = HorizontalAlignment.Left;
        _fileNameFormat.Width = double.NaN;
        _fileNameFormat.HorizontalAlignment = HorizontalAlignment.Stretch;
        _fileNamePreview.FontSize = 12;
        _fileNamePreview.Classes.Add("secondary");
        _fileNamePreview.MaxWidth = double.PositiveInfinity;

        Grid SettingRow(Control label, Control control)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("104,12,*") };
            Grid.SetColumn(label, 0);
            Grid.SetColumn(control, 2);
            row.Children.Add(label);
            row.Children.Add(control);
            return row;
        }
        Grid ColorRow(Control label, Control picker, Control hexBox)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("104,12,*,8,88") };
            Grid.SetColumn(label, 0);
            Grid.SetColumn(picker, 2);
            Grid.SetColumn(hexBox, 4);
            row.Children.Add(label);
            row.Children.Add(picker);
            row.Children.Add(hexBox);
            return row;
        }
        Border SectionCard(string headerKey, params Control[] rows)
        {
            var header = LocalizedLabel(headerKey);
            header.FontSize = 15;
            header.FontWeight = FontWeight.SemiBold;
            header.Margin = new Thickness(0, 0, 0, 4);
            var stack = new StackPanel { Spacing = 8 };
            stack.Children.Add(header);
            foreach (var row in rows) stack.Children.Add(row);
            return new Border
            {
                Padding = new Thickness(12),
                CornerRadius = new CornerRadius(8),
                Classes = { "card" },
                Child = stack,
            };
        }

        var shadowOutlineRow = new Grid
            { ColumnDefinitions = new ColumnDefinitions("*,Auto,8,104") };
        Grid.SetColumn(LocalizedCheckBox(_shadow, "Shadow"), 0);
        var outlineLabel = LocalizedLabel("Outline");
        Grid.SetColumn(outlineLabel, 1);
        Grid.SetColumn(_outline, 3);
        shadowOutlineRow.Children.Add(_shadow);
        shadowOutlineRow.Children.Add(outlineLabel);
        shadowOutlineRow.Children.Add(_outline);

        var watermarkCard = SectionCard("SectionWatermarkStyle",
            SettingRow(LocalizedLabel("Preset"), _preset),
            ColorRow(LocalizedLabel("TextColor"), _textColorPicker, _textColorBox),
            ColorRow(LocalizedLabel("ShadowColor"), _shadowColorPicker, _shadowColorBox),
            ColorRow(LocalizedLabel("OutlineColor"), _outlineColorPicker, _outlineColorBox),
            shadowOutlineRow);

        var locationRow = new Grid
            { ColumnDefinitions = new ColumnDefinitions("104,12,*,8,Auto") };
        var locationLabel = LocalizedLabel("OutputLocation");
        Grid.SetColumn(locationLabel, 0);
        Grid.SetColumn(_outputLocation, 2);
        Grid.SetColumn(chooseFolder, 4);
        locationRow.Children.Add(locationLabel);
        locationRow.Children.Add(_outputLocation);
        locationRow.Children.Add(chooseFolder);

        var fileNameFormatLabel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center,
        };
        fileNameFormatLabel.Children.Add(LocalizedLabel("OutputFileNameFormat"));
        fileNameFormatLabel.Children.Add(_fileNameFormatInfo);

        var outputCard = SectionCard("SectionOutput",
            SettingRow(LocalizedLabel("OutputFormat"), _outputFormat),
            locationRow,
            SettingRow(LocalizedLabel("Quality"), _quality),
            fileNameFormatLabel,
            _fileNameFormat,
            _fileNamePreview);

        var resultActions = new WrapPanel
            { Children = { _retryButton, _exportButton, _openOutputButton } };
        var advancedCard = SectionCard("SectionAdvancedPrivacy",
            LocalizedCheckBox(_preserveExif, "PreserveExif"),
            LocalizedCheckBox(_removeGps, "RemoveGps"),
            LocalizedCheckBox(_setFileTime, "SetFileTime"),
            new Border
            {
                Height = 1, Margin = new Thickness(0, 4, 0, 4),
                Classes = { "separator" },
            },
            resultActions);

        var settingsGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*"),
            ColumnSpacing = 16,
            Margin = new Thickness(16, 0, 16, 12),
        };
        Grid.SetColumn(watermarkCard, 0);
        Grid.SetColumn(outputCard, 1);
        Grid.SetColumn(advancedCard, 2);
        settingsGrid.Children.Add(watermarkCard);
        settingsGrid.Children.Add(outputCard);
        settingsGrid.Children.Add(advancedCard);
        // Scrolls only when the window is too short for the cards;
        // at 1280x800 everything is visible without scrolling.
        var settings = new ScrollViewer
        {
            Content = settingsGrid,
            MaxHeight = 340,
            HorizontalScrollBarVisibility =
                global::Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility =
                global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };

        var right = new DockPanel { Margin = new Thickness(8, 4, 16, 12) };
        DockPanel.SetDock(previewToolbar, Dock.Top);
        right.Children.Add(previewToolbar);
        right.Children.Add(_previewBorder);

        var ratio = Math.Clamp(_settings.SplitterRatio, 0.3, 0.75);
        var split = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions(
                $"{ratio * 100:0.##}*,6,{(1 - ratio) * 100:0.##}*"),
        };
        _splitGrid = split;
        var splitter = new GridSplitter
        {
            Width = 6,
            ResizeDirection = GridResizeDirection.Columns,
            Background = Brushes.Transparent,
        };
        splitter.DragCompleted += (_, _) => SaveSettings();
        Grid.SetColumn(left, 0);
        Grid.SetColumn(splitter, 1);
        Grid.SetColumn(right, 2);
        split.Children.Add(left);
        split.Children.Add(splitter);
        split.Children.Add(right);

        _cancelButton.MinHeight = 32;
        _cancelButton.Padding = new Thickness(16, 6);
        _eta.FontSize = 12;
        _eta.Classes.Add("secondary");
        _status.FontSize = 13;
        _progress.VerticalAlignment = VerticalAlignment.Center;
        var bottom = new DockPanel { Margin = new Thickness(16, 0, 16, 12) };
        DockPanel.SetDock(_cancelButton, Dock.Right);
        DockPanel.SetDock(_eta, Dock.Right);
        _eta.Margin = new Thickness(16, 0);
        _eta.VerticalAlignment = VerticalAlignment.Center;
        _status.Margin = new Thickness(0, 0, 16, 0);
        _status.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(_status, Dock.Left);
        bottom.Children.Add(_cancelButton);
        bottom.Children.Add(_eta);
        bottom.Children.Add(_status);
        bottom.Children.Add(_progress);

        // Sticky action bar directly above the progress row: secondary
        // action plain, primary action large accent-filled, right-aligned.
        var actionBar = new Border
        {
            Classes = { "actionbar" },
            Padding = new Thickness(16, 8),
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                Children = { processCurrent, processChecked },
            },
        };

        var root = new DockPanel();
        DockPanel.SetDock(toolbar, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        DockPanel.SetDock(actionBar, Dock.Bottom);
        DockPanel.SetDock(settings, Dock.Bottom);
        root.Children.Add(toolbar);
        root.Children.Add(bottom);
        root.Children.Add(actionBar);
        root.Children.Add(settings);
        root.Children.Add(split);
        Content = root;

        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, (_, e) => e.DragEffects = DragDropEffects.Copy);
        AddHandler(DragDrop.DropEvent, async (_, e) =>
        {
            var paths = e.DataTransfer.TryGetFiles()?
                .Select(f => f.TryGetLocalPath()).OfType<string>().ToList() ?? [];
            if (paths.Count > 0) await AddPathsAsync(paths);
        });

        // Keyboard shortcuts. Text-editing controls keep their own keys
        // (Ctrl+A / Delete inside a TextBox must not touch the photo list).
        AddHandler(KeyDownEvent, async (_, e) =>
        {
            var editing = e.Source is TextBox or NumericUpDown;
            var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
            var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            switch (e.Key)
            {
                case Key.O when ctrl && !shift && !_busy:
                    e.Handled = true; await AddPhotosAsync(); break;
                case Key.O when ctrl && shift && !_busy:
                    e.Handled = true; await AddFolderAsync(); break;
                case Key.Enter when ctrl && !_busy:
                    e.Handled = true;
                    await ProcessAsync(_allItems.Where(i => i.IsChecked).ToList());
                    break;
                case Key.A when ctrl && !shift && !editing:
                    e.Handled = true; SetChecked(i => i.Scan.CanProcess); break;
                case Key.A when ctrl && shift && !editing:
                    e.Handled = true; SetChecked(_ => false); break;
                case Key.Delete when !editing && !_busy:
                    e.Handled = true; RemoveSelected(); break;
                case Key.D0 when ctrl:
                    e.Handled = true; _previewImage.Fit(); break;
                case Key.D1 when ctrl:
                    e.Handled = true; _previewImage.ActualSize(); break;
                case Key.W when ctrl && !shift:
                    e.Handled = true; _previewImage.ViewWatermark(); break;
                case Key.F1:
                    e.Handled = true;
                    await new AboutWindow(_languageCode).ShowDialog(this);
                    break;
            }
        }, global::Avalonia.Interactivity.RoutingStrategies.Tunnel);

        LoadSettingsIntoControls();
        ApplyLanguage();
        _loading = false;
        UpdateStatus();

        if (initialPaths is not null)
        {
            var paths = initialPaths.ToList();
            Opened += async (_, _) => await AddPathsAsync(paths);
        }
        Closing += (_, _) => SaveSettings();
    }

    private string T(string key) =>
        Text[_languageCode].TryGetValue(key, out var value) ? value : key;

    private static string ResolveLanguage(string language) => language switch
    {
        "zh-TW" or "en-US" or "ja-JP" => language,
        _ => CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            ? "zh-TW"
            : CultureInfo.CurrentUICulture.Name.StartsWith("ja", StringComparison.OrdinalIgnoreCase)
                ? "ja-JP" : "en-US",
    };

    private void Localized(Control control, string key) => _localized[key] = control;
    private Button LocalizedButton(string key) { var b = new Button(); Localized(b, key); return b; }
    private TextBlock LocalizedLabel(string key)
    {
        var label = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        Localized(label, key);
        return label;
    }
    private CheckBox LocalizedCheckBox(CheckBox checkBox, string key)
    { Localized(checkBox, key); return checkBox; }

    private static void ApplyThemePreference(ThemePreference preference)
    {
        if (Application.Current is not { } app) return;
        // --theme screenshot override wins over the saved preference and
        // is never written back to settings.
        app.RequestedThemeVariant = Program.ForcedTheme ?? preference switch
        {
            ThemePreference.Dark => ThemeVariant.Dark,
            ThemePreference.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default,
        };
    }

    private void ApplyLanguage()
    {
        Title = T("Title");
        foreach (var (key, control) in _localized)
        {
            switch (control)
            {
                case CheckBox c: c.Content = T(key); break;
                case Button b: b.Content = T(key); break;
                case TextBlock t: t.Text = T(key); break;
            }
        }
        _outputFormat.ItemsSource = new[] { T("KeepOriginal"), "JPG", "PNG" };
        _outputFormat.SelectedIndex = (int)_settings.OutputFormat;
        _outputLocation.ItemsSource = new[]
            { T("OriginalFolder"), T("Timestamped"), T("CustomFolder") };
        _outputLocation.SelectedIndex = (int)_settings.OutputLocationMode;
        var filterIndex = Math.Max(0, _filter.SelectedIndex);
        _filter.ItemsSource = new[] { T("All"), T("Processable"), T("Completed"), T("Skipped"), T("Failed") };
        _filter.SelectedIndex = filterIndex;
        var sortIndex = _sort.SelectedIndex;
        _sort.ItemsSource = new[] { T("SortName"), T("SortFormat"), T("SortSize"), T("SortTime"), T("SortSource"), T("SortStatus") };
        _sort.SelectedIndex = sortIndex;
        var themeIndex = _theme.SelectedIndex >= 0
            ? _theme.SelectedIndex : (int)_settings.ThemePreference;
        _updatingThemeItems = true;
        _theme.ItemsSource = new[] { T("ThemeSystem"), T("ThemeDark"), T("ThemeLight") };
        _theme.SelectedIndex = themeIndex;
        _updatingThemeItems = false;
        _photoList.ContextMenu = BuildContextMenu();
        var fileNameFormatHelp = T("FileNameFormatHelp");
        ToolTip.SetTip(_fileNameFormat, fileNameFormatHelp);
        ToolTip.SetTip(_fileNameFormatInfo, fileNameFormatHelp);
        ToolTip.SetShowDelay(_fileNameFormat, 300);
        ToolTip.SetShowDelay(_fileNameFormatInfo, 300);
        // Avalonia tooltips stay open while hovered (no auto-pop duration API).
        UpdateFileNamePreview();
        UpdateStatus();
    }

    private void LoadSettingsIntoControls()
    {
        _preset.SelectedIndex = Math.Clamp(_settings.ColorPresetIndex, 0, 5);
        _textColorBox.Text = _settings.TextColor;
        _shadowColorBox.Text = _settings.ShadowColor;
        _outlineColorBox.Text = _settings.OutlineColor ?? _settings.ShadowColor;
        SyncColorPickers();
        _shadow.IsChecked = _settings.IncludeShadow;
        _outline.Value = (decimal)_settings.OutlineWidthPercent;
        _quality.Value = _settings.Quality;
        _preserveExif.IsChecked = _settings.PreserveExif;
        _removeGps.IsChecked = _settings.RemoveGps;
        _removeGps.IsEnabled = _settings.PreserveExif;
        _setFileTime.IsChecked = _settings.SetOutputFileTimeToExifTime;
        _includeSubfolders.IsChecked = _settings.IncludeSubfolders;
        _fileNameFormat.Text = _settings.OutputFileNameFormat;
    }

    private void UpdateFileNamePreview()
    {
        var item = _photoList.SelectedItem as PhotoItem;
        var sourcePath = item?.Scan.Path ?? @"C:\IMG_1606.jpg";
        var exifTime = item?.Scan.ExifTime ?? new DateTime(2026, 12, 20, 9, 35, 38);
        var formatted = OutputFileNameFormatter.Format(
            _fileNameFormat.Text, sourcePath, exifTime, sequenceNumber: 1);
        var extension = OutputPathPlanner.GetExtension(OutputPathPlanner.ResolveOutputFormat(
            item?.Scan.Format ?? PhotoFormat.Jpeg,
            (OutputFormat)Math.Max(0, _outputFormat.SelectedIndex)));
        var text = $"{T("FileNameExample")}: {formatted.Name}{extension}";
        if (formatted.UsedFallback)
        {
            text += $" ({T("FileNameFormatEmptyFallback")})";
        }

        if (formatted.UnknownTokens.Count > 0)
        {
            text += $" ({T("FileNameFormatUnknownTokens")}: {string.Join(", ", formatted.UnknownTokens)})";
        }

        _fileNamePreview.Text = text;
    }

    private WatermarkColors CurrentColors()
    {
        try
        {
            return new WatermarkColors(
                RgbColor.FromHex(_textColorBox.Text ?? "#FFFFFF"),
                RgbColor.FromHex(_shadowColorBox.Text ?? "#000000"),
                RgbColor.FromHex(_outlineColorBox.Text ?? _shadowColorBox.Text ?? "#000000"));
        }
        catch { return _settings.Colors; }
    }

    private async Task OnCustomColorAsync()
    {
        if (_loading) return;
        _preset.SelectedIndex = WatermarkColors.Presets.Count;
        SyncColorPickers();
        SaveSettings();
        await RefreshPreviewAsync();
    }

    private void SaveSettings()
    {
        if (_loading) return;
        var colors = CurrentColors();
        _settings = _settings with
        {
            TextColor = colors.Text.ToHex(),
            ShadowColor = colors.Shadow.ToHex(),
            OutlineColor = colors.OutlineColor.ToHex(),
            ColorPresetIndex = Math.Max(0, _preset.SelectedIndex),
            OutputFormat = (OutputFormat)Math.Max(0, _outputFormat.SelectedIndex),
            OutputLocationMode = (OutputLocationMode)Math.Max(0, _outputLocation.SelectedIndex),
            Quality = (int)(_quality.Value ?? 95),
            PreserveExif = _preserveExif.IsChecked == true,
            RemoveGps = _removeGps.IsChecked == true,
            IncludeSubfolders = _includeSubfolders.IsChecked == true,
            IncludeShadow = _shadow.IsChecked == true,
            OutlineWidthPercent = (double)(_outline.Value ?? 4.5m),
            SetOutputFileTimeToExifTime = _setFileTime.IsChecked == true,
            OutputFileNameFormat = _fileNameFormat.Text ?? OutputFileNameFormatter.DefaultFormat,
            Language = _language.SelectedIndex switch
            { 1 => "zh-TW", 2 => "en-US", 3 => "ja-JP", _ => "FollowWindows" },
            ThemePreference = _theme.SelectedIndex >= 0
                ? (ThemePreference)_theme.SelectedIndex : _settings.ThemePreference,
            WindowWidth = WindowState == WindowState.Maximized
                ? _settings.WindowWidth : (int)Width,
            WindowHeight = WindowState == WindowState.Maximized
                ? _settings.WindowHeight : (int)Height,
            WindowLeft = WindowState == WindowState.Maximized
                ? _settings.WindowLeft : Position.X,
            WindowTop = WindowState == WindowState.Maximized
                ? _settings.WindowTop : Position.Y,
            WindowMaximized = WindowState == WindowState.Maximized,
            SplitterRatio = CurrentSplitterRatio(),
        };
        try { _settingsStore.Save(_settings); } catch { /* settings must not crash UI */ }
    }

    private double CurrentSplitterRatio()
    {
        if (_splitGrid is null || _splitGrid.ColumnDefinitions.Count < 3)
            return _settings.SplitterRatio;
        var leftWidth = _splitGrid.ColumnDefinitions[0].ActualWidth;
        var rightWidth = _splitGrid.ColumnDefinitions[2].ActualWidth;
        var total = leftWidth + rightWidth;
        return total > 0
            ? Math.Clamp(leftWidth / total, 0.3, 0.75)
            : _settings.SplitterRatio;
    }

    private ProcessingOptions CurrentOptions() => new(
        CurrentColors(),
        (OutputFormat)Math.Max(0, _outputFormat.SelectedIndex),
        (OutputLocationMode)Math.Max(0, _outputLocation.SelectedIndex),
        _settings.CustomOutputFolder,
        (int)(_quality.Value ?? 95),
        _preserveExif.IsChecked == true,
        _removeGps.IsChecked == true,
        _setFileTime.IsChecked == true,
        _shadow.IsChecked == true,
        (double)(_outline.Value ?? 4.5m),
        _fileNameFormat.Text ?? OutputFileNameFormatter.DefaultFormat);

    private void SyncColorPickers()
    {
        var colors = CurrentColors();
        _textColorPicker.Color = Color.FromRgb(colors.Text.Red, colors.Text.Green, colors.Text.Blue);
        _shadowColorPicker.Color = Color.FromRgb(colors.Shadow.Red, colors.Shadow.Green, colors.Shadow.Blue);
        _outlineColorPicker.Color = Color.FromRgb(colors.OutlineColor.Red, colors.OutlineColor.Green, colors.OutlineColor.Blue);
    }

    private void UpdateStatus()
    {
        _status.Text = $"{T("Photos")}: {_allItems.Count}  ✓ {_allItems.Count(i => i.IsChecked)}";
        _counts.Text = string.Format(CultureInfo.InvariantCulture, T("Counts"),
            _allItems.Count, _allItems.Count(i => i.IsChecked),
            _allItems.Count(i => i.Scan.CanProcess),
            _allItems.Count(i => !i.Scan.CanProcess));
    }

    private bool MatchesFilter(PhotoItem item) => _filter.SelectedIndex switch
    {
        1 => item.Scan.CanProcess,
        2 => item.Scan.Status == PhotoStatus.Completed,
        3 => item.Scan.Status is PhotoStatus.NoExifTime or PhotoStatus.Unsupported or PhotoStatus.Missing,
        4 => item.Scan.Status == PhotoStatus.Failed,
        _ => true,
    };

    private void RefreshList()
    {
        // Incremental diff instead of Clear()+re-add: clearing makes the
        // virtualizing panel recycle containers and rebuild templates with
        // null data (NullReferenceException), and loses scroll/selection.
        var selected = _photoList.SelectedItem as PhotoItem;
        var desired = _allItems.Where(MatchesFilter).ToList();
        for (var i = _items.Count - 1; i >= 0; i--)
            if (!desired.Contains(_items[i])) _items.RemoveAt(i);
        for (var i = 0; i < desired.Count; i++)
        {
            var current = _items.IndexOf(desired[i]);
            if (current < 0) _items.Insert(i, desired[i]);
            else if (current != i) _items.Move(current, i);
        }
        if (selected is not null && _items.Contains(selected) &&
            !ReferenceEquals(_photoList.SelectedItem, selected))
            _photoList.SelectedItem = selected;
        UpdateStatus();
    }

    private void SetChecked(Func<PhotoItem, bool> predicate)
    {
        foreach (var item in _allItems) item.IsChecked = predicate(item) && item.Scan.CanProcess;
        RefreshList();
    }

    private void SortByColumn(int column)
    {
        if (_sortColumn == column) _sortAscending = !_sortAscending;
        else { _sortColumn = column; _sortAscending = true; }
        _allItems.Sort((x, y) =>
        {
            var a = x.Scan; var b = y.Scan;
            var result = column switch
            {
                0 => NaturalStringComparer.Instance.Compare(a.Path, b.Path),
                1 => string.Compare(a.Format.ToString(), b.Format.ToString(), StringComparison.OrdinalIgnoreCase),
                2 => ((long)a.Width * a.Height).CompareTo((long)b.Width * b.Height),
                3 => Nullable.Compare(a.ExifTime, b.ExifTime),
                4 => string.Compare(a.TimeSource.ToString(), b.TimeSource.ToString(), StringComparison.OrdinalIgnoreCase),
                _ => string.Compare(a.Status.ToString(), b.Status.ToString(), StringComparison.OrdinalIgnoreCase),
            };
            return _sortAscending ? result : -result;
        });
        RefreshList();
    }

    private ContextMenu BuildContextMenu()
    {
        var menu = new ContextMenu();
        MenuItem Item(string key, Action action)
        {
            var item = new MenuItem { Header = T(key) };
            item.Click += (_, _) => action();
            return item;
        }
        menu.Items.Add(Item("OpenOriginalFolder", () =>
        {
            if (_photoList.SelectedItem is PhotoItem i)
                OpenFolder(Path.GetDirectoryName(i.Scan.Path) ?? i.Scan.Path);
        }));
        menu.Items.Add(Item("CopyPath", async () =>
        {
            if (_photoList.SelectedItem is PhotoItem i && Clipboard is not null)
                await Clipboard.SetTextAsync(i.Scan.Path);
        }));
        menu.Items.Add(Item("Rescan", async () => await RescanSelectedAsync()));
        menu.Items.Add(Item("OpenOutputLocation", () =>
        {
            if (_photoList.SelectedItem is PhotoItem i && i.OutputPath is not null)
                OpenFolder(Path.GetDirectoryName(i.OutputPath) ?? i.OutputPath);
        }));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("RemoveFromList", RemoveSelected));
        return menu;
    }

    private static void OpenFolder(string folder)
    {
        try { Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true }); }
        catch { /* opening Explorer must not crash UI */ }
    }

    private async Task RescanSelectedAsync()
    {
        if (_photoList.SelectedItem is not PhotoItem item || _busy) return;
        var scan = await Task.Run(() => _scanner.Scan(item.Scan.Path));
        item.Update(scan);
        item.IsChecked = scan.CanProcess;
        RefreshList();
        await RefreshPreviewAsync();
    }

    private async Task ExportReportAsync()
    {
        if (_lastReport.Count == 0) return;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = $"ExifDateMark-report-{DateTime.Now:yyyyMMdd-HHmmss}.csv",
            FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }],
        });
        if (file?.TryGetLocalPath() is not { } path) return;
        await File.WriteAllTextAsync(path,
            ProcessingReport.ToCsv(_lastReport, _languageCode),
            new System.Text.UTF8Encoding(true));
        _status.Text = string.Format(CultureInfo.InvariantCulture, T("ReportExported"), path);
    }

    private string? Preflight(IReadOnlyList<PhotoItem> targets, ProcessingOptions options)
    {
        var missing = targets.Count(t => !File.Exists(t.Scan.Path));
        if (missing > 0)
            return string.Format(CultureInfo.InvariantCulture, T("MissingCount"), missing);
        var folders = targets.Select(t => options.OutputLocationMode switch
            {
                OutputLocationMode.CustomFolder => options.CustomOutputFolder,
                OutputLocationMode.TimestampedSubfolder =>
                    Path.Combine(Path.GetDirectoryName(t.Scan.Path)!, "timestamped"),
                _ => Path.GetDirectoryName(t.Scan.Path),
            })
            .Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f!)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (folders.Count == 0) return T("NoOutputFolder");
        foreach (var folder in folders)
        {
            try
            {
                Directory.CreateDirectory(folder);
                var probe = Path.Combine(folder, $".photodatemark-write-test-{Guid.NewGuid():N}.tmp");
                File.WriteAllText(probe, string.Empty);
                File.Delete(probe);
            }
            catch (Exception ex)
            {
                return string.Format(CultureInfo.InvariantCulture,
                    T("OutputNotWritable"), folder, ex.Message);
            }
        }
        var estimated = targets.Sum(t => new FileInfo(t.Scan.Path).Length);
        foreach (var group in targets.GroupBy(
                     t => Path.GetPathRoot(t.Scan.Path), StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var drive = new DriveInfo(group.Key!);
                if (drive.IsReady && drive.AvailableFreeSpace < estimated)
                    return string.Format(CultureInfo.InvariantCulture, T("DiskSpace"),
                        estimated / 1024 / 1024, group.Key,
                        drive.AvailableFreeSpace / 1024 / 1024);
            }
            catch { /* write probe already passed */ }
        }
        return null;
    }

    private static void WriteProcessingLog(IReadOnlyList<ProcessingReportEntry> report)
    {
        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ExifDateMark", "logs");
            Directory.CreateDirectory(folder);
            File.AppendAllLines(
                Path.Combine(folder, $"{DateTime.Now:yyyy-MM-dd}.log"),
                report.Select(e =>
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{e.Result}\t{e.OriginalPath}\t{e.OutputPath ?? string.Empty}\t{e.Error ?? string.Empty}"));
            foreach (var old in Directory.EnumerateFiles(folder, "*.log")
                         .Where(f => File.GetLastWriteTime(f) < DateTime.Now.AddDays(-30)))
                File.Delete(old);
        }
        catch { /* logging must never block processing */ }
    }

    private void RemoveSelected()
    {
        if (_photoList.SelectedItem is PhotoItem item) { _allItems.Remove(item); RefreshList(); }
    }

    private async Task AddPhotosAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = true,
            FileTypeFilter = [FilePickerFileTypes.ImageAll],
        });
        var paths = files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
        if (paths.Count > 0)
        {
            _settings = _settings with
                { LastImportFolder = Path.GetDirectoryName(paths[0]) };
            await AddPathsAsync(paths);
        }
    }

    private async Task AddFolderAsync()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions { AllowMultiple = false });
        if (folders.Count > 0 && folders[0].TryGetLocalPath() is { } path)
        {
            _settings = _settings with { LastImportFolder = path };
            await AddPathsAsync([path]);
        }
    }

    public async Task AddPathsAsync(IReadOnlyList<string> paths)
    {
        var files = new List<string>();
        foreach (var path in paths)
        {
            if (Directory.Exists(path))
            {
                var option = _includeSubfolders.IsChecked == true
                    ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                files.AddRange(Directory.EnumerateFiles(path, "*", option)
                    .Where(f => PhotoExtensions.Contains(
                        Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)));
            }
            else if (File.Exists(path))
            {
                files.Add(path);
            }
        }
        files.Sort(NaturalStringComparer.Instance);
        var existing = _allItems.Select(i => i.Scan.Path)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        files = files.Where(f => existing.Add(Path.GetFullPath(f))).ToList();
        if (files.Count == 0) return;

        SetBusy(true);
        try
        {
            var scans = await Task.Run(() => files.Select(f =>
            {
                try { return _scanner.Scan(f); }
                catch (Exception ex)
                {
                    return new PhotoScanResult(f, PhotoFormat.Unknown, 0, 0, null,
                        ExifTimeSource.None, PhotoStatus.Failed, ex.Message);
                }
            }).ToList());
            foreach (var scan in scans) _allItems.Add(new PhotoItem(scan));
            RefreshList();
            if (_items.Count > 0) _photoList.SelectedIndex = Math.Max(0, _items.Count - scans.Count);
        }
        finally { SetBusy(false); UpdateStatus(); }
        await RefreshPreviewAsync();
    }

    /// <summary>Paths forwarded from a second launch / drag onto the exe.</summary>
    public void ReceiveExternalPaths(IReadOnlyList<string> paths)
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Show();
        Activate();
        if (paths.Count > 0) _ = AddPathsAsync(paths);
    }

    /// <summary>Synchronous load for headless screenshot/smoke verification.</summary>
    public void LoadPathsSync(IReadOnlyList<string> paths)
    {
        foreach (var path in paths.Where(File.Exists))
        {
            _allItems.Add(new PhotoItem(_scanner.Scan(path)));
        }
        RefreshList();
        if (_items.Count > 0)
        {
            _photoList.SelectedIndex = 0;
            RefreshPreviewSync();
        }
        UpdateStatus();
    }

    private void RefreshPreviewSync()
    {
        if (_photoList.SelectedItem is not PhotoItem item) return;
        var bytes = _processor.CreatePreview(item.Scan, CurrentColors(),
            includeShadow: _shadow.IsChecked == true,
            outlineWidthPercent: (double)(_outline.Value ?? 4.5m));
        var originalBytes = _processor.CreatePreview(item.Scan, CurrentColors(),
            showWatermark: false);
        using var stream = new MemoryStream(bytes);
        _watermarkBitmap = new Bitmap(stream);
        using var originalStream = new MemoryStream(originalBytes);
        _originalBitmap = new Bitmap(originalStream);
        _originalCachePath = item.Scan.Path;
        _previewImage.Source = _watermarkBitmap;
    }

    private async Task RefreshPreviewAsync()
    {
        if (_photoList.SelectedItem is not PhotoItem item)
        {
            _previewCts?.Cancel();
            _previewImage.Source = null;
            _previewBusy.IsVisible = false;
            return;
        }
        // Debounce + cancel stale work: continuous color changes must not
        // queue a full render per tick or freeze on the original photo.
        // The last preview stays visible until the new one is ready.
        _previewCts?.Cancel();
        _previewCts = new CancellationTokenSource();
        var token = _previewCts.Token;
        var version = ++_previewVersion;
        var colors = CurrentColors();
        var shadow = _shadow.IsChecked == true;
        var outline = (double)(_outline.Value ?? 4.5m);
        var needOriginal = !string.Equals(_originalCachePath, item.Scan.Path,
            StringComparison.OrdinalIgnoreCase) || _originalBitmap is null;
        _previewBusy.IsVisible = true;
        try
        {
            await Task.Delay(150, token);
            var bytes = await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                return _processor.CreatePreview(
                    item.Scan, colors, includeShadow: shadow, outlineWidthPercent: outline);
            }, token);
            byte[]? originalBytes = null;
            if (needOriginal)
            {
                originalBytes = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    return _processor.CreatePreview(item.Scan, colors, showWatermark: false);
                }, token);
            }
            if (version != _previewVersion || token.IsCancellationRequested) return;
            using var stream = new MemoryStream(bytes);
            _watermarkBitmap = new Bitmap(stream);
            if (originalBytes is not null)
            {
                using var originalStream = new MemoryStream(originalBytes);
                _originalBitmap = new Bitmap(originalStream);
                _originalCachePath = item.Scan.Path;
            }
            _previewImage.Source = _watermarkBitmap;
        }
        catch (OperationCanceledException) { /* superseded by a newer request */ }
        catch (Exception ex)
        {
            if (version == _previewVersion) _status.Text = ex.Message;
        }
        finally
        {
            if (version == _previewVersion) _previewBusy.IsVisible = false;
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _cancelButton.IsEnabled = busy;
        if (_processCurrentButton is not null) _processCurrentButton.IsEnabled = !busy;
        if (_processCheckedButton is not null) _processCheckedButton.IsEnabled = !busy;
        _photoList.IsEnabled = !busy;
        if (!busy) { _progress.Value = 0; _eta.Text = ""; }
    }

    private async Task ProcessAsync(List<PhotoItem> targets)
    {
        targets = targets.Where(t => t.Scan.CanProcess).ToList();
        if (_busy) return;
        if (targets.Count == 0) { _status.Text = T("NoProcessable"); return; }
        var options = CurrentOptions();
        if (Preflight(targets, options) is { } preflightError)
        {
            _status.Text = preflightError;
            return;
        }
        _lastReport.Clear();
        _cancellation = new CancellationTokenSource();
        var token = _cancellation.Token;
        SetBusy(true);
        _progress.Maximum = targets.Count;
        _progress.Value = 0;
        var stopwatch = Stopwatch.StartNew();
        var completed = 0; var succeeded = 0; var failed = 0; var cancelled = 0;
        var gate = new WeightedSemaphore(
            BatchPlanner.MemoryBudgetBytes, BatchPlanner.MaxConcurrentPhotos);
        try
        {
            var tasks = targets.Select(async (item, index) =>
            {
                // Sequence numbers follow batch/list order, assigned before
                // parallel processing starts (not completion order).
                var itemOptions = options with { SequenceNumber = index + 1 };
                ProcessingResult result;
                try
                {
                    using var lease = await gate.AcquireAsync(
                        BatchPlanner.EstimateMemoryBytes(item.Scan.Width, item.Scan.Height),
                        token);
                    result = await Task.Run(
                        () => _processor.Process(item.Scan, itemOptions, token), token);
                }
                catch (OperationCanceledException)
                {
                    result = new ProcessingResult(item.Scan.Path, null, false, "Cancelled");
                }
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    completed++;
                    if (result.Success)
                    {
                        succeeded++;
                        item.IsChecked = false;
                        item.OutputPath = result.OutputPath;
                        item.Update(item.Scan with { Status = PhotoStatus.Completed });
                        _lastReport.Add(new ProcessingReportEntry(
                            item.Scan.Path, item.Scan.ExifTime, result.OutputPath,
                            "Success", null));
                    }
                    else if (token.IsCancellationRequested)
                    {
                        cancelled++;
                        _lastReport.Add(new ProcessingReportEntry(
                            item.Scan.Path, item.Scan.ExifTime, null,
                            "Cancelled", result.Message));
                    }
                    else
                    {
                        failed++;
                        item.Update(item.Scan with
                            { Status = PhotoStatus.Failed, Message = result.Message });
                        _lastReport.Add(new ProcessingReportEntry(
                            item.Scan.Path, item.Scan.ExifTime, null,
                            "Failed", result.Message));
                    }
                    _progress.Value = completed;
                    var eta = ProgressEstimator.EstimateRemaining(
                        stopwatch.Elapsed, completed, targets.Count);
                    _eta.Text = eta is null
                        ? T("Calculating")
                        : string.Format(CultureInfo.InvariantCulture, T("Eta"),
                            eta.Value.ToString(@"mm\:ss", CultureInfo.InvariantCulture));
                    _status.Text = $"{T("Processing")} {completed}/{targets.Count}";
                });
            });
            await Task.WhenAll(tasks);
            _lastOutputFolder = _lastReport
                .Select(e => e.OutputPath)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => Path.GetDirectoryName(path!))
                .FirstOrDefault();
            _openOutputButton.IsEnabled = _lastOutputFolder is not null;
            _exportButton.IsEnabled = _lastReport.Count > 0;
            _retryButton.IsEnabled =
                _allItems.Any(i => i.Scan.Status == PhotoStatus.Failed);
            WriteProcessingLog(_lastReport);
            RefreshList();
            _status.Text = string.Format(CultureInfo.InvariantCulture,
                T("Done"), succeeded, failed, cancelled);
        }
        finally
        {
            _cancellation.Dispose();
            _cancellation = null;
            SetBusy(false);
            UpdateStatus();
        }
    }
}
