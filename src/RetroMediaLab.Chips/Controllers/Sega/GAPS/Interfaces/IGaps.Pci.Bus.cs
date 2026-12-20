namespace RetroMediaLab.Chips.Controllers.Sega.GAPS;

public interface IGapsPciBus
{
    ReadOnlySpan<byte> PciConfiguration { get; }
    void WritePciConfiguration(uint address, uint value, uint size);
    ulong ReadPort(ulong address, uint size);
    void WritePort(ulong address, ulong value, uint size);
}
