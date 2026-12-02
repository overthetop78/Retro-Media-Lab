using System.Windows;
using System.Windows.Threading;

namespace RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;

internal interface IMachineVideoView
{
    FrameworkElement VideoHost { get; }
    FrameworkElement Screen { get; }
    FrameworkElement DisplayHost { get; }
    Dispatcher Dispatcher { get; }

    void SetVideoView(FrameworkElement view);
    FrameworkElement? DetachVideoView();
    void SetShaderLoading(bool isLoading);
}
