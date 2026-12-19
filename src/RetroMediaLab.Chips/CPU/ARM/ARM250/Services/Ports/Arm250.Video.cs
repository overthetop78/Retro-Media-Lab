using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Port = RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces.IArm250Video;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    uint Port.Control => _video.Control;
    int Port.BitsPerPixel => _video.BitsPerPixel;
    bool Port.VideoDmaRequest => _video.VideoDmaRequest;
    bool Port.CursorDmaRequest => _video.CursorDmaRequest;
    bool Port.SoundDmaRequest => _video.SoundDmaRequest;
    bool Port.Flyback => _video.Flyback;
    bool Port.HighResolutionMonochrome { get => _video.HighResolutionMonochrome; set => _video.HighResolutionMonochrome = value; }
    Action<bool>? Port.FlybackChanged { get => _video.FlybackChanged; set => _video.FlybackChanged = value; }
    Action? Port.VideoFrameStarted { get => _video.VideoFrameStarted; set => _video.VideoFrameStarted = value; }
    Action? Port.CursorFrameStarted { get => _video.CursorFrameStarted; set => _video.CursorFrameStarted = value; }
    long Port.Frame => _video.Frame;
    int Port.Raster => _video.Raster;
    int Port.HorizontalPixel => _video.HorizontalPixel;
    int? Port.FrameMasterClocks => _video.FrameMasterClocks;
    double? Port.FramesPerSecond => _video.FramesPerSecond;
    void Port.Reset() => _video.Reset();
    void Port.Write(uint value) => _video.Write(value);
    void Port.SupplyVideoBurst(ReadOnlySpan<uint> words) => _video.SupplyVideoBurst(words);
    void Port.SupplyCursorBurst(ReadOnlySpan<uint> words) => _video.SupplyCursorBurst(words);
    void Port.SupplySoundBurst(ReadOnlySpan<uint> words) => _video.SupplySoundBurst(words);
    void Port.AdvanceMasterClocks(int clocks) => _video.AdvanceMasterClocks(clocks);
    (short Left, short Right) Port.TakeAudioSample() => _video.TakeAudioSample();
    byte[] Port.CompletedFrame => _video.CompletedFrame;
    int Port.Width => _video.Width;
    int Port.Height => _video.Height;
    byte[] Port.SaveContext() => _video.SaveContext();
    bool Port.CanLoadContext(ReadOnlySpan<byte> state) => _video.CanLoadContext(state);
    void Port.LoadContext(ReadOnlySpan<byte> state) => _video.LoadContext(state);
}
