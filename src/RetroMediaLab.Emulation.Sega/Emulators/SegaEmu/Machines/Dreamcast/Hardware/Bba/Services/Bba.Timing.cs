using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private int DeliverReceive(int tag, int cycles, int jitter, nint argument)
    {
        if (Volatile.Read(ref _rxPending) && _device is { } device)
        {
            while (device.CanReceive())
            {
                byte[] packet;
                int slot;
                int length;
                uint generation;
                lock (RxLock)
                {
                    if (_rxCount == 0)
                        break;
                    slot = _rxHead;
                    packet = _rxBuffers[slot]!;
                    length = _rxLengths[slot];
                    generation = _rxGeneration;
                    _rxBuffers[slot] = null;
                    _rxHead = (_rxHead + 1) % RxQueueMax;
                    _rxCount--;
                    Volatile.Write(ref _rxPending, _rxCount != 0);
                }
                // Consume before callbacks: rejected or overflowing frames must not be replayed.
                try
                {
                    device.Receive(packet.AsSpan(0, length));
                }
                finally
                {
                    lock (RxLock)
                    {
                        if (generation == _rxGeneration && _rxBuffers[slot] is null)
                            _rxBuffers[slot] = packet;
                    }
                }
                if (generation != _rxGeneration || !ReferenceEquals(device, _device))
                    break;
            }
        }
        return RxPollCycles;
    }
    public long NowNanoseconds => _host.NowNanoseconds;
    public int NanosecondsToCycles(long delay) => _host.NanosecondsToCycles(delay);

    public int RegisterEvent(Func<int> callback) => _host.Register(0, (_, _, _, _) => callback());
    public void RequestEvent(int id, int cycles) => _host.Request(id, cycles);
    public void UnregisterEvent(int id) => _host.Unregister(id);
    public void CaptureEvent(BinaryWriter writer, int id) => _host.Serialize(writer, id);
    public void RestoreEvent(BinaryReader reader, int id) => _host.Deserialize(reader, id);

}
