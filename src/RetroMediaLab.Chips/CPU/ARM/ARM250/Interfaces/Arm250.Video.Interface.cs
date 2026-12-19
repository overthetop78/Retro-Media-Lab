
namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Interfaces;
/// <summary>Accès matériel au bloc, emprunté à son composant propriétaire ; aucune instance ni liaison inter-puces possédée.</summary>
public interface IArm250Video
{
    uint Control { get; }

    int BitsPerPixel { get; }

    bool VideoDmaRequest { get; }

    bool CursorDmaRequest { get; }

    bool SoundDmaRequest { get; }

    bool Flyback { get; }

    bool HighResolutionMonochrome { get; set; }

    Action<bool>? FlybackChanged { get; set; }

    Action? VideoFrameStarted { get; set; }

    Action? CursorFrameStarted { get; set; }

    long Frame { get; }

    int Raster { get; }

    int HorizontalPixel { get; }

    int? FrameMasterClocks { get; }

    double? FramesPerSecond { get; }

    void Reset();
    void Write(uint value);
    void SupplyVideoBurst(ReadOnlySpan<uint> words);
    void SupplyCursorBurst(ReadOnlySpan<uint> words);
    void SupplySoundBurst(ReadOnlySpan<uint> words);
    void AdvanceMasterClocks(int clocks);
    (short Left, short Right) TakeAudioSample();
    byte[] CompletedFrame { get; }

    int Width { get; }

    int Height { get; }
    byte[] SaveContext();
    bool CanLoadContext(ReadOnlySpan<byte> state);
    void LoadContext(ReadOnlySpan<byte> state);
}
