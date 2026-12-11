namespace RetroMediaLab.Chips.Controllers.Sega.Holly;

public interface IHollyG1Device
{
    void Initialize();
    void Reset(bool hard);
    void Terminate();
    uint ReadRegister(uint address, uint size);
    void WriteRegister(uint address, uint data, uint size);
    bool HasPendingSectors { get; }
    uint BufferedDmaBytes { get; }
    uint CurrentReadFad { get; }
    ReadOnlySpan<byte> ReadDma(uint maximumBytes);
    void CompleteDma();
}
