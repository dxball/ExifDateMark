using System.ComponentModel;
using System.Drawing.Drawing2D;
using PhotoDateMark.Core;

namespace PhotoDateMark.App.WinForms;

internal sealed class PreviewControl : Panel
{
    private Image? _watermarkImage;
    private Image? _originalImage;
    private PreviewViewport? _viewport;
    private Point _lastMouse;
    private bool _dragging;
    private bool _fitMode = true;

    public PreviewControl()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(32, 32, 32);
        BorderStyle = BorderStyle.FixedSingle;
        TabStop = true;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowOriginal { get; set; }
    public event EventHandler<double>? ZoomChanged;

    public void SetImages(Image? watermarkImage, Image? originalImage, bool resetView)
    {
        _watermarkImage = watermarkImage;
        _originalImage = originalImage;
        var image = watermarkImage ?? originalImage;
        if (image is null)
        {
            _viewport = null;
        }
        else if (resetView || _viewport is null ||
                 _viewport.ImageWidth != image.Width || _viewport.ImageHeight != image.Height)
        {
            _viewport = new PreviewViewport(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height), image.Width, image.Height);
            _fitMode = true;
            NotifyZoom();
        }

        Invalidate();
    }

    public void Fit()
    {
        _viewport?.Fit();
        _fitMode = true;
        NotifyZoom();
        Invalidate();
    }

    public void ViewWatermark()
    {
        _viewport?.ViewWatermark();
        _fitMode = false;
        NotifyZoom();
        Invalidate();
    }

    public void RefreshImage() => Invalidate();

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _viewport?.Resize(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height), _fitMode);
        NotifyZoom();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        DrawCheckerboard(e.Graphics);
        var image = ShowOriginal ? _originalImage ?? _watermarkImage : _watermarkImage ?? _originalImage;
        if (image is null || _viewport is null)
        {
            TextRenderer.DrawText(
                e.Graphics,
                "選擇照片後在這裡預覽",
                Font,
                ClientRectangle,
                Color.LightGray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var destination = new RectangleF(
            (float)_viewport.OffsetX,
            (float)_viewport.OffsetY,
            (float)(image.Width * _viewport.Scale),
            (float)(image.Height * _viewport.Scale));
        e.Graphics.DrawImage(image, destination);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_viewport is null)
        {
            return;
        }

        Focus();
        _viewport.ZoomAt(e.X, e.Y, e.Delta > 0 ? 1.15 : 1 / 1.15);
        _fitMode = Math.Abs(_viewport.Scale - _viewport.FitScale) < 0.001;
        NotifyZoom();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            _lastMouse = e.Location;
            Cursor = Cursors.SizeAll;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging || _viewport is null)
        {
            return;
        }

        _viewport.Pan(e.X - _lastMouse.X, e.Y - _lastMouse.Y);
        _lastMouse = e.Location;
        _fitMode = false;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
        Cursor = Cursors.Default;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (_viewport is null)
        {
            return;
        }

        _viewport.ToggleFitAndActualSize(e.X, e.Y);
        _fitMode = Math.Abs(_viewport.Scale - _viewport.FitScale) < 0.001;
        NotifyZoom();
        Invalidate();
    }

    private void NotifyZoom()
    {
        if (_viewport is not null)
        {
            ZoomChanged?.Invoke(this, _viewport.Scale);
        }
    }

    private void DrawCheckerboard(Graphics graphics)
    {
        const int size = 16;
        using var light = new SolidBrush(Color.FromArgb(58, 58, 58));
        using var dark = new SolidBrush(Color.FromArgb(42, 42, 42));
        for (var y = 0; y < ClientSize.Height; y += size)
        {
            for (var x = 0; x < ClientSize.Width; x += size)
            {
                graphics.FillRectangle(((x / size + y / size) % 2 == 0) ? light : dark, x, y, size, size);
            }
        }
    }
}
