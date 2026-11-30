using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private DreamcastVideoOutput? _dreamcastVideo;
    private D3D11Presenter? _d3d11FramePresenter;
    private sealed record D3D11Presenter(Func<D3D11VideoFrame, bool> Present, Func<bool>? Available);

    internal void SetD3D11FramePresenter(Func<D3D11VideoFrame, bool>? presenter, Func<bool>? available = null) =>
        Volatile.Write(ref _d3d11FramePresenter, presenter is null ? null : new(presenter, available));

    private void InitializeDreamcastVideo()
    {
        _dreamcastVideo = new DreamcastVideoOutput();
        if (!Enum.TryParse(GetOption(OptionConstants.DreamcastRenderer), out PvrFrameBackend renderer)
            || !Enum.IsDefined(renderer))
            renderer = PvrFrameBackend.Direct3D11;
        if (GetOption(OptionConstants.DreamcastOit) == EmulationSettingConstants.Enabled)
            renderer = renderer switch
            {
                PvrFrameBackend.Direct3D11 => PvrFrameBackend.Direct3D11Oit,
                PvrFrameBackend.OpenGl => PvrFrameBackend.OpenGlOit,
                PvrFrameBackend.Vulkan => PvrFrameBackend.VulkanOit,
                _ => renderer
            };
        else if (_configuration?.Options?.GetValueOrDefault(OptionConstants.DreamcastOitKey) == EmulationSettingConstants.Disabled)
            renderer = renderer switch
            {
                PvrFrameBackend.Direct3D11Oit => PvrFrameBackend.Direct3D11,
                PvrFrameBackend.OpenGlOit => PvrFrameBackend.OpenGl,
                PvrFrameBackend.VulkanOit => PvrFrameBackend.Vulkan,
                _ => renderer
            };
        _dreamcastVideo.Initialize(renderer);
    }

    private void PublishDreamcastVideo()
    {
        var presenter = Volatile.Read(ref _d3d11FramePresenter);
        if (presenter is not null && presenter.Available?.Invoke() != false
            && _dreamcastVideo?.TryPresentD3D11(_sequence, _timestamp, presenter.Present) == true)
        {
            LatestVideoFrame = null;
            return;
        }

        if (_dreamcastVideo?.Capture(_sequence, _timestamp) is { } frame)
            LatestVideoFrame = frame;
    }
}
