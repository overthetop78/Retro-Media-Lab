using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using RetroMediaLab.App.Contracts.Machine;
using RetroMediaLab.Emulation;
using RetroMediaLab.VideoPresentation.Windows.Interfaces.Rendering.Emulation;

namespace RetroMediaLab.App.Theme.Common;

/// <summary>Presentation endpoints used by the existing video, input and media controllers.
/// Each theme owns its layout; the machine controller owns and releases the presentation.</summary>
internal abstract class EmulationMachinePresentation : UserControl, IDisposable, IMachineVideoView
{
    internal abstract DockPanel Toolbar { get; }
    internal abstract Grid VideoHost { get; }
    internal abstract Border Screen { get; }
    internal abstract Grid DisplayHost { get; }
    internal abstract IReadOnlyDictionary<string, Ellipse> DeviceLeds { get; }
    internal abstract void AttachCommands(MachineCommandPresentation commands);

    internal abstract void SetVideoView(FrameworkElement view);
    internal abstract FrameworkElement? DetachVideoView();
    internal abstract void SetShaderLoading(bool isLoading);
    FrameworkElement IMachineVideoView.VideoHost => VideoHost;
    FrameworkElement IMachineVideoView.Screen => Screen;
    FrameworkElement IMachineVideoView.DisplayHost => DisplayHost;
    void IMachineVideoView.SetVideoView(FrameworkElement view) => SetVideoView(view);
    FrameworkElement? IMachineVideoView.DetachVideoView() => DetachVideoView();
    void IMachineVideoView.SetShaderLoading(bool isLoading) => SetShaderLoading(isLoading);
    internal abstract void SetDevices(IEnumerable<MachineViewDevice> devices, Action<Exception> showError, Action restoreFocus);
    internal abstract void SetDeviceStatus(string key, string status);
    internal abstract void SetTapeTransport(string key, EmulationTapeState state,
        EmulationTapeCommand? activeOperation, IReadOnlySet<EmulationTapeCommand> supportedCommands, bool powered);

    public abstract void Dispose();
}
