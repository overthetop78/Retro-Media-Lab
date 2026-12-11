namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public interface ILc8951Bus
{
    int CurrentCycle { get; }
    /// <summary>Number of CurrentCycle ticks per second.</summary>
    int ClockFrequency { get; }
    void RequestInterrupt();
    void ResetHostInterface();
    void StartTransfer(bool restarted);
    void CompleteTransfer(int cycle, bool dma);
    void ReadSector(Span<byte> destination, Span<byte> subheader);
    bool ReadRawSector(Memory<byte> destination);
    byte CaptureTransfer(Action<uint>? active, Action<uint>? suspended);
    void RestoreTransfer(byte index, out Action<uint>? active, out Action<uint>? suspended);
}
