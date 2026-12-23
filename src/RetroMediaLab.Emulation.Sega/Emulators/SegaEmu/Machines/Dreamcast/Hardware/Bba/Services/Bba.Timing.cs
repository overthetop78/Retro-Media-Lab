using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private int DeliverReceive(
        int tag,
        int cycles,
        int jitter,
        nint argument)
    {
        if (!Volatile.Read(ref _rxPending) ||
            _device is not { } device)
        {
            return RxPollCycles;
        }

        Span<byte> packet =
            stackalloc byte[MaxEthernetFrameSize];

        for (int delivered = 0; delivered < RxQueueMax && device.CanReceive(); delivered++)
        {
            int length;
            uint generation;

            lock (RxLock)
            {
                if (_rxCount == 0)
                    break;

                int slot = _rxHead;

                length = _rxLengths[slot];
                generation = _rxGeneration;

                _rxBuffers[slot]!
                    .AsSpan(0, length)
                    .CopyTo(packet);

                _rxHead =
                    (_rxHead + 1) & (RxQueueMax - 1);

                _rxCount--;

                Volatile.Write(
                    ref _rxPending,
                    _rxCount != 0);
            }

            device.Receive(packet[..length]);

            if (generation != _rxGeneration ||
                !ReferenceEquals(device, _device))
            {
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
