using System.Diagnostics;
using System.Globalization;
using Microsoft.Win32;
using ExifDateMark.Core;
using ExifDateMark.Imaging.Magick;

namespace ExifDateMark.App.WinForms;

public sealed class MainForm : Form
{
    private readonly PhotoScanner _scanner = new();
    private readonly MagickImageProcessor _processor = new();
    private readonly ListView _list = new();
    private readonly List<ListViewItem> _items = [];
    private readonly ComboBox _filter = new();
    private readonly ComboBox _language = new();
    private readonly ComboBox _theme = new();
    private readonly Label _counts = new();
    private int _sortColumn = -1;
    private bool _sortAscending = true;
    private readonly PreviewControl _preview = new();
    private readonly Label _zoomLabel = new();
    private readonly SplitContainer _mainSplit = new();
    private TableLayoutPanel? _settingsPanel;
    private TableLayoutPanel? _actionsPanel;
    private Image? _previewWatermarkImage;
    private Image? _previewOriginalImage;
    private string? _previewPath;
    private CancellationTokenSource? _previewCts;
    private int _previewVersion;
    private readonly Label _status = new();
    private readonly ProgressBar _progressBar = new();
    private readonly Label _etaLabel = new();
    private bool _isBusy;
    private readonly ComboBox _colorPreset = new();
    private readonly ComboBox _outputFormat = new();
    private readonly ComboBox _outputLocation = new();
    private readonly NumericUpDown _quality = new();
    private readonly CheckBox _preserveExif = new();
    private readonly CheckBox _removeGps = new();
    private readonly CheckBox _includeSubfolders = new();
    private readonly CheckBox _includeShadow = new();
    private readonly NumericUpDown _outlineWidth = new();
    private readonly Button _processCurrent = new();
    private readonly Button _processChecked = new();
    private readonly Button _cancel = new();
    private readonly Button _exportReport = new();
    private readonly Button _retryFailed = new();
    private readonly Button _openOutputFolder = new();
    private readonly CheckBox _setOutputFileTime = new();
    private readonly TextBox _fileNameFormat = new();
    private readonly Label _fileNamePreview = new();
    private readonly Label _fileNameFormatInfo = new();
    private readonly ToolTip _toolTip = new()
    {
        InitialDelay = 300,
        ReshowDelay = 100,
        AutoPopDelay = 32767,
        ShowAlways = true,
    };
    private string? _lastOutputFolder;
    private List<ProcessingReportEntry> _lastReport = [];
    private readonly Button _textColorButton = new();
    private readonly Button _shadowColorButton = new();
    private readonly Button _outlineColorButton = new();
    private readonly SettingsStore _settingsStore = new(
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ExifDateMark",
            "settings.json"),
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "PhotoDateMark",
            "settings.json"));
    private AppSettings _settings = AppSettings.Default;
    private WatermarkColors _colors = WatermarkColors.WhiteOnBlack;
    private bool _loadingSettings;
    private CancellationTokenSource? _processingCancellation;
    private string? _customOutputFolder;
    private ThemePalette _palette;

    // Explicit surface layers so the app never renders half-dark:
    // elevated = lighter in dark mode (Apple HIG), tonal containers
    // (Material 3), semantic colors (Fluent). Text >= 4.5:1,
    // boundaries >= 3:1 in both themes.
    private sealed record ThemePalette(
        bool IsDark, Color Window, Color Card, Color Input, Color Button,
        Color Border, Color Text, Color SecondaryText, Color Accent,
        Color OnAccent, Color DisabledBackground, Color DisabledText)
    {
        public static ThemePalette For(ThemePreference preference)
        {
            // --theme screenshot override wins over the saved preference
            // and is never written back to settings.
            var forced = Environment.GetEnvironmentVariable("PHOTODATEMARK_THEME");
            var dark = forced?.ToLowerInvariant() switch
            {
                "dark" => true,
                "light" => false,
                _ => preference switch
                {
                    ThemePreference.Dark => true,
                    ThemePreference.Light => false,
                    _ => IsSystemDark(),
                },
            };
            return dark
                ? new(true,
                    Color.FromArgb(0x1E, 0x1E, 0x1E), Color.FromArgb(0x2B, 0x2B, 0x2B),
                    Color.FromArgb(0x33, 0x33, 0x33), Color.FromArgb(0x33, 0x33, 0x33),
                    Color.FromArgb(0x80, 0x80, 0x80), Color.White,
                    Color.FromArgb(0xC8, 0xC8, 0xC8), Color.FromArgb(0x4C, 0xC2, 0xFF),
                    Color.Black, Color.FromArgb(0x3A, 0x3A, 0x3A),
                    Color.FromArgb(0xC8, 0xC8, 0xC8))
                : new(false,
                    Color.FromArgb(0xF3, 0xF3, 0xF3), Color.White, Color.White,
                    Color.White, Color.FromArgb(0x87, 0x87, 0x87),
                    Color.FromArgb(0x1B, 0x1B, 0x1B), Color.FromArgb(0x59, 0x59, 0x59),
                    Color.FromArgb(0x0F, 0x6C, 0xBD), Color.White,
                    Color.FromArgb(0xE0, 0xE0, 0xE0), Color.FromArgb(0x59, 0x59, 0x59));
        }

        private static bool IsSystemDark()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
            }
            catch
            {
                return false;
            }
        }
    }

    public MainForm(IEnumerable<string>? initialPaths = null)
    {
        var loadResult = _settingsStore.Load();
        _settings = loadResult.Settings;
        _palette = ThemePalette.For(_settings.ThemePreference);
        _colors = _settings.Colors;
        _customOutputFolder = _settings.CustomOutputFolder;

        Text = "ExifDateMark－照片日期時間浮水印（Prototype）";
        Width = _settings.WindowWidth;
        Height = _settings.WindowHeight;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        MinimumSize = new Size(1100, 700);
        StartPosition = FormStartPosition.CenterScreen;
        if (_settings.WindowLeft is not null && _settings.WindowTop is not null)
        {
            var bounds = new Rectangle(
                _settings.WindowLeft.Value,
                _settings.WindowTop.Value,
                _settings.WindowWidth,
                _settings.WindowHeight);
            if (Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(bounds)))
            {
                StartPosition = FormStartPosition.Manual;
                Location = bounds.Location;
            }
        }

        if (_settings.WindowMaximized)
        {
            WindowState = FormWindowState.Maximized;
        }

        AllowDrop = true;
        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;
        FormClosing += (_, e) =>
        {
            if (_isBusy)
            {
                e.Cancel = true;
                _status.Text = "處理中，請先按取消並等待目前項目完成。";
                return;
            }

            SaveCurrentSettings();
        };

        BuildLayout();
        if (loadResult.RecoveredFromCorruption)
        {
            _status.Text = $"設定檔損壞，已備份並回復預設值：{loadResult.BackupPath}";
        }

        if (initialPaths is not null)
        {
            _ = AddPathsAsync(initialPaths);
        }
    }

    private void BuildLayout()
    {
        _loadingSettings = true;
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(16, 12, 16, 12),
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 216));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        Controls.Add(root);

        _mainSplit.Dock = DockStyle.Fill;
        _mainSplit.Orientation = Orientation.Vertical;
        _mainSplit.SplitterWidth = 8;
        _mainSplit.SplitterMoved += (_, _) => SaveCurrentSettings();
        root.Controls.Add(_mainSplit, 0, 0);
        Shown += (_, _) => ApplySplitterRatio();

        var left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 4,
            ColumnCount = 1,
            Margin = new Padding(0, 0, 8, 0),
        };
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        _mainSplit.Panel1.Controls.Add(left);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = true,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8),
        };
        toolbar.Controls.Add(CreateButton("加入照片", async (_, _) => await AddFilesAsync()));
        toolbar.Controls.Add(CreateButton("加入資料夾", async (_, _) => await AddFolderAsync()));
        _includeSubfolders.Text = "包含子資料夾";
        _includeSubfolders.Checked = _settings.IncludeSubfolders;
        _includeSubfolders.CheckedChanged += (_, _) => SaveCurrentSettings();
        _includeSubfolders.AutoSize = true;
        _includeSubfolders.Margin = new Padding(0, 8, 8, 0);
        toolbar.Controls.Add(_includeSubfolders);
        toolbar.Controls.Add(CreateButton("移除選取", (_, _) => RemoveSelected()));
        toolbar.Controls.Add(CreateButton("清除清單", (_, _) => ClearList()));
        left.Controls.Add(toolbar, 0, 0);

        var listTools = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, WrapContents = true, AutoSize = true,
            Margin = new Padding(0, 0, 0, 8),
        };
        listTools.Controls.Add(new Label
        {
            Text = "篩選", AutoSize = true, Margin = new Padding(0, 8, 8, 0),
        });
        _filter.DropDownStyle = ComboBoxStyle.DropDownList;
        _filter.Items.AddRange(["全部", "可處理", "已完成", "已跳過", "失敗"]);
        _filter.SelectedIndex = 0;
        _filter.Width = 120;
        _filter.Margin = new Padding(0, 4, 16, 0);
        _filter.SelectedIndexChanged += (_, _) => RefreshList();
        listTools.Controls.Add(_filter);
        listTools.Controls.Add(CreateButton("全選可處理", (_, _) => SetChecked(item => ((PhotoScanResult)item.Tag!).CanProcess)));
        listTools.Controls.Add(CreateButton("全部取消", (_, _) => SetChecked(_ => false)));
        listTools.Controls.Add(CreateButton("反選", (_, _) => SetChecked(item => !item.Checked && ((PhotoScanResult)item.Tag!).CanProcess)));
        left.Controls.Add(listTools, 0, 1);
        _counts.AutoSize = true;
        _counts.ForeColor = SystemColors.GrayText;
        _counts.Margin = new Padding(0, 6, 0, 0);

        _list.Dock = DockStyle.Fill;
        _list.View = View.Details;
        _list.CheckBoxes = true;
        _list.FullRowSelect = true;
        _list.MultiSelect = true;
        _list.Columns.Add("檔案", 190);
        _list.Columns.Add("格式", 70);
        _list.Columns.Add("尺寸", 100);
        _list.Columns.Add("EXIF 時間", 145);
        _list.Columns.Add("來源", 120);
        _list.Columns.Add("狀態", 150);
        for (var i = 0; i < Math.Min(_list.Columns.Count, _settings.ListColumnWidths.Length); i++)
        {
            _list.Columns[i].Width = _settings.ListColumnWidths[i];
        }
        _list.ColumnWidthChanged += (_, _) => SaveCurrentSettings();
        _list.SelectedIndexChanged += async (_, _) =>
        {
            UpdateFileNamePreview();
            await UpdatePreviewAsync();
        };
        _list.ItemChecked += (_, _) => UpdateCounts();
        _list.ColumnClick += (_, e) => SortByColumn(e.Column);
        _list.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete)
            {
                RemoveSelected();
                e.Handled = true;
            }
        };
        _list.ContextMenuStrip = CreateListContextMenu();
        _list.DrawColumnHeader += (_, e) =>
        {
            using var background = new SolidBrush(_palette.Card);
            e.Graphics.FillRectangle(background, e.Bounds);
            using var border = new Pen(_palette.Border);
            e.Graphics.DrawRectangle(
                border, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
            TextRenderer.DrawText(
                e.Graphics, e.Header?.Text ?? string.Empty, _list.Font,
                Rectangle.Inflate(e.Bounds, -6, 0), _palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis);
        };
        _list.DrawItem += (_, _) => { };
        _list.DrawSubItem += (_, e) =>
        {
            var selected = e.Item?.Selected == true;
            using var background = new SolidBrush(
                selected ? _palette.Accent : _palette.Input);
            e.Graphics.FillRectangle(background, e.Bounds);
            var textBounds = e.Bounds;
            if (e.ColumnIndex == 0)
            {
                var checkSize = CheckBoxRenderer.GetGlyphSize(
                    e.Graphics, System.Windows.Forms.VisualStyles.CheckBoxState.CheckedNormal);
                CheckBoxRenderer.DrawCheckBox(
                    e.Graphics,
                    new Point(
                        e.Bounds.X + 4,
                        e.Bounds.Y + Math.Max(0, (e.Bounds.Height - checkSize.Height) / 2)),
                    e.Item?.Checked == true
                        ? System.Windows.Forms.VisualStyles.CheckBoxState.CheckedNormal
                        : System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedNormal);
                textBounds = new Rectangle(
                    e.Bounds.X + checkSize.Width + 8, e.Bounds.Y,
                    Math.Max(0, e.Bounds.Width - checkSize.Width - 12), e.Bounds.Height);
            }
            TextRenderer.DrawText(
                e.Graphics, e.SubItem?.Text ?? string.Empty, _list.Font, textBounds,
                selected ? _palette.OnAccent : _palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis);
        };
        left.Controls.Add(_list, 0, 2);
        left.Controls.Add(_counts, 0, 3);

        var right = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Margin = new Padding(8, 0, 0, 0),
        };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _mainSplit.Panel2.Controls.Add(right);

        var previewToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, WrapContents = true, AutoSize = true,
            Margin = new Padding(0, 0, 0, 8),
        };
        var fitButton = CreateButton("符合視窗", (_, _) => _preview.Fit());
        var watermarkButton = CreateButton("檢視浮水印", (_, _) => _preview.ViewWatermark());
        var originalButton = new Button
        {
            Text = "按住原圖對照", AutoSize = true,
            Padding = new Padding(8, 4, 8, 4), Margin = new Padding(0, 0, 8, 0),
            MinimumSize = new Size(0, 32),
        };
        originalButton.MouseDown += (_, _) => { _preview.ShowOriginal = true; _preview.RefreshImage(); };
        originalButton.MouseUp += (_, _) => { _preview.ShowOriginal = false; _preview.RefreshImage(); };
        originalButton.MouseLeave += (_, _) => { _preview.ShowOriginal = false; _preview.RefreshImage(); };
        _zoomLabel.Text = "100%";
        _zoomLabel.AutoSize = true;
        _zoomLabel.Width = 48;
        _zoomLabel.TextAlign = ContentAlignment.MiddleCenter;
        _zoomLabel.Margin = new Padding(8, 8, 8, 0);
        _preview.ZoomChanged += (_, scale) => _zoomLabel.Text = $"{scale:P0}";
        previewToolbar.Controls.Add(fitButton);
        previewToolbar.Controls.Add(watermarkButton);
        previewToolbar.Controls.Add(originalButton);
        previewToolbar.Controls.Add(_zoomLabel);
        var languageLabel = new Label { Text = "語言", AutoSize = true, Margin = new Padding(0, 8, 8, 0) };
        _language.DropDownStyle = ComboBoxStyle.DropDownList;
        _language.Items.AddRange(["跟隨 Windows", "繁體中文（台灣） [zh-TW]", "English [en-US]", "日本語 [ja-JP]"]);
        _language.SelectedIndex = _settings.Language switch
        {
            "zh-TW" or "TraditionalChinese" => 1,
            "en-US" or "English" => 2,
            "ja-JP" => 3,
            _ => 0,
        };
        _language.Width = 170;
        _language.Margin = new Padding(0, 4, 8, 0);
        _language.SelectedIndexChanged += (_, _) =>
        {
            SaveCurrentSettings();
            ApplyLanguage();
        };
        var themeLabel = new Label { Text = "主題", AutoSize = true, Margin = new Padding(0, 8, 8, 0) };
        _theme.DropDownStyle = ComboBoxStyle.DropDownList;
        _theme.Items.AddRange(["跟隨系統", "深色", "淺色"]);
        _theme.SelectedIndex = (int)_settings.ThemePreference;
        _theme.Width = 110;
        _theme.Margin = new Padding(0, 4, 8, 0);
        _theme.SelectedIndexChanged += (_, _) =>
        {
            if (_loadingSettings || _theme.SelectedIndex < 0) return;
            _palette = ThemePalette.For((ThemePreference)_theme.SelectedIndex);
            ApplyTheme();
            _list.Invalidate();
            Invalidate(true);
            SaveCurrentSettings();
        };
        var aboutButton = CreateButton("關於", (_, _) =>
        {
            using var about = new AboutForm(CurrentLanguageCode);
            about.ShowDialog(this);
        });
        right.Controls.Add(previewToolbar, 0, 0);

        _preview.Dock = DockStyle.Fill;
        right.Controls.Add(_preview, 0, 1);

        // Three titled cards (Gestalt common region), 16px between cards,
        // shared 112px label column, 12px label-to-control, 32px rows.
        var settings = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 12, 0, 0),
        };
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        _settingsPanel = settings;
        var (watermarkCard, watermarkSettings) =
            CreateSection("浮水印樣式", [32, 20, 32, 32]);
        var (outputCard, outputSettings) =
            CreateSection("輸出", [32, 32, 32, 20, 32, 20]);
        var (advancedCard, advancedSettings) =
            CreateSection("進階與隱私", [32, 32, 32, 72]);
        advancedCard.Margin = new Padding(0);
        settings.Controls.Add(watermarkCard, 0, 0);
        settings.Controls.Add(outputCard, 1, 0);
        settings.Controls.Add(advancedCard, 2, 0);
        root.Controls.Add(settings, 0, 1);

        _loadingSettings = true;
        _colorPreset.DropDownStyle = ComboBoxStyle.DropDownList;
        _colorPreset.Items.AddRange(WatermarkColors.Presets.Select(preset => preset.Name).ToArray());
        _colorPreset.Items.Add("自訂");
        _colorPreset.SelectedIndex = _settings.ColorPresetIndex;
        _colorPreset.SelectedIndexChanged += async (_, _) =>
        {
            if (!_loadingSettings && _colorPreset.SelectedIndex < WatermarkColors.Presets.Count)
            {
                _colors = WatermarkColors.Presets[_colorPreset.SelectedIndex].Colors;
                UpdateColorButtons();
                SaveCurrentSettings();
                await UpdatePreviewAsync();
            }
        };
        AddSetting(watermarkSettings, 0, "浮水印顏色", _colorPreset);

        var customColors = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0),
        };
        customColors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
        customColors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        customColors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
        _textColorButton.AutoSize = true;
        _shadowColorButton.AutoSize = true;
        _outlineColorButton.AutoSize = true;
        _textColorButton.Click += async (_, _) => await ChooseColorAsync(0);
        _shadowColorButton.Click += async (_, _) => await ChooseColorAsync(1);
        _outlineColorButton.Click += async (_, _) => await ChooseColorAsync(2);
        foreach (var colorButton in new[] { _textColorButton, _shadowColorButton, _outlineColorButton })
        {
            colorButton.Padding = new Padding(6, 4, 6, 4);
            colorButton.Margin = new Padding(0, 0, 6, 0);
            colorButton.MinimumSize = new Size(0, 32);
        }
        _outlineColorButton.Margin = new Padding(0);
        foreach (var colorButton in new[] { _textColorButton, _shadowColorButton, _outlineColorButton })
        {
            colorButton.AutoSize = false;
            colorButton.Dock = DockStyle.Fill;
            colorButton.TextAlign = ContentAlignment.MiddleCenter;
            colorButton.Padding = Padding.Empty;
            colorButton.MinimumSize = new Size(0, 28);
            colorButton.Font = new Font(Font.FontFamily, 8.5f);
            if (colorButton != _outlineColorButton)
                colorButton.Margin = new Padding(0, 0, 4, 0);
        }
        customColors.Controls.Add(_textColorButton, 0, 0);
        customColors.Controls.Add(_shadowColorButton, 1, 0);
        customColors.Controls.Add(_outlineColorButton, 2, 0);
        _includeShadow.Text = "陰影";
        _includeShadow.Checked = _settings.IncludeShadow;
        _includeShadow.AutoSize = true;
        _includeShadow.Margin = new Padding(0, 8, 16, 0);
        _includeShadow.CheckedChanged += async (_, _) =>
        {
            SaveCurrentSettings();
            await UpdatePreviewAsync();
        };
        var shadowOutline = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        shadowOutline.Controls.Add(_includeShadow);
        var outlineLabel = new Label { Text = "外框 %", AutoSize = true, Margin = new Padding(0, 8, 8, 0) };
        _outlineWidth.Minimum = 0;
        _outlineWidth.Maximum = 12;
        _outlineWidth.DecimalPlaces = 1;
        _outlineWidth.Increment = 0.5m;
        _outlineWidth.Value = (decimal)Math.Clamp(_settings.OutlineWidthPercent, 0, 12);
        _outlineWidth.Width = 72;
        _outlineWidth.Margin = new Padding(0, 4, 0, 0);
        _outlineWidth.ValueChanged += async (_, _) =>
        {
            SaveCurrentSettings();
            await UpdatePreviewAsync();
        };
        shadowOutline.Controls.Add(outlineLabel);
        shadowOutline.Controls.Add(_outlineWidth);
        UpdateColorButtons();
        AddSettingSpan(watermarkSettings, 1, new Label
        {
            Text = "自訂顏色", Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft, Margin = new Padding(0),
        });
        AddSettingSpan(watermarkSettings, 2, customColors);
        AddSettingSpan(watermarkSettings, 3, shadowOutline);

        _outputFormat.DropDownStyle = ComboBoxStyle.DropDownList;
        _outputFormat.Items.AddRange(["保持原格式", "JPG", "PNG"]);
        _outputFormat.SelectedIndex = (int)_settings.OutputFormat;
        _outputFormat.SelectedIndexChanged += (_, _) =>
        {
            SaveCurrentSettings();
            UpdateFileNamePreview();
        };
        AddSetting(outputSettings, 0, "輸出格式", _outputFormat);

        _outputLocation.DropDownStyle = ComboBoxStyle.DropDownList;
        _outputLocation.Items.AddRange(["原資料夾", "timestamped 子資料夾", "自選資料夾"]);
        _outputLocation.SelectedIndex = (int)_settings.OutputLocationMode;
        _outputLocation.SelectedIndexChanged += (_, _) =>
        {
            if (_outputLocation.SelectedIndex == 2)
            {
                using var dialog = new FolderBrowserDialog { Description = "選擇輸出資料夾" };
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _customOutputFolder = dialog.SelectedPath;
                    _status.Text = $"輸出資料夾：{_customOutputFolder}";
                }
                else
                {
                    _outputLocation.SelectedIndex = 0;
                }
            }
            SaveCurrentSettings();
        };
        AddSetting(outputSettings, 1, "輸出位置", _outputLocation);

        _quality.Minimum = 70;
        _quality.Maximum = 100;
        _quality.Value = Math.Clamp(_settings.Quality, 70, 100);
        _quality.ValueChanged += (_, _) => SaveCurrentSettings();
        AddSetting(outputSettings, 2, "品質", _quality);

        _preserveExif.Text = "保留 EXIF";
        _preserveExif.Checked = _settings.PreserveExif;
        _preserveExif.AutoSize = true;
        _preserveExif.CheckedChanged += (_, _) => { _removeGps.Enabled = _preserveExif.Checked; SaveCurrentSettings(); };
        AddSettingSpan(advancedSettings, 0, _preserveExif);

        _removeGps.Text = "移除 GPS";
        _removeGps.Checked = _settings.RemoveGps;
        _removeGps.Enabled = _preserveExif.Checked;
        _removeGps.CheckedChanged += (_, _) => SaveCurrentSettings();
        _removeGps.AutoSize = true;
        AddSettingSpan(advancedSettings, 1, _removeGps);

        _setOutputFileTime.Text = "輸出檔案時間設為拍攝時間";
        _setOutputFileTime.Checked = _settings.SetOutputFileTimeToExifTime;
        _setOutputFileTime.AutoSize = true;
        _setOutputFileTime.CheckedChanged += (_, _) => SaveCurrentSettings();
        AddSettingSpan(advancedSettings, 2, _setOutputFileTime);

        _fileNameFormat.Text = _settings.OutputFileNameFormat;
        _fileNameFormat.TextChanged += (_, _) =>
        {
            SaveCurrentSettings();
            UpdateFileNamePreview();
        };
        var fileNameFormatLabel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            Margin = new Padding(0),
        };
        fileNameFormatLabel.Controls.Add(new Label
        {
            Text = "輸出檔名格式",
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 0),
        });
        _fileNameFormatInfo.Text = "ⓘ";
        _fileNameFormatInfo.AutoSize = true;
        _fileNameFormatInfo.Font = new Font("Segoe UI Symbol", 12F);
        _fileNameFormatInfo.ForeColor = SystemColors.HotTrack;
        _fileNameFormatInfo.Cursor = Cursors.Help;
        _fileNameFormatInfo.Margin = new Padding(4, 0, 0, 0);
        fileNameFormatLabel.Controls.Add(_fileNameFormatInfo);
        outputSettings.Controls.Add(fileNameFormatLabel, 0, 3);
        outputSettings.SetColumnSpan(fileNameFormatLabel, 2);
        AddSettingSpan(outputSettings, 4, _fileNameFormat);
        _fileNamePreview.AutoEllipsis = true;
        _fileNamePreview.ForeColor = SystemColors.GrayText;
        _fileNamePreview.TextAlign = ContentAlignment.MiddleLeft;
        AddSettingSpan(outputSettings, 5, _fileNamePreview);

        var resultActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = true,
            Margin = new Padding(0, 8, 0, 0),
        };
        _processCurrent.Text = "處理目前照片";
        _processCurrent.AutoSize = true;
        _processCurrent.Click += async (_, _) => await ProcessAsync(onlyCurrent: true);
        _processChecked.Text = "▶ 開始處理勾選照片";
        _processChecked.AutoSize = true;
        _processChecked.Click += async (_, _) => await ProcessAsync(onlyCurrent: false);
        _cancel.Text = "取消";
        _cancel.AutoSize = true;
        _cancel.Enabled = false;
        _cancel.Click += (_, _) => _processingCancellation?.Cancel();
        _retryFailed.Text = "重試失敗";
        _retryFailed.AutoSize = true;
        _retryFailed.Enabled = false;
        _retryFailed.Click += async (_, _) =>
        {
            foreach (var item in _items)
            {
                var photo = (PhotoScanResult)item.Tag!;
                item.Checked = photo.Status == PhotoStatus.Failed;
            }
            await ProcessAsync(onlyCurrent: false);
        };
        _exportReport.Text = "匯出報告";
        _exportReport.AutoSize = true;
        _exportReport.Enabled = false;
        _exportReport.Click += (_, _) => ExportReport();
        foreach (var actionButton in new[] { _retryFailed, _exportReport, _openOutputFolder })
        {
            actionButton.Padding = new Padding(8, 4, 8, 4);
            actionButton.Margin = new Padding(0, 0, 8, 8);
            actionButton.MinimumSize = new Size(0, 32);
        }
        resultActions.Controls.Add(_retryFailed);
        resultActions.Controls.Add(_exportReport);
        _openOutputFolder.Text = "開啟輸出資料夾";
        _openOutputFolder.AutoSize = true;
        _openOutputFolder.Enabled = false;
        _openOutputFolder.Click += (_, _) =>
        {
            if (_lastOutputFolder is not null && Directory.Exists(_lastOutputFolder))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + _lastOutputFolder + "\"") { UseShellExecute = true });
            }
        };
        resultActions.Controls.Add(_openOutputFolder);
        AddSettingSpan(advancedSettings, 3, resultActions);

        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 8,
            RowCount = 1,
            Margin = new Padding(0, 8, 0, 0),
        };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _actionsPanel = actions;
        _processCurrent.Padding = new Padding(16, 10, 16, 10);
        _processCurrent.Margin = new Padding(0, 8, 12, 8);
        _processCurrent.MinimumSize = new Size(0, 44);
        _processCurrent.Font = new Font(Font.FontFamily, 10.5f);
        _processChecked.Padding = new Padding(24, 10, 24, 10);
        _processChecked.Margin = new Padding(0, 8, 0, 8);
        _processChecked.MinimumSize = new Size(240, 44);
        _processChecked.BackColor = _palette.Accent;
        _processChecked.ForeColor = _palette.OnAccent;
        _processChecked.FlatStyle = FlatStyle.Flat;
        _processChecked.FlatAppearance.BorderSize = 1;
        _processChecked.FlatAppearance.BorderColor = _palette.Accent;
        _processChecked.Font = new Font(Font.FontFamily, 11f, FontStyle.Bold);
        languageLabel.Margin = new Padding(0, 12, 8, 0);
        _language.Margin = new Padding(0, 8, 8, 0);
        themeLabel.Margin = new Padding(0, 12, 8, 0);
        _theme.Margin = new Padding(0, 8, 8, 0);
        aboutButton.Margin = new Padding(0, 4, 8, 4);
        actions.Controls.Add(languageLabel, 0, 0);
        actions.Controls.Add(_language, 1, 0);
        actions.Controls.Add(themeLabel, 2, 0);
        actions.Controls.Add(_theme, 3, 0);
        actions.Controls.Add(aboutButton, 4, 0);
        actions.Controls.Add(_processCurrent, 6, 0);
        actions.Controls.Add(_processChecked, 7, 0);
        root.Controls.Add(actions, 0, 2);

        var progressPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 6, 0, 0),
        };
        _cancel.AutoSize = false;
        _cancel.Dock = DockStyle.Right;
        _cancel.Width = 90;
        _cancel.Margin = new Padding(8, 0, 0, 0);
        _etaLabel.Text = "ETA：--:--";
        _etaLabel.Dock = DockStyle.Right;
        _etaLabel.Width = 190;
        _etaLabel.TextAlign = ContentAlignment.MiddleCenter;
        _etaLabel.ForeColor = SystemColors.GrayText;
        _progressBar.Dock = DockStyle.Fill;
        _progressBar.Minimum = 0;
        _progressBar.Maximum = 100;
        _progressBar.Value = 0;
        progressPanel.Controls.Add(_progressBar);
        progressPanel.Controls.Add(_etaLabel);
        progressPanel.Controls.Add(_cancel);
        root.Controls.Add(progressPanel, 0, 3);

        ApplyLanguage();
        _loadingSettings = false;
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Text = "拖放照片或資料夾到視窗，或使用左上方按鈕加入。";
        root.Controls.Add(_status, 0, 4);
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        BackColor = _palette.Window;
        ForeColor = _palette.Text;
        _toolTip.BackColor = _palette.Card;
        _toolTip.ForeColor = _palette.Text;
        if (_list.ContextMenuStrip is not null)
        {
            _list.ContextMenuStrip.BackColor = _palette.Card;
            _list.ContextMenuStrip.ForeColor = _palette.Text;
        }
        ApplyThemeToControls(Controls, _palette.Window);
        // Primary action keeps accent pairing; secondary text stays readable.
        _processChecked.BackColor = _palette.Accent;
        _processChecked.ForeColor = _palette.OnAccent;
        _processChecked.FlatAppearance.BorderColor = _palette.Accent;
        _counts.ForeColor = _palette.SecondaryText;
        _etaLabel.ForeColor = _palette.SecondaryText;
        _fileNamePreview.ForeColor = _palette.SecondaryText;
        _fileNameFormatInfo.ForeColor = _palette.Accent;
        _preview.BorderStyle = BorderStyle.FixedSingle;
        UpdateColorButtons();
    }

    private void ApplyThemeToControls(Control.ControlCollection controls, Color surface)
    {
        foreach (Control control in controls)
        {
            var childSurface = surface;
            switch (control)
            {
                case GroupBox group:
                    group.BackColor = _palette.Card;
                    group.ForeColor = _palette.Text;
                    childSurface = _palette.Card;
                    break;
                case ListView list:
                    list.BackColor = _palette.Input;
                    list.ForeColor = _palette.Text;
                    list.BorderStyle = BorderStyle.FixedSingle;
                    // System gridlines/header render white in dark mode;
                    // owner-draw the header and drop gridlines there.
                    list.GridLines = !_palette.IsDark;
                    list.OwnerDraw = true;
                    break;
                case TextBox textBox:
                    textBox.BackColor = _palette.Input;
                    textBox.ForeColor = _palette.Text;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case ComboBox combo:
                    combo.BackColor = _palette.Input;
                    combo.ForeColor = _palette.Text;
                    combo.FlatStyle = FlatStyle.Flat;
                    break;
                case NumericUpDown numeric:
                    numeric.BackColor = _palette.Input;
                    numeric.ForeColor = _palette.Text;
                    numeric.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case Button button when button == _textColorButton
                    || button == _shadowColorButton || button == _outlineColorButton:
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 1;
                    button.FlatAppearance.BorderColor = _palette.Border;
                    button.UseVisualStyleBackColor = false;
                    break;
                case Button button:
                    button.BackColor = _palette.Button;
                    button.ForeColor = _palette.Text;
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 1;
                    button.FlatAppearance.BorderColor = _palette.Border;
                    button.UseVisualStyleBackColor = false;
                    break;
                case CheckBox check:
                    check.BackColor = surface;
                    check.ForeColor = _palette.Text;
                    check.UseVisualStyleBackColor = false;
                    break;
                case Label label:
                    label.BackColor = surface;
                    label.ForeColor = _palette.Text;
                    break;
                case SplitContainer split:
                    split.BackColor = _palette.Window;
                    split.Panel1.BackColor = _palette.Window;
                    split.Panel2.BackColor = _palette.Window;
                    break;
                case Panel panel when panel.Tag as string == "separator":
                    panel.BackColor = _palette.Border;
                    break;
                case Panel panel:
                    panel.BackColor = surface;
                    break;
            }
            ApplyThemeToControls(control.Controls, childSurface);
        }
    }

    private static Button CreateButton(string text, EventHandler handler)
    {
        var button = new Button
        {
            Text = text, AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Margin = new Padding(0, 0, 8, 0),
            MinimumSize = new Size(0, 32),
        };
        button.Click += handler;
        return button;
    }

    private static Panel CreateSeparator() => new()
    {
        Width = 1, Height = 24,
        Tag = "separator",
        Margin = new Padding(4, 4, 12, 4),
    };

    private (GroupBox, TableLayoutPanel) CreateSection(string title, int[] rowHeights)
    {
        var inner = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = rowHeights.Length,
            Padding = new Padding(12, 4, 12, 12),
            Font = Font,
        };
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var height in rowHeights)
        {
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        }

        var card = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 16, 0),
            Padding = new Padding(0),
            Font = new Font(Font, FontStyle.Bold),
        };
        card.Controls.Add(inner);
        return (card, inner);
    }

    private static void AddSettingSpan(TableLayoutPanel panel, int row, Control control)
    {
        control.Dock = DockStyle.Fill;
        if (control.Margin == Padding.Empty)
        {
            control.Margin = new Padding(0, 2, 0, 2);
        }
        panel.Controls.Add(control, 0, row);
        panel.SetColumnSpan(control, 2);
    }

    private static void AddSetting(TableLayoutPanel panel, int row, string label, Control control)
    {
        panel.Controls.Add(new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
        }, 0, row);
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(12, 4, 0, 4);
        panel.Controls.Add(control, 1, row);
    }

    private async Task AddFilesAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "照片|*.jpg;*.jpeg;*.png;*.webp;*.tif;*.tiff;*.bmp;*.heic;*.heif|所有檔案|*.*",
            InitialDirectory = Directory.Exists(_settings.LastImportFolder) ? _settings.LastImportFolder : string.Empty,
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _settings = _settings with { LastImportFolder = Path.GetDirectoryName(dialog.FileNames.FirstOrDefault()) };
            SaveCurrentSettings();
            await AddPathsAsync(dialog.FileNames);
        }
    }

    private async Task AddFolderAsync()
    {
        using var dialog = new FolderBrowserDialog { Description = "選擇照片資料夾", SelectedPath = Directory.Exists(_settings.LastImportFolder) ? _settings.LastImportFolder : string.Empty };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _settings = _settings with { LastImportFolder = dialog.SelectedPath };
            SaveCurrentSettings();
            await AddPathsAsync([dialog.SelectedPath]);
        }
    }

    public void ReceiveExternalPaths(IReadOnlyList<string> paths)
    {
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        Show();
        Activate();
        BringToFront();
        if (paths.Count > 0)
        {
            _ = AddPathsAsync(paths);
        }
    }

    private async Task AddPathsAsync(IEnumerable<string> paths)
    {
        var files = ExpandPaths(paths).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var existing = _items
            .Select(item => ((PhotoScanResult)item.Tag!).Path)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        files = files.Where(file => !existing.Contains(Path.GetFullPath(file))).ToList();
        if (files.Count == 0)
        {
            return;
        }

        SetBusy(true, $"正在掃描 {files.Count} 張照片…", files.Count);
        try
        {
            var scanStartedAt = DateTime.UtcNow;
            var results = new List<PhotoScanResult>();
            for (var index = 0; index < files.Count; index++)
            {
                var file = files[index];
                results.Add(await Task.Run(() => _scanner.Scan(file)));
                UpdateProgress(index + 1, files.Count, DateTime.UtcNow - scanStartedAt);
            }
            foreach (var result in results)
            {
                var item = new ListViewItem(result.FileName)
                {
                    Tag = result,
                    Checked = result.CanProcess,
                    BackColor = _palette.Input,
                    ForeColor = _palette.Text,
                    UseItemStyleForSubItems = true,
                };
                item.SubItems.Add(result.Format.ToString());
                item.SubItems.Add(result.Width > 0 ? $"{result.Width}×{result.Height}" : "-");
                item.SubItems.Add(result.ExifTime?.ToString("yyyy/MM/dd HH:mm:ss") ?? "-");
                item.SubItems.Add(result.TimeSource.ToString());
                item.SubItems.Add(result.Message ?? result.Status.ToString());
                _items.Add(item);
            }

            RefreshList();
            if (_list.SelectedItems.Count == 0 && _list.Items.Count > 0)
            {
                _list.Items[0].Selected = true;
            }

            _status.Text = $"已加入 {results.Count} 張；可處理 {results.Count(result => result.CanProcess)} 張。";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private IEnumerable<string> ExpandPaths(IEnumerable<string> paths)
    {
        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".tif", ".tiff", ".bmp", ".heic", ".heif",
        };

        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                yield return path;
            }
            else if (Directory.Exists(path))
            {
                var option = _includeSubfolders.Checked
                    ? SearchOption.AllDirectories
                    : SearchOption.TopDirectoryOnly;
                foreach (var file in Directory.EnumerateFiles(path, "*", option)
                             .Where(file => extensions.Contains(Path.GetExtension(file)))
                             .OrderBy(file => file, NaturalStringComparer.Instance))
                {
                    yield return file;
                }
            }
        }
    }

    private PhotoScanResult? SelectedPhoto =>
        _list.SelectedItems.Count == 0 ? null : (PhotoScanResult)_list.SelectedItems[0].Tag!;

    private async Task UpdatePreviewAsync()
    {
        UpdateFileNamePreview();
        var photo = SelectedPhoto;
        if (photo is null || photo.Status == PhotoStatus.Missing)
        {
            _previewCts?.Cancel();
            ClearPreview();
            return;
        }

        // Debounce + cancel stale work so continuous color changes only
        // render the latest state; keep the last preview visible meanwhile.
        _previewCts?.Cancel();
        _previewCts = new CancellationTokenSource();
        var token = _previewCts.Token;
        var version = ++_previewVersion;
        var colors = CurrentColors;
        var includeShadow = _includeShadow.Checked;
        var outlineWidth = (double)_outlineWidth.Value;
        var isNewPhoto = !string.Equals(_previewPath, photo.Path, StringComparison.OrdinalIgnoreCase);
        try
        {
            await Task.Delay(150, token);
            var watermarkBytes = await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                return _processor.CreatePreview(photo, colors,
                    includeShadow: includeShadow, outlineWidthPercent: outlineWidth);
            }, token);
            var watermarkImage = ImageFromBytes(watermarkBytes);
            Image? originalImage = _previewOriginalImage;
            if (isNewPhoto || originalImage is null)
            {
                var originalBytes = await Task.Run(() =>
                {
                    token.ThrowIfCancellationRequested();
                    return _processor.CreatePreview(photo, colors, showWatermark: false);
                }, token);
                originalImage = ImageFromBytes(originalBytes);
            }
            if (version != _previewVersion || token.IsCancellationRequested)
            {
                watermarkImage.Dispose();
                if (!ReferenceEquals(originalImage, _previewOriginalImage)) originalImage?.Dispose();
                return;
            }

            var oldWatermark = _previewWatermarkImage;
            var oldOriginal = isNewPhoto ? _previewOriginalImage : null;
            _previewWatermarkImage = watermarkImage;
            _previewOriginalImage = originalImage;
            _previewPath = photo.Path;
            _preview.SetImages(_previewWatermarkImage, _previewOriginalImage, resetView: isNewPhoto);
            oldWatermark?.Dispose();
            oldOriginal?.Dispose();
            _status.Text = $"{photo.FileName}：{photo.Message ?? photo.Status.ToString()}";
        }
        catch (OperationCanceledException) { /* superseded by a newer request */ }
        catch (Exception ex)
        {
            if (version == _previewVersion) _status.Text = $"預覽失敗：{ex.Message}";
        }
    }

    private static Image ImageFromBytes(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var image = Image.FromStream(stream);
        return new Bitmap(image);
    }

    private void ClearPreview()
    {
        _preview.SetImages(null, null, resetView: true);
        _previewWatermarkImage?.Dispose();
        _previewOriginalImage?.Dispose();
        _previewWatermarkImage = null;
        _previewOriginalImage = null;
        _previewPath = null;
    }

    // target: 0 = text, 1 = shadow, 2 = outline
    private async Task ChooseColorAsync(int target)
    {
        var current = target switch { 0 => _colors.Text, 1 => _colors.Shadow, _ => _colors.OutlineColor };
        using var dialog = new ColorDialog
        {
            Color = Color.FromArgb(current.Red, current.Green, current.Blue),
            FullOpen = true,
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var selected = new RgbColor(dialog.Color.R, dialog.Color.G, dialog.Color.B);
        _colors = target switch
        {
            0 => _colors with { Text = selected },
            1 => _colors with { Shadow = selected },
            _ => _colors with { Outline = selected },
        };
        _loadingSettings = true;
        _colorPreset.SelectedIndex = WatermarkColors.Presets.Count;
        _loadingSettings = false;
        UpdateColorButtons();
        SaveCurrentSettings();
        await UpdatePreviewAsync();
    }

    private void UpdateColorButtons()
    {
        _textColorButton.Text = $"{(CurrentLanguageCode switch { UiText.TraditionalChineseTaiwan => "文字", UiText.JapaneseJapan => "文字", _ => "Text" })} {_colors.Text.ToHex()}";
        _textColorButton.BackColor = Color.FromArgb(_colors.Text.Red, _colors.Text.Green, _colors.Text.Blue);
        _textColorButton.ForeColor = _colors.Text.Red + _colors.Text.Green + _colors.Text.Blue > 420
            ? Color.Black
            : Color.White;
        _shadowColorButton.Text = $"{(CurrentLanguageCode switch { UiText.TraditionalChineseTaiwan => "陰影", UiText.JapaneseJapan => "影", _ => "Shadow" })} {_colors.Shadow.ToHex()}";
        _shadowColorButton.BackColor = Color.FromArgb(_colors.Shadow.Red, _colors.Shadow.Green, _colors.Shadow.Blue);
        _shadowColorButton.ForeColor = _colors.Shadow.Red + _colors.Shadow.Green + _colors.Shadow.Blue > 420
            ? Color.Black
            : Color.White;
        _outlineColorButton.Text = $"{(CurrentLanguageCode switch { UiText.TraditionalChineseTaiwan => "外框", UiText.JapaneseJapan => "輪郭", _ => "Outline" })} {_colors.OutlineColor.ToHex()}";
        _outlineColorButton.BackColor = Color.FromArgb(_colors.OutlineColor.Red, _colors.OutlineColor.Green, _colors.OutlineColor.Blue);
        _outlineColorButton.ForeColor = _colors.OutlineColor.Red + _colors.OutlineColor.Green + _colors.OutlineColor.Blue > 420
            ? Color.Black
            : Color.White;
    }

    private void ApplySplitterRatio()
    {
        if (_mainSplit.Width <= 360 + 420 + _mainSplit.SplitterWidth)
        {
            return;
        }

        _loadingSettings = true;
        _mainSplit.Panel1MinSize = 360;
        _mainSplit.Panel2MinSize = 420;
        _mainSplit.SplitterDistance = Math.Clamp(
            (int)(_mainSplit.Width * _settings.SplitterRatio),
            _mainSplit.Panel1MinSize,
            _mainSplit.Width - _mainSplit.Panel2MinSize - _mainSplit.SplitterWidth);
        _loadingSettings = false;
    }

    private void SaveCurrentSettings()
    {
        if (_loadingSettings)
        {
            return;
        }

        try
        {
            var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            _settings = _settings with
            {
                TextColor = _colors.Text.ToHex(),
                ShadowColor = _colors.Shadow.ToHex(),
                OutlineColor = _colors.OutlineColor.ToHex(),
                ColorPresetIndex = Math.Max(0, _colorPreset.SelectedIndex),
                OutputFormat = (OutputFormat)Math.Max(0, _outputFormat.SelectedIndex),
                OutputLocationMode = (OutputLocationMode)Math.Max(0, _outputLocation.SelectedIndex),
                CustomOutputFolder = _customOutputFolder,
                Quality = (int)_quality.Value,
                PreserveExif = _preserveExif.Checked,
                RemoveGps = _removeGps.Checked,
                IncludeSubfolders = _includeSubfolders.Checked,
                Language = _language.SelectedIndex switch { 1 => UiText.TraditionalChineseTaiwan, 2 => UiText.EnglishUnitedStates, 3 => UiText.JapaneseJapan, _ => "FollowWindows" },
                ThemePreference = _theme.SelectedIndex >= 0
                    ? (ThemePreference)_theme.SelectedIndex : _settings.ThemePreference,
                IncludeShadow = _includeShadow.Checked,
                OutlineWidthPercent = (double)_outlineWidth.Value,
                SetOutputFileTimeToExifTime = _setOutputFileTime.Checked,
                OutputFileNameFormat = _fileNameFormat.Text,
                ListColumnWidths = _list.Columns.Cast<ColumnHeader>().Select(column => column.Width).ToArray(),
                WindowLeft = bounds.Left,
                WindowTop = bounds.Top,
                WindowWidth = bounds.Width,
                WindowHeight = bounds.Height,
                WindowMaximized = WindowState == FormWindowState.Maximized,
                SplitterRatio = _mainSplit.Width > 0
                    ? (double)_mainSplit.SplitterDistance / _mainSplit.Width
                    : _settings.SplitterRatio,
            };
            _settingsStore.Save(_settings);
        }
        catch
        {
            // Settings persistence must never block photo processing.
        }
    }

    private WatermarkColors CurrentColors => _colors;

    private ProcessingOptions CurrentOptions =>
        new(
            CurrentColors,
            _outputFormat.SelectedIndex switch
            {
                1 => OutputFormat.Jpeg,
                2 => OutputFormat.Png,
                _ => OutputFormat.KeepOriginal,
            },
            _outputLocation.SelectedIndex switch
            {
                1 => OutputLocationMode.TimestampedSubfolder,
                2 => OutputLocationMode.CustomFolder,
                _ => OutputLocationMode.OriginalFolder,
            },
            _customOutputFolder,
            (int)_quality.Value,
            _preserveExif.Checked,
            _removeGps.Checked,
            IncludeShadow: _includeShadow.Checked,
            OutlineWidthPercent: (double)_outlineWidth.Value,
            SetOutputFileTimeToExifTime: _setOutputFileTime.Checked,
            OutputFileNameFormat: _fileNameFormat.Text);

    private string? Preflight(IReadOnlyList<PhotoScanResult> photos, ProcessingOptions options)
    {
        var missing = photos.Where(photo => !File.Exists(photo.Path)).ToList();
        if (missing.Count > 0)
        {
            return $"有 {missing.Count} 張原始照片已不存在，請重新掃描或移除後再處理。";
        }

        var outputFolders = photos
            .Select(photo => options.OutputLocationMode switch
            {
                OutputLocationMode.CustomFolder => options.CustomOutputFolder,
                OutputLocationMode.TimestampedSubfolder => Path.Combine(Path.GetDirectoryName(photo.Path)!, "timestamped"),
                _ => Path.GetDirectoryName(photo.Path),
            })
            .Where(folder => !string.IsNullOrWhiteSpace(folder))
            .Select(folder => folder!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (outputFolders.Count == 0)
        {
            return "尚未選擇輸出資料夾。";
        }

        foreach (var folder in outputFolders)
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
                return $"輸出資料夾無法寫入：{folder}（{ex.Message}）";
            }
        }

        var estimatedBytes = photos.Sum(photo => new FileInfo(photo.Path).Length);
        foreach (var group in photos.GroupBy(photo => Path.GetPathRoot(photo.Path), StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var drive = new DriveInfo(group.Key!);
                if (drive.IsReady && drive.AvailableFreeSpace < estimatedBytes)
                {
                    return $"磁碟空間可能不足：預估需要約 {estimatedBytes / 1024 / 1024} MB，{group.Key} 剩餘約 {drive.AvailableFreeSpace / 1024 / 1024} MB。";
                }
            }
            catch
            {
                // Network and removable paths may not expose DriveInfo; write probe already passed.
            }
        }

        return null;
    }

    private static void WriteProcessingLog(IReadOnlyList<ProcessingReportEntry> report)
    {
        try
        {
            var logFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ExifDateMark",
                "logs");
            Directory.CreateDirectory(logFolder);
            var logPath = Path.Combine(logFolder, $"{DateTime.Now:yyyy-MM-dd}.log");
            var lines = report.Select(entry =>
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{entry.Result}\t{entry.OriginalPath}\t{entry.OutputPath ?? string.Empty}\t{entry.Error ?? string.Empty}");
            File.AppendAllLines(logPath, lines);
            foreach (var oldLog in Directory.EnumerateFiles(logFolder, "*.log")
                         .Where(path => File.GetLastWriteTime(path) < DateTime.Now.AddDays(-30)))
            {
                File.Delete(oldLog);
            }
        }
        catch
        {
            // Logging must never block photo processing.
        }
    }

    private async Task ProcessAsync(bool onlyCurrent)
    {
        if (_isBusy)
        {
            return;
        }

        var items = onlyCurrent
            ? _list.SelectedItems.Cast<ListViewItem>().Take(1).ToList()
            : _items.Where(item => item.Checked).ToList();
        var photos = items
            .Select(item => (Item: item, Photo: (PhotoScanResult)item.Tag!))
            .Where(entry => entry.Photo.CanProcess)
            .ToList();
        var skipped = items.Count - photos.Count;

        if (photos.Count == 0)
        {
            MessageBox.Show(this, "沒有可處理的照片。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var preflightError = Preflight(photos.Select(entry => entry.Photo).ToList(), CurrentOptions);
        if (preflightError is not null)
        {
            MessageBox.Show(this, preflightError, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _status.Text = preflightError;
            return;
        }

        _processingCancellation = new CancellationTokenSource();
        var cancellationToken = _processingCancellation.Token;
        SetBusy(true, $"正在處理 {photos.Count} 張照片…", photos.Count);
        var startedAt = DateTime.UtcNow;
        var success = 0;
        var failed = 0;
        var cancelled = 0;
        var completed = 0;
        var report = new System.Collections.Concurrent.ConcurrentBag<ProcessingReportEntry>();
        var gate = new WeightedSemaphore(BatchPlanner.MemoryBudgetBytes, BatchPlanner.MaxConcurrentPhotos);

        try
        {
            var options = CurrentOptions;
            var tasks = photos.Select(async (entry, index) =>
            {
                var (item, photo) = entry;
                // Sequence numbers follow batch/list order, assigned before
                // parallel processing starts (not completion order).
                var itemOptions = options with { SequenceNumber = index + 1 };
                try
                {
                    using var lease = await gate.AcquireAsync(
                        BatchPlanner.EstimateMemoryBytes(photo.Width, photo.Height),
                        cancellationToken);
                    var result = await Task.Run(
                        () => _processor.Process(photo, itemOptions, cancellationToken),
                        CancellationToken.None);
                    if (result.Success)
                    {
                        Interlocked.Increment(ref success);
                        item.Checked = false;
                        item.Tag = photo with { Status = PhotoStatus.Completed, Message = result.OutputPath };
                        report.Add(new ProcessingReportEntry(photo.Path, photo.ExifTime, result.OutputPath, "Success", null));
                    }
                    else
                    {
                        Interlocked.Increment(ref failed);
                        item.Tag = photo with { Status = PhotoStatus.Failed, Message = result.Message };
                        report.Add(new ProcessingReportEntry(photo.Path, photo.ExifTime, result.OutputPath, "Failed", result.Message));
                    }

                    item.SubItems[5].Text = result.Message;
                }
                catch (OperationCanceledException)
                {
                    Interlocked.Increment(ref cancelled);
                    item.SubItems[5].Text = "已取消";
                    report.Add(new ProcessingReportEntry(photo.Path, photo.ExifTime, null, "Cancelled", null));
                }
                finally
                {
                    var done = Interlocked.Increment(ref completed);
                    UpdateProgress(done, photos.Count, DateTime.UtcNow - startedAt);
                    _status.Text = $"處理中：{done}/{photos.Count}，成功 {success}，失敗 {failed}，取消 {cancelled}。";
                }
            });
            await Task.WhenAll(tasks);
            _lastReport = report.OrderBy(entry => entry.OriginalPath, StringComparer.OrdinalIgnoreCase).ToList();
            _exportReport.Enabled = _lastReport.Count > 0;
            _retryFailed.Enabled = failed > 0;
            _lastOutputFolder = _lastReport
                .Select(entry => entry.OutputPath)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => Path.GetDirectoryName(path!))
                .FirstOrDefault();
            _openOutputFolder.Enabled = _lastOutputFolder is not null;
            WriteProcessingLog(_lastReport);
            UpdateCounts();
            _status.Text = cancellationToken.IsCancellationRequested
                ? $"已取消：成功 {success}，失敗 {failed}，取消 {cancelled}，跳過 {skipped}。"
                : $"處理完成：成功 {success}，失敗 {failed}，跳過 {skipped}。";
        }
        finally
        {
            _processingCancellation.Dispose();
            _processingCancellation = null;
            SetBusy(false);
        }
    }

    private void ExportReport()
    {
        if (_lastReport.Count == 0)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV 檔案 (*.csv)|*.csv",
            FileName = $"ExifDateMark-report-{DateTime.Now:yyyyMMdd-HHmmss}.csv",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        File.WriteAllText(dialog.FileName, ProcessingReport.ToCsv(_lastReport, CurrentLanguageCode), new System.Text.UTF8Encoding(true));
        _status.Text = $"報告已匯出：{dialog.FileName}";
    }

    private string CurrentLanguageCode => _language.SelectedIndex switch
    {
        1 => UiText.TraditionalChineseTaiwan,
        2 => UiText.EnglishUnitedStates,
        3 => UiText.JapaneseJapan,
        _ => UiText.NormalizeLanguageCode(CultureInfo.CurrentUICulture.Name),
    };


    private void ApplyLanguage()
    {
        var languageCode = CurrentLanguageCode;
        Text = languageCode switch
        {
            UiText.TraditionalChineseTaiwan => "ExifDateMark－照片日期時間浮水印",
            UiText.JapaneseJapan => "ExifDateMark – 写真日時透かし",
            _ => "ExifDateMark – Photo Date & Time Watermark",
        };
        ApplyLanguageToControls(Controls, languageCode);
        foreach (ColumnHeader column in _list.Columns)
        {
            column.Text = UiText.Translate(column.Text, languageCode);
        }
        if (_list.ContextMenuStrip is not null)
        {
            foreach (ToolStripItem item in _list.ContextMenuStrip.Items)
            {
                item.Text = UiText.Translate(item.Text ?? string.Empty, languageCode);
            }
        }
        UpdateCounts();
        UpdateColorButtons();
        var fileNameFormatHelp = UiText.Get("FileNameFormatHelp", languageCode);
        _toolTip.SetToolTip(_fileNameFormat, fileNameFormatHelp);
        _toolTip.SetToolTip(_fileNameFormatInfo, fileNameFormatHelp);
        _fileNameFormatInfo.AccessibleName =
            UiText.Get("OutputFileNameFormat", languageCode);
        UpdateFileNamePreview();
    }

    private void UpdateFileNamePreview()
    {
        var photo = SelectedPhoto;
        var sourcePath = photo?.Path ?? @"C:\IMG_1606.jpg";
        var exifTime = photo?.ExifTime ?? new DateTime(2026, 12, 20, 9, 35, 38);
        var formatted = OutputFileNameFormatter.Format(
            _fileNameFormat.Text, sourcePath, exifTime, sequenceNumber: 1);
        var outputFormat = _outputFormat.SelectedIndex switch
        {
            1 => OutputFormat.Jpeg,
            2 => OutputFormat.Png,
            _ => OutputFormat.KeepOriginal,
        };
        var extension = OutputPathPlanner.GetExtension(
            OutputPathPlanner.ResolveOutputFormat(photo?.Format ?? PhotoFormat.Jpeg, outputFormat));
        var languageCode = CurrentLanguageCode;
        var text = $"{UiText.Get("FileNameExample", languageCode)}: {formatted.Name}{extension}";
        if (formatted.UsedFallback)
        {
            text += $" ({UiText.Get("FileNameFormatEmptyFallback", languageCode)})";
        }

        if (formatted.UnknownTokens.Count > 0)
        {
            text += $" ({UiText.Get("FileNameFormatUnknownTokens", languageCode)}: {string.Join(", ", formatted.UnknownTokens)})";
        }

        _fileNamePreview.Text = text;
    }

    private void ApplyLanguageToControls(Control.ControlCollection controls, string languageCode)
    {
        foreach (Control control in controls)
        {
            if (control is ComboBox combo && combo != _language)
            {
                var selected = combo.SelectedIndex;
                for (var i = 0; i < combo.Items.Count; i++)
                {
                    combo.Items[i] = UiText.Translate(combo.Items[i]?.ToString() ?? string.Empty, languageCode);
                }
                combo.SelectedIndex = selected;
            }
            else if (control is not ListView and not PreviewControl
                     && control != _fileNameFormat && control != _fileNamePreview
                     && control != _fileNameFormatInfo)
            {
                control.Text = UiText.Translate(control.Text, languageCode);
            }
            ApplyLanguageToControls(control.Controls, languageCode);
        }
    }

    private void SetChecked(Func<ListViewItem, bool> predicate)
    {
        foreach (var item in _items)
        {
            item.Checked = predicate(item);
        }
        RefreshList();
    }

    private void RefreshList()
    {
        var selectedPath = SelectedPhoto?.Path;
        _list.BeginUpdate();
        try
        {
            _list.Items.Clear();
            foreach (var item in _items.Where(MatchesFilter))
            {
                _list.Items.Add(item);
                item.Selected = string.Equals(
                    ((PhotoScanResult)item.Tag!).Path,
                    selectedPath,
                    StringComparison.OrdinalIgnoreCase);
            }
        }
        finally
        {
            _list.EndUpdate();
        }
        UpdateCounts();
    }

    private bool MatchesFilter(ListViewItem item)
    {
        var photo = (PhotoScanResult)item.Tag!;
        return _filter.SelectedIndex switch
        {
            1 => photo.CanProcess,
            2 => photo.Status == PhotoStatus.Completed,
            3 => photo.Status is PhotoStatus.NoExifTime or PhotoStatus.Unsupported or PhotoStatus.Missing,
            4 => photo.Status == PhotoStatus.Failed,
            _ => true,
        };
    }

    private void UpdateCounts()
    {
        var total = _items.Count;
        var checkedCount = _items.Count(item => item.Checked);
        var processable = _items.Count(item => ((PhotoScanResult)item.Tag!).CanProcess);
        var problems = _items.Count(item => !((PhotoScanResult)item.Tag!).CanProcess);
        _counts.Text = CurrentLanguageCode switch { UiText.TraditionalChineseTaiwan => $"共 {total}，勾選 {checkedCount}，可處理 {processable}，問題 {problems}", UiText.JapaneseJapan => $"合計 {total}、チェック {checkedCount}、処理可能 {processable}、問題 {problems}", _ => $"Total {total}, checked {checkedCount}, processable {processable}, problems {problems}" };
    }

    private void SortByColumn(int column)
    {
        if (_sortColumn == column)
        {
            _sortAscending = !_sortAscending;
        }
        else
        {
            _sortColumn = column;
            _sortAscending = true;
        }

        _items.Sort((left, right) =>
        {
            var a = (PhotoScanResult)left.Tag!;
            var b = (PhotoScanResult)right.Tag!;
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

    private ContextMenuStrip CreateListContextMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("開啟原圖所在資料夾", null, (_, _) => OpenInExplorer(SelectedPhoto?.Path));
        menu.Items.Add("複製完整路徑", null, (_, _) =>
        {
            if (SelectedPhoto is not null)
            {
                Clipboard.SetText(SelectedPhoto.Path);
            }
        });
        menu.Items.Add("重新掃描 EXIF", null, async (_, _) => await RescanSelectedAsync());
        menu.Items.Add("開啟輸出檔案位置", null, (_, _) =>
        {
            var photo = SelectedPhoto;
            if (photo?.Status == PhotoStatus.Completed && photo.Message is not null)
            {
                OpenInExplorer(photo.Message);
            }
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("從清單移除", null, (_, _) => RemoveSelected());
        return menu;
    }

    private async Task RescanSelectedAsync()
    {
        var item = _list.SelectedItems.Cast<ListViewItem>().FirstOrDefault();
        if (item is null)
        {
            return;
        }

        var old = (PhotoScanResult)item.Tag!;
        var scanned = await Task.Run(() => _scanner.Scan(old.Path));
        item.Tag = scanned;
        item.Text = scanned.FileName;
        item.Checked = scanned.CanProcess;
        item.SubItems[1].Text = scanned.Format.ToString();
        item.SubItems[2].Text = scanned.Width > 0 ? $"{scanned.Width}×{scanned.Height}" : "-";
        item.SubItems[3].Text = scanned.ExifTime?.ToString("yyyy/MM/dd HH:mm:ss") ?? "-";
        item.SubItems[4].Text = scanned.TimeSource.ToString();
        item.SubItems[5].Text = scanned.Message ?? scanned.Status.ToString();
        RefreshList();
        await UpdatePreviewAsync();
    }

    private static void OpenInExplorer(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var argument = File.Exists(path) ? "/select,\"" + path + "\"" : "\"" + Path.GetDirectoryName(path) + "\"";
        Process.Start(new ProcessStartInfo("explorer.exe", argument) { UseShellExecute = true });
    }

    private void RemoveSelected()
    {
        foreach (var item in _list.SelectedItems.Cast<ListViewItem>().ToList())
        {
            _items.Remove(item);
        }
        RefreshList();
    }

    private void ClearList()
    {
        _items.Clear();
        RefreshList();
        ClearPreview();
        _status.Text = "清單已清除。";
    }

    private void SetBusy(bool busy, string? status = null, int total = 0)
    {
        _isBusy = busy;
        _mainSplit.Enabled = !busy;
        if (_settingsPanel is not null) _settingsPanel.Enabled = !busy;
        if (_actionsPanel is not null)
        {
            foreach (Control control in _actionsPanel.Controls)
            {
                if (control != _processCurrent && control != _processChecked)
                {
                    control.Enabled = !busy;
                }
            }
        }
        // WinForms grays disabled button text to low contrast; keep the
        // process buttons enabled with explicit disabled colors instead
        // and guard the click handlers with _isBusy.
        _processChecked.BackColor = busy ? _palette.DisabledBackground : _palette.Accent;
        _processChecked.ForeColor = busy ? _palette.DisabledText : _palette.OnAccent;
        _processChecked.FlatAppearance.BorderColor =
            busy ? _palette.Border : _palette.Accent;
        _processCurrent.BackColor = busy ? _palette.DisabledBackground : _palette.Button;
        _processCurrent.ForeColor = busy ? _palette.DisabledText : _palette.Text;
        AllowDrop = !busy;
        UseWaitCursor = busy;
        _cancel.Enabled = busy && _processingCancellation is not null;
        if (busy)
        {
            _progressBar.Style = total > 0 ? ProgressBarStyle.Continuous : ProgressBarStyle.Marquee;
            _progressBar.Maximum = Math.Max(1, total);
            _progressBar.Value = 0;
            _etaLabel.Text = "ETA：計算中…";
        }
        else
        {
            _progressBar.Style = ProgressBarStyle.Continuous;
            if (_progressBar.Maximum > 0)
            {
                _progressBar.Value = _progressBar.Maximum;
            }
            _etaLabel.Text = "ETA：00:00";
        }

        if (status is not null)
        {
            _status.Text = status;
        }
    }

    private void UpdateProgress(int completed, int total, TimeSpan elapsed)
    {
        _progressBar.Maximum = Math.Max(1, total);
        _progressBar.Value = Math.Clamp(completed, 0, _progressBar.Maximum);
        var eta = ProgressEstimator.EstimateRemaining(elapsed, completed, total);
        _etaLabel.Text = eta is null
            ? "ETA：計算中…"
            : $"ETA：{FormatDuration(eta.Value)}（{completed}/{total}）";
    }

    private static string FormatDuration(TimeSpan duration)
    {
        return duration.TotalHours >= 1
            ? duration.ToString(@"hh\:mm\:ss")
            : duration.ToString(@"mm\:ss");
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private async void OnDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] paths)
        {
            await AddPathsAsync(paths);
        }
    }
}
