using System.Windows;

namespace RetroMediaLab.VideoPresentation.Windows.Presenters.Emulation.Machine;

internal static class PeripheralScreenLayout
{
    private const double Padding = 4;
    private const double PreferredWidth = 96;
    internal const double PreferredSideMargin = PreferredWidth + 2 * Padding;
    internal const double MinimumSideMargin = 24;
    internal const double MinimumVerticalMargin = 20;

    internal static Rect Place(Size host, Size image, int port, int index, int count, double aspect)
    {
        if (host.IsEmpty || image.IsEmpty || image.Width <= 0 || image.Height <= 0 || count <= 0)
            return Rect.Empty;

        bool left = (port & 1) == 0;
        bool top = port >= 2;
        double side = (host.Width - image.Width) / 2;
        double band = (host.Height - image.Height) / 2;
        double sideWidth = Math.Min(side - 2 * Padding, ((host.Height / 2 - Padding) / count - Padding) * aspect);
        double bandWidth = Math.Min((band - 2 * Padding) * aspect, (host.Width / 2 - Padding) / count - Padding);
        double width = Math.Min(PreferredWidth, Math.Max(sideWidth, bandWidth));
        if (width < 16)
            return Rect.Empty;

        double height = width / aspect;
        bool verticalStack = sideWidth >= bandWidth;
        double x = Padding + (verticalStack ? 0 : index * (width + Padding));
        double y = Padding + (verticalStack ? index * (height + Padding) : 0);
        return new Rect(left ? x : host.Width - x - width, top ? y : host.Height - y - height, width, height);
    }
}
