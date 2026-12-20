using RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Constants;

namespace RetroMediaLab.Chips.Custom.Acorn.Electron.ULA.Services;

public sealed partial class ElectronUla
{
    public const int VideoWidth = ElectronVideoConstants.Width;
    public const int VideoHeight = ElectronVideoConstants.Height;
    public const int VideoPixelBytes = ElectronVideoConstants.PixelBytes;
    public const double VideoFrameRate = ElectronVideoConstants.FramesPerSecond;
    public const float VideoAspectRatio = ElectronVideoConstants.AspectRatio;

    public long VideoFrame => _video.Frame;
    public byte[] CompletedVideoFrame => _video.CompletedFrame;
    public void ResetVideo() => _video.Reset();
}
