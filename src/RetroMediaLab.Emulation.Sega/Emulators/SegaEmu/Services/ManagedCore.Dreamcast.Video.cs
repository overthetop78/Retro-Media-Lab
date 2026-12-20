using RetroMediaLab.Emulation.Interfaces;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private DreamcastVideoOutput? _dreamcastVideo;
    private D3D11Presenter? _d3d11FramePresenter;
    private SharedPresenter<OpenGlVideoFrame>? _openGlFramePresenter;
    private SharedPresenter<VulkanVideoFrame>? _vulkanFramePresenter;
    private BorrowedPresenter? _borrowedFramePresenter;
    private BorrowedPresenter? _readbackPresenter;
    private sealed record SharedPresenter<TFrame>(Func<TFrame, bool> Present, Func<bool>? Available);
    private sealed record D3D11Presenter(Func<D3D11VideoFrame, bool> Present, Func<bool>? Available, bool KeyedTransfer);
    private sealed record BorrowedPresenter(BorrowedVideoFramePresenter Present, Func<bool>? Available,
        Func<bool>? AllowDeferred);

    internal void SetD3D11FramePresenter(Func<D3D11VideoFrame, bool>? presenter, Func<bool>? available = null,
        bool keyedTransfer = false) =>
        Volatile.Write(ref _d3d11FramePresenter, presenter is null ? null : new(presenter, available, keyedTransfer));

    internal void SetOpenGlFramePresenter(Func<OpenGlVideoFrame, bool>? presenter, Func<bool>? available) =>
        Volatile.Write(ref _openGlFramePresenter, presenter is null ? null : new(presenter, available));

    internal void SetVulkanFramePresenter(Func<VulkanVideoFrame, bool>? presenter, Func<bool>? available) =>
        Volatile.Write(ref _vulkanFramePresenter, presenter is null ? null : new(presenter, available));

    internal void SetBorrowedFramePresenter(BorrowedVideoFramePresenter? presenter, Func<bool>? available = null,
        Func<bool>? allowDeferred = null) =>
        Volatile.Write(ref _borrowedFramePresenter, presenter is null ? null : new(presenter, available, allowDeferred));

    private void InitializeDreamcastVideo()
    {
        _dreamcastVideo = new DreamcastVideoOutput(_dreamcast!.Holly);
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
        var borrowed = Volatile.Read(ref _borrowedFramePresenter);
        if (!ReferenceEquals(borrowed, _readbackPresenter))
        {
            _dreamcastVideo?.InvalidateFrameReadbacks();
            _readbackPresenter = borrowed;
        }
        var presenter = Volatile.Read(ref _d3d11FramePresenter);
        if (presenter is not null && presenter.Available?.Invoke() != false
            && _dreamcastVideo?.TryPresentD3D11(_sequence, _timestamp, presenter.Present, presenter.KeyedTransfer) == true)
        {
            _dreamcastVideo.InvalidateFrameReadbacks();
            LatestVideoFrame = null;
            return;
        }

        var openGl = Volatile.Read(ref _openGlFramePresenter);
        if (openGl is not null && openGl.Available?.Invoke() != false
            && _dreamcastVideo?.TryPresentOpenGl(_sequence, _timestamp, openGl.Present) == true)
        {
            _dreamcastVideo.InvalidateFrameReadbacks();
            LatestVideoFrame = null;
            return;
        }

        var vulkan = Volatile.Read(ref _vulkanFramePresenter);
        if (vulkan is not null && vulkan.Available?.Invoke() != false
            && _dreamcastVideo?.TryPresentVulkan(_sequence, _timestamp, vulkan.Present) == true)
        {
            _dreamcastVideo.InvalidateFrameReadbacks();
            LatestVideoFrame = null;
            return;
        }

        if (borrowed is not null && borrowed.Available?.Invoke() != false && _dreamcastVideo is { } output)
        {
            bool accepted = output.TryPresentBorrowed(_sequence, _timestamp, borrowed.Present, out var fallback,
                borrowed.AllowDeferred?.Invoke() == true);
            if (accepted) LatestVideoFrame = null;
            else if (fallback is not null) LatestVideoFrame = fallback;
            return;
        }

        _dreamcastVideo?.InvalidateFrameReadbacks();
        if (_dreamcastVideo?.Capture(_sequence, _timestamp) is { } frame)
            LatestVideoFrame = frame;
    }
}
