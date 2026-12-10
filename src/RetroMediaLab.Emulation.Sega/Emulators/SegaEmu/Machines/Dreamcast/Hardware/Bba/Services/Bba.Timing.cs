using System.IO;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private int DeliverReceive(int tag, int cycles, int jitter, nint argument)
    {
        if (Volatile.Read(ref _rxPending) && _device is { } device)
        {
            lock (RxLock)
            {
                while (RxQueue.TryPeek(out byte[]? packet) && device.CanReceive())
                {
                    device.Receive(packet);
                    RxQueue.Dequeue();
                }
                Volatile.Write(ref _rxPending, RxQueue.Count != 0);
            }
        }
        return RxPollCycles;
    }
    public int RegisterEvent(Func<int> callback) => _host.Register(0, (_, _, _, _) => callback());
    public void RequestEvent(int id, int cycles) => _host.Request(id, cycles);
    public void UnregisterEvent(int id) => _host.Unregister(id);
    public void CaptureEvent(BinaryWriter writer, int id) => _host.Serialize(writer, id);
    public void RestoreEvent(BinaryReader reader, int id) => _host.Deserialize(reader, id);

}
