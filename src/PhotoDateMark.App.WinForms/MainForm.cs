using PhotoDateMark.Core;
using PhotoDateMark.Imaging.Magick;

namespace PhotoDateMark.App.WinForms;

public sealed class MainForm : Form
{
    private readonly PhotoScanner _scanner = new();
    private readonly MagickImageProcessor _processor = new();
    private readonly ListView _list = new();
    private readonly PictureBox _preview = new();
    private readonly Label _status = new();
    private readonly ComboBox _colorPreset = new();
    private readonly ComboBox _outputFormat = new();
    private readonly ComboBox _outputLocation = new();
    private readonly NumericUpDown _quality = new();
    private readonly CheckBox _preserveExif = new();
    private readonly CheckBox _removeGps = new();
    private readonly CheckBox _includeSubfolders = new();
    private readonly Button _processCurrent = new();
    private readonly Button _processChecked = new();
    private readonly Button _cancel = new();
    private CancellationTokenSource? _processingCancellation;
    private string? _customOutputFolder;

    public MainForm(IEnumerable<string>? initialPaths = null)
    {
        Text = "PhotoDateMark－照片日期時間浮水印（Prototype）";
        Width = 1280;
        Height = 800;
        MinimumSize = new Size(1100, 700);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;
        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;

        BuildLayout();

        if (initialPaths is not null)
        {
            _ = AddPathsAsync(initialPaths);
        }
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(10),
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        Controls.Add(root);

        var left = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
        };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(left, 0, 0);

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
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(10, 0, 0, 0),
        };
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 68));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
        root.Controls.Add(right, 1, 0);

        _preview.Dock = DockStyle.Fill;
        _preview.SizeMode = PictureBoxSizeMode.Zoom;
        _preview.BorderStyle = BorderStyle.FixedSingle;
        _preview.BackColor = Color.FromArgb(32, 32, 32);
        right.Controls.Add(_preview, 0, 0);

        var settings = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 7,
            Padding = new Padding(0, 10, 0, 0),
        };
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        right.Controls.Add(settings, 0, 1);

        _colorPreset.DropDownStyle = ComboBoxStyle.DropDownList;
        _colorPreset.Items.AddRange(WatermarkColors.Presets.Select(preset => preset.Name).ToArray());
        _colorPreset.SelectedIndex = 0;
        _colorPreset.SelectedIndexChanged += async (_, _) => await UpdatePreviewAsync();
        AddSetting(settings, 0, "浮水印顏色", _colorPreset);

        _outputFormat.DropDownStyle = ComboBoxStyle.DropDownList;
        _outputFormat.Items.AddRange(["保持原格式", "JPG", "PNG"]);
        _outputFormat.SelectedIndex = 0;
        AddSetting(settings, 1, "輸出格式", _outputFormat);

        _outputLocation.DropDownStyle = ComboBoxStyle.DropDownList;
        _outputLocation.Items.AddRange(["原資料夾", "timestamped 子資料夾", "自選資料夾"]);
        _outputLocation.SelectedIndex = 0;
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
        };
        AddSetting(settings, 2, "輸出位置", _outputLocation);

        _quality.Minimum = 70;
        _quality.Maximum = 100;
        _quality.Value = 95;
        AddSetting(settings, 3, "品質", _quality);

        _preserveExif.Text = "保留 EXIF";
        _preserveExif.Checked = true;
        _preserveExif.AutoSize = true;
        _preserveExif.CheckedChanged += (_, _) => _removeGps.Enabled = _preserveExif.Checked;
        AddSetting(settings, 4, string.Empty, _preserveExif);

        _removeGps.Text = "移除 GPS";
        _removeGps.Checked = true;
        _removeGps.AutoSize = true;
        AddSetting(settings, 5, string.Empty, _removeGps);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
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
        actions.Controls.Add(_processCurrent);
        actions.Controls.Add(_processChecked);
        actions.Controls.Add(_cancel);
        settings.Controls.Add(actions, 0, 6);
        settings.SetColumnSpan(actions, 2);

        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Text = "拖放照片或資料夾到視窗，或使用左上方按鈕加入。";
        root.Controls.Add(_status, 0, 1);
        root.SetColumnSpan(_status, 2);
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

        SetBusy(true, $"正在掃描 {files.Count} 張照片…");
        try
        {
            var results = await Task.Run(() => files.Select(_scanner.Scan).ToList());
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
            _preview.Image?.Dispose();
            _preview.Image = null;
            return;
        }

        try
        {
            var colors = CurrentColors;
            var bytes = await Task.Run(() => _processor.CreatePreview(photo, colors));
            using var stream = new MemoryStream(bytes);
            var image = Image.FromStream(stream);
            var old = _preview.Image;
            _preview.Image = image;
            old?.Dispose();
            _status.Text = $"{photo.FileName}：{photo.Message ?? photo.Status.ToString()}";
        }
        catch (Exception ex)
        {
            _status.Text = $"預覽失敗：{ex.Message}";
        }
    }

    private WatermarkColors CurrentColors =>
        WatermarkColors.Presets[Math.Max(0, _colorPreset.SelectedIndex)].Colors;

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
            _removeGps.Checked);

    private async Task ProcessAsync(bool onlyCurrent)
    {
        var items = onlyCurrent
            ? _list.SelectedItems.Cast<ListViewItem>().Take(1).ToList()
            : _list.CheckedItems.Cast<ListViewItem>().ToList();
        var photos = items
            .Select(item => (Item: item, Photo: (PhotoScanResult)item.Tag!))
            .Where(entry => entry.Photo.CanProcess)
            .ToList();

        if (photos.Count == 0)
        {
            MessageBox.Show(this, "沒有可處理的照片。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _processingCancellation = new CancellationTokenSource();
        SetBusy(true, $"正在處理 {photos.Count} 張照片…");
        var success = 0;
        var failed = 0;

        try
        {
            var options = CurrentOptions;
            foreach (var (item, photo) in photos)
            {
                if (_processingCancellation.IsCancellationRequested)
                {
                    break;
                }

                var result = await Task.Run(
                    () => _processor.Process(photo, options, _processingCancellation.Token));
                item.SubItems[5].Text = result.Message;
                if (result.Success)
                {
                    success++;
                    item.Checked = false;
                    item.Tag = photo with { Status = PhotoStatus.Completed, Message = result.OutputPath };
                }
                else
                {
                    failed++;
                }

                _status.Text = $"處理中：成功 {success}，失敗 {failed}，共 {photos.Count}。";
            }

            _status.Text = _processingCancellation.IsCancellationRequested
                ? $"已取消：成功 {success}，失敗 {failed}。"
                : $"處理完成：成功 {success}，失敗 {failed}。";
        }
        finally
        {
            _processingCancellation.Dispose();
            _processingCancellation = null;
            SetBusy(false);
        }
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
        _preview.Image?.Dispose();
        _preview.Image = null;
        _status.Text = "清單已清除。";
    }

    private void SetBusy(bool busy, string? status = null)
    {
        _processCurrent.Enabled = !busy;
        _processChecked.Enabled = !busy;
        _cancel.Enabled = busy && _processingCancellation is not null;
        if (status is not null)
        {
            _status.Text = status;
        }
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
