using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    public void Serialize(BinaryWriter writer)
    {
        if (_device is null) return;
        _gaps.Serialize(writer);
        _device.Serialize(writer);
    }

    public void Deserialize(BinaryReader reader, int version)
    {
        if (_device is null) return;
        _gaps.Deserialize(reader);
        if (_device.Deserialize(reader, version)) _host.Transport?.Start();
    }

    public uint ReadMem(uint address, uint size) => _gaps.ReadMem(address, size);
    public void WriteMem(uint address, uint data, uint size) => _gaps.WriteMem(address, data, size);
    public void ReadDma(ulong address, Span<byte> destination) => _gaps.ReadDma(address, destination);
    public void WriteDma(ulong address, ReadOnlySpan<byte> source) => _gaps.WriteDma(address, source);

}
