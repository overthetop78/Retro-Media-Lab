using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.VideoPresentation.Windows.Presenters.Emulation.Machine;

internal sealed class PeripheralScreenOverlay : IDisposable
{
    private readonly Canvas _canvas = new() { IsHitTestVisible = false };
    private readonly Popup _popup;
    private IReadOnlyList<EmulationPeripheralScreen>? _screens;
    private FrameworkElement? _host;
    private Size _hostSize;
    private Size _imageSize;

    public PeripheralScreenOverlay()
    {
        _popup = new Popup
        {
            Placement = PlacementMode.Relative,
            AllowsTransparency = true,
            Focusable = false,
            IsHitTestVisible = false,
            Child = _canvas
        };
    }

    public void Update(FrameworkElement host, Size imageSize, IReadOnlyList<EmulationPeripheralScreen> screens)
    {
        var hostSize = new Size(host.ActualWidth, host.ActualHeight);
        if (ReferenceEquals(_host, host) && _hostSize == hostSize && _imageSize == imageSize
            && (ReferenceEquals(_screens, screens) || _screens?.Count == 0 && screens.Count == 0))
            return;

        if (!ReferenceEquals(_host, host))
        {
            _popup.IsOpen = false;
            _popup.PlacementTarget = host;
            _host = host;
        }
        _hostSize = hostSize;
        _imageSize = imageSize;
        _screens = screens;
        _canvas.Width = hostSize.Width;
        _canvas.Height = hostSize.Height;
        _canvas.Children.Clear();
        foreach (var port in screens.Where(screen => screen.Port is >= 0 and < 4
            && screen.Width > 0 && screen.Height > 0 && screen.GrayscalePixels.Length == (long)screen.Width * screen.Height)
            .GroupBy(screen => screen.Port))
        {
            var ordered = port.OrderBy(screen => screen.Slot).ToArray();
            for (int index = 0; index < ordered.Length; index++)
            {
                var screen = ordered[index];
                Rect bounds = PeripheralScreenLayout.Place(hostSize, imageSize, port.Key, index, ordered.Length, (double)screen.Width / screen.Height);
                if (bounds.IsEmpty)
                    continue;
                var bitmap = BitmapSource.Create(screen.Width, screen.Height, 96, 96, PixelFormats.Gray8, null,
                    screen.GrayscalePixels.ToArray(), screen.Width);
                var image = new Image { Source = bitmap, Width = bounds.Width, Height = bounds.Height };
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
                Canvas.SetLeft(image, bounds.X);
                Canvas.SetTop(image, bounds.Y);
                _canvas.Children.Add(image);
            }
        }
        _popup.IsOpen = _canvas.Children.Count != 0;
    }

    public void Hide()
    {
        _popup.IsOpen = false;
        _screens = null;
        _canvas.Children.Clear();
    }

    public void Dispose()
    {
        try { Hide(); }
        finally
        {
            _popup.Child = null;
            _popup.PlacementTarget = null;
            _host = null;
        }
    }
}
