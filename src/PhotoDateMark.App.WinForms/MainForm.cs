using PhotoDateMark.Core;
using PhotoDateMark.Imaging.Magick;

namespace PhotoDateMark.App.WinForms;

public sealed class MainForm : Form
{
    private readonly PhotoScanner _scanner = new();
    private readonly MagickImageProcessor _processor = new();
    private readonly ListView _list = new();
    private readonly PreviewControl _preview = new();
    private readonly Label _zoomLabel = new();
    private readonly SplitContainer _mainSplit = new();
    private Image? _previewWatermarkImage;
    private Image? _previewOriginalImage;
    private string? _previewPath;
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
    private List<ProcessingReportEntry> _lastReport = [];
    private readonly Button _textColorButton = new();
    private readonly Button _shadowColorButton = new();
    private readonly SettingsStore _settingsStore = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PhotoDateMark",
        "settings.json"));
    private AppSettings _settings = AppSettings.Default;
    private WatermarkColors _colors = WatermarkColors.WhiteOnBlack;
    private bool _loadingSettings;
    private CancellationTokenSource? _processingCancellation;
    private string? _customOutputFolder;

    public MainForm(IEnumerable<string>? initialPaths = null)
    {
        var loadResult = _settingsStore.Load();
        _settings = loadResult.Settings;
        _colors = _settings.Colors;
        _customOutputFolder = _settings.CustomOutputFolder;

        Text = "PhotoDateMark－照片日期時間浮水印（Prototype）";
        Width = _settings.WindowWidth;
        Height = _settings.WindowHeight;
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
            RowCount = 3,
            Padding = new Padding(10),
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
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
            RowCount = 2,
            ColumnCount = 1,
        };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _mainSplit.Panel1.Controls.Add(left);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
        };
        toolbar.Controls.Add(CreateButton("加入照片", async (_, _) => await AddFilesAsync()));
        toolbar.Controls.Add(CreateButton("加入資料夾", async (_, _) => await AddFolderAsync()));
        toolbar.Controls.Add(CreateButton("移除選取", (_, _) => RemoveSelected()));
        toolbar.Controls.Add(CreateButton("清除清單", (_, _) => ClearList()));
        _includeSubfolders.Text = "包含子資料夾";
        _includeSubfolders.Checked = _settings.IncludeSubfolders;
        _includeSubfolders.CheckedChanged += (_, _) => SaveCurrentSettings();
        _includeSubfolders.AutoSize = true;
        _includeSubfolders.Margin = new Padding(12, 8, 0, 0);
        toolbar.Controls.Add(_includeSubfolders);
        left.Controls.Add(toolbar, 0, 0);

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
        _list.SelectedIndexChanged += async (_, _) => await UpdatePreviewAsync();
        left.Controls.Add(_list, 0, 1);

        var right = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(10, 0, 0, 0),
        };
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        _mainSplit.Panel2.Controls.Add(right);

        var previewToolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        var fitButton = CreateButton("符合視窗", (_, _) => _preview.Fit());
        var watermarkButton = CreateButton("檢視浮水印", (_, _) => _preview.ViewWatermark());
        var originalButton = new Button { Text = "按住原圖對照", AutoSize = true };
        originalButton.MouseDown += (_, _) => { _preview.ShowOriginal = true; _preview.RefreshImage(); };
        originalButton.MouseUp += (_, _) => { _preview.ShowOriginal = false; _preview.RefreshImage(); };
        originalButton.MouseLeave += (_, _) => { _preview.ShowOriginal = false; _preview.RefreshImage(); };
        _zoomLabel.Text = "100%";
        _zoomLabel.AutoSize = true;
        _zoomLabel.Margin = new Padding(12, 8, 0, 0);
        _preview.ZoomChanged += (_, scale) => _zoomLabel.Text = $"{scale:P0}";
        previewToolbar.Controls.Add(fitButton);
        previewToolbar.Controls.Add(watermarkButton);
        previewToolbar.Controls.Add(originalButton);
        previewToolbar.Controls.Add(_zoomLabel);
        right.Controls.Add(previewToolbar, 0, 0);

        _preview.Dock = DockStyle.Fill;
        right.Controls.Add(_preview, 0, 1);

        var settings = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 8,
            AutoScroll = true,
            Padding = new Padding(0, 10, 0, 0),
        };
        for (var row = 0; row < 7; row++)
        {
            settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        }
        settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        right.Controls.Add(settings, 0, 2);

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
        AddSetting(settings, 0, "浮水印顏色", _colorPreset);

        var customColors = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _textColorButton.AutoSize = true;
        _shadowColorButton.AutoSize = true;
        _textColorButton.Click += async (_, _) => await ChooseColorAsync(isText: true);
        _shadowColorButton.Click += async (_, _) => await ChooseColorAsync(isText: false);
        customColors.Controls.Add(_textColorButton);
        customColors.Controls.Add(_shadowColorButton);
        _includeShadow.Text = "陰影";
        _includeShadow.Checked = _settings.IncludeShadow;
        _includeShadow.AutoSize = true;
        _includeShadow.Margin = new Padding(12, 8, 0, 0);
        _includeShadow.CheckedChanged += async (_, _) =>
        {
            SaveCurrentSettings();
            await UpdatePreviewAsync();
        };
        customColors.Controls.Add(_includeShadow);
        var outlineLabel = new Label { Text = "外框 %", AutoSize = true, Margin = new Padding(12, 8, 0, 0) };
        _outlineWidth.Minimum = 0;
        _outlineWidth.Maximum = 12;
        _outlineWidth.DecimalPlaces = 1;
        _outlineWidth.Increment = 0.5m;
        _outlineWidth.Value = (decimal)Math.Clamp(_settings.OutlineWidthPercent, 0, 12);
        _outlineWidth.Width = 70;
        _outlineWidth.ValueChanged += async (_, _) =>
        {
            SaveCurrentSettings();
            await UpdatePreviewAsync();
        };
        customColors.Controls.Add(outlineLabel);
        customColors.Controls.Add(_outlineWidth);
        UpdateColorButtons();
        AddSetting(settings, 1, "自訂顏色", customColors);

        _outputFormat.DropDownStyle = ComboBoxStyle.DropDownList;
        _outputFormat.Items.AddRange(["保持原格式", "JPG", "PNG"]);
        _outputFormat.SelectedIndex = (int)_settings.OutputFormat;
        _outputFormat.SelectedIndexChanged += (_, _) => SaveCurrentSettings();
        AddSetting(settings, 2, "輸出格式", _outputFormat);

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
        AddSetting(settings, 3, "輸出位置", _outputLocation);

        _quality.Minimum = 70;
        _quality.Maximum = 100;
        _quality.Value = Math.Clamp(_settings.Quality, 70, 100);
        _quality.ValueChanged += (_, _) => SaveCurrentSettings();
        AddSetting(settings, 4, "品質", _quality);

        _preserveExif.Text = "保留 EXIF";
        _preserveExif.Checked = _settings.PreserveExif;
        _preserveExif.AutoSize = true;
        _preserveExif.CheckedChanged += (_, _) => { _removeGps.Enabled = _preserveExif.Checked; SaveCurrentSettings(); };
        AddSetting(settings, 5, string.Empty, _preserveExif);

        _removeGps.Text = "移除 GPS";
        _removeGps.Checked = _settings.RemoveGps;
        _removeGps.Enabled = _preserveExif.Checked;
        _removeGps.CheckedChanged += (_, _) => SaveCurrentSettings();
        _removeGps.AutoSize = true;
        AddSetting(settings, 6, string.Empty, _removeGps);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = true,
        };
        _processCurrent.Text = "處理目前照片";
        _processCurrent.AutoSize = true;
        _processCurrent.Click += async (_, _) => await ProcessAsync(onlyCurrent: true);
        _processChecked.Text = "處理勾選照片";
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
            foreach (ListViewItem item in _list.Items)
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
        actions.Controls.Add(_processCurrent);
        actions.Controls.Add(_processChecked);
        actions.Controls.Add(_retryFailed);
        actions.Controls.Add(_exportReport);
        settings.Controls.Add(actions, 0, 7);
        settings.SetColumnSpan(actions, 2);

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
        _etaLabel.ForeColor = SystemColors.ControlText;
        _progressBar.Dock = DockStyle.Fill;
        _progressBar.Minimum = 0;
        _progressBar.Maximum = 100;
        _progressBar.Value = 0;
        progressPanel.Controls.Add(_progressBar);
        progressPanel.Controls.Add(_etaLabel);
        progressPanel.Controls.Add(_cancel);
        root.Controls.Add(progressPanel, 0, 1);

        _loadingSettings = false;
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Text = "拖放照片或資料夾到視窗，或使用左上方按鈕加入。";
        root.Controls.Add(_status, 0, 2);
    }

    private static Button CreateButton(string text, EventHandler handler)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += handler;
        return button;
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
        panel.Controls.Add(control, 1, row);
    }

    private async Task AddFilesAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "照片|*.jpg;*.jpeg;*.png;*.webp;*.tif;*.tiff;*.bmp;*.heic;*.heif|所有檔案|*.*",
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            await AddPathsAsync(dialog.FileNames);
        }
    }

    private async Task AddFolderAsync()
    {
        using var dialog = new FolderBrowserDialog { Description = "選擇照片資料夾" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            await AddPathsAsync([dialog.SelectedPath]);
        }
    }

    private async Task AddPathsAsync(IEnumerable<string> paths)
    {
        var files = ExpandPaths(paths).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var existing = _list.Items.Cast<ListViewItem>()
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
                };
                item.SubItems.Add(result.Format.ToString());
                item.SubItems.Add(result.Width > 0 ? $"{result.Width}×{result.Height}" : "-");
                item.SubItems.Add(result.ExifTime?.ToString("yyyy/MM/dd HH:mm:ss") ?? "-");
                item.SubItems.Add(result.TimeSource.ToString());
                item.SubItems.Add(result.Message ?? result.Status.ToString());
                _list.Items.Add(item);
            }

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
                             .OrderBy(file => file, StringComparer.OrdinalIgnoreCase))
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
        var photo = SelectedPhoto;
        if (photo is null || photo.Status == PhotoStatus.Missing)
        {
            ClearPreview();
            return;
        }

        try
        {
            var colors = CurrentColors;
            var isNewPhoto = !string.Equals(_previewPath, photo.Path, StringComparison.OrdinalIgnoreCase);
            var watermarkBytes = await Task.Run(() => _processor.CreatePreview(photo, colors, includeShadow: _includeShadow.Checked, outlineWidthPercent: (double)_outlineWidth.Value));
            var watermarkImage = ImageFromBytes(watermarkBytes);
            Image? originalImage = _previewOriginalImage;
            if (isNewPhoto || originalImage is null)
            {
                var originalBytes = await Task.Run(() => _processor.CreatePreview(photo, colors, showWatermark: false));
                originalImage = ImageFromBytes(originalBytes);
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
        catch (Exception ex)
        {
            _status.Text = $"預覽失敗：{ex.Message}";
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

    private async Task ChooseColorAsync(bool isText)
    {
        var current = isText ? _colors.Text : _colors.Shadow;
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
        _colors = isText ? _colors with { Text = selected } : _colors with { Shadow = selected };
        _loadingSettings = true;
        _colorPreset.SelectedIndex = WatermarkColors.Presets.Count;
        _loadingSettings = false;
        UpdateColorButtons();
        SaveCurrentSettings();
        await UpdatePreviewAsync();
    }

    private void UpdateColorButtons()
    {
        _textColorButton.Text = $"文字 {_colors.Text.ToHex()}";
        _textColorButton.BackColor = Color.FromArgb(_colors.Text.Red, _colors.Text.Green, _colors.Text.Blue);
        _textColorButton.ForeColor = _colors.Text.Red + _colors.Text.Green + _colors.Text.Blue > 420
            ? Color.Black
            : Color.White;
        _shadowColorButton.Text = $"陰影 {_colors.Shadow.ToHex()}";
        _shadowColorButton.BackColor = Color.FromArgb(_colors.Shadow.Red, _colors.Shadow.Green, _colors.Shadow.Blue);
        _shadowColorButton.ForeColor = _colors.Shadow.Red + _colors.Shadow.Green + _colors.Shadow.Blue > 420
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
                ColorPresetIndex = Math.Max(0, _colorPreset.SelectedIndex),
                OutputFormat = (OutputFormat)Math.Max(0, _outputFormat.SelectedIndex),
                OutputLocationMode = (OutputLocationMode)Math.Max(0, _outputLocation.SelectedIndex),
                CustomOutputFolder = _customOutputFolder,
                Quality = (int)_quality.Value,
                PreserveExif = _preserveExif.Checked,
                RemoveGps = _removeGps.Checked,
                IncludeSubfolders = _includeSubfolders.Checked,
                IncludeShadow = _includeShadow.Checked,
                OutlineWidthPercent = (double)_outlineWidth.Value,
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
            OutlineWidthPercent: (double)_outlineWidth.Value);

    private async Task ProcessAsync(bool onlyCurrent)
    {
        var items = onlyCurrent
            ? _list.SelectedItems.Cast<ListViewItem>().Take(1).ToList()
            : _list.CheckedItems.Cast<ListViewItem>().ToList();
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
            var tasks = photos.Select(async entry =>
            {
                var (item, photo) = entry;
                try
                {
                    using var lease = await gate.AcquireAsync(
                        BatchPlanner.EstimateMemoryBytes(photo.Width, photo.Height),
                        cancellationToken);
                    var result = await Task.Run(
                        () => _processor.Process(photo, options, cancellationToken),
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
            FileName = $"PhotoDateMark-report-{DateTime.Now:yyyyMMdd-HHmmss}.csv",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        File.WriteAllText(dialog.FileName, ProcessingReport.ToCsv(_lastReport), new System.Text.UTF8Encoding(true));
        _status.Text = $"報告已匯出：{dialog.FileName}";
    }

    private void RemoveSelected()
    {
        foreach (var item in _list.SelectedItems.Cast<ListViewItem>().ToList())
        {
            _list.Items.Remove(item);
        }
    }

    private void ClearList()
    {
        _list.Items.Clear();
        ClearPreview();
        _status.Text = "清單已清除。";
    }

    private void SetBusy(bool busy, string? status = null, int total = 0)
    {
        _isBusy = busy;
        _mainSplit.Enabled = !busy;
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
