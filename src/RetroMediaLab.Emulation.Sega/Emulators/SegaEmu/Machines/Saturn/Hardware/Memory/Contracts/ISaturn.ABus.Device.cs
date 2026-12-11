namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Saturn.Hardware.Memory;

public interface ISaturnABusDevice
{
    void RapidCopyT2(Span<byte> destination, uint count);
    ushort ReadWord(uint address);
    uint ReadLong(uint address);
    void WriteWord(uint address, ushort value);
    void WriteLong(uint address, uint value);
}
