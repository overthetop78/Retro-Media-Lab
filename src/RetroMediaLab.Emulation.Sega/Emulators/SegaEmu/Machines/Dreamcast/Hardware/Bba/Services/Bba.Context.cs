using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    public void Serialize(BinaryWriter writer)
    {
        if (_device is null) return;
        _gaps.Serialize(writer);
        _device.Serialize(writer);
        lock (RxLock)
        {
            writer.Write(_rxCount);
            for (int i = 0; i < _rxCount; i++)
            {
                int slot = (_rxHead + i) % RxQueueMax;
                int length = _rxLengths[slot];
                writer.Write(length);
                writer.Write(_rxBuffers[slot]!, 0, length);
            }
            _host.Serialize(writer, _rxSchedulerId);
        }
    }

    public void Deserialize(BinaryReader reader, int version)
    {
        if (_device is null) return;
        _gaps.Deserialize(reader);
        bool receiveEnabled = _device.Deserialize(reader, version);
        ClearReceive();
        if (version >= (int)DreamcastStateVersion.V63)
        {
            int count = reader.ReadInt32();
            if ((uint)count > RxQueueMax)
                throw new InvalidDataException("Invalid BBA receive queue count.");
            lock (RxLock)
            {
                for (int i = 0; i < count; i++)
                {
                    int length = reader.ReadInt32();
                    if (length < 6 || length > MaxEthernetFrameSize)
                        throw new InvalidDataException("Invalid BBA frame length.");
                    byte[] buffer = _rxBuffers[i] ??= new byte[MaxEthernetFrameSize];
                    reader.BaseStream.ReadExactly(buffer.AsSpan(0, length));
                    _rxLengths[i] = length;
                }
                _rxCount = count;
                Volatile.Write(ref _rxPending, count != 0);
                _host.Deserialize(reader, _rxSchedulerId);
            }
        }
        if (receiveEnabled) _host.Transport?.Start();
    }

    public uint ReadMem(uint address, uint size) => _gaps.ReadMem(address, size);
    public void WriteMem(uint address, uint data, uint size) => _gaps.WriteMem(address, data, size);
    public void ReadDma(ulong address, Span<byte> destination) => _gaps.ReadDma(address, destination);
    public void WriteDma(ulong address, ReadOnlySpan<byte> source) => _gaps.WriteDma(address, source);

}
