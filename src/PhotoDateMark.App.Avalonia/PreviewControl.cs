using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using PhotoDateMark.Core;

namespace PhotoDateMark.App.Avalonia;

/// <summary>
/// Preview surface with checkerboard transparency background, mouse-wheel zoom
/// centered on the cursor, drag pan, and double-click fit/100% toggle.
/// Viewport math is shared with WinForms via <see cref="PreviewViewport"/>.
/// </summary>
public sealed class PreviewControl : Control
{
    private Bitmap? _bitmap;
    private PreviewViewport? _viewport;
    private bool _isFit = true;
    private bool _dragging;
    private Point _lastDragPoint;

    public event Action<double>? ZoomChanged;

    public Bitmap? Source
    {
        get => _bitmap;
        set
        {
            _bitmap = value;
            _viewport = value is null
                ? null
                : new PreviewViewport(
                    Math.Max(1, Bounds.Width), Math.Max(1, Bounds.Height),
                    value.PixelSize.Width, value.PixelSize.Height);
            _isFit = true;
            InvalidateVisual();
            RaiseZoomChanged();
        }
    }

    public double Zoom => _viewport?.Scale ?? 1.0;

    public void Fit()
    {
        _viewport?.Fit();
        _isFit = true;
        InvalidateVisual();
        RaiseZoomChanged();
    }

    public void ZoomBy(double factor)
    {
        if (_viewport is null) return;
        _viewport.ZoomAt(Bounds.Width / 2, Bounds.Height / 2, factor);
        _isFit = false;
        InvalidateVisual();
        RaiseZoomChanged();
    }

    public void ActualSize()
    {
        if (_viewport is null) return;
        _viewport.SetScale(1.0);
        _isFit = false;
        InvalidateVisual();
        RaiseZoomChanged();
    }

    public void ViewWatermark()
    {
        if (_viewport is null) return;
        _viewport.ViewWatermark();
        _isFit = false;
        InvalidateVisual();
        RaiseZoomChanged();
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (_viewport is not null && e.NewSize.Width > 0 && e.NewSize.Height > 0)
        {
            _viewport.Resize(e.NewSize.Width, e.NewSize.Height, _isFit);
            InvalidateVisual();
            RaiseZoomChanged();
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (_viewport is null) return;
        var factor = e.Delta.Y > 0 ? 1.15 : 1 / 1.15;
        var point = e.GetPosition(this);
        _viewport.ZoomAt(point.X, point.Y, factor);
        _isFit = false;
        InvalidateVisual();
        RaiseZoomChanged();
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_viewport is null) return;
        if (e.ClickCount == 2)
        {
            var point = e.GetPosition(this);
            _viewport.ToggleFitAndActualSize(point.X, point.Y);
            _isFit = Math.Abs(_viewport.Scale - _viewport.FitScale) < 0.001;
            InvalidateVisual();
            RaiseZoomChanged();
            e.Handled = true;
            return;
        }
        _dragging = true;
        _lastDragPoint = e.GetPosition(this);
        e.Pointer.Capture(this);
        Cursor = new Cursor(StandardCursorType.Hand);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging || _viewport is null) return;
        var point = e.GetPosition(this);
        _viewport.Pan(point.X - _lastDragPoint.X, point.Y - _lastDragPoint.Y);
        _lastDragPoint = point;
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = false;
        e.Pointer.Capture(null);
        Cursor = Cursor.Default;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        DrawCheckerboard(context);
        if (_bitmap is null || _viewport is null) return;
        var dest = new Rect(
            _viewport.OffsetX, _viewport.OffsetY,
            _viewport.ImageWidth * _viewport.Scale,
            _viewport.ImageHeight * _viewport.Scale);
        context.DrawImage(_bitmap, new Rect(_bitmap.Size), dest);
    }

    private void DrawCheckerboard(DrawingContext context)
    {
        const double cell = 12;
        var light = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC));
        var dark = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));
        context.FillRectangle(light, new Rect(Bounds.Size));
        for (var y = 0; y * cell < Bounds.Height; y++)
        {
            for (var x = 0; x * cell < Bounds.Width; x++)
            {
                if ((x + y) % 2 == 1)
                {
                    context.FillRectangle(dark, new Rect(x * cell, y * cell, cell, cell));
                }
            }
        }
    }

    private void RaiseZoomChanged() => ZoomChanged?.Invoke(Zoom);
}
