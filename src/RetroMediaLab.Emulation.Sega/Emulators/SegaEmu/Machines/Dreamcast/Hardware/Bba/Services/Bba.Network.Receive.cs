namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private readonly object RxLock = new();
    private readonly Queue<byte[]> RxQueue = new();
    private bool _rxPending;
    private int _rxSchedulerId = -1;
    private void ClearReceive()
    {
        lock (RxLock)
        {
            RxQueue.Clear();
            Volatile.Write(ref _rxPending, false);
        }
    }
    public int ReceiveFrame(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 6 || packet.Length > MaxEthernetFrameSize)
            return 0;
        lock (RxLock)
        {
            if (RxQueue.Count >= RxQueueMax)
                return 0;
            RxQueue.Enqueue(packet.ToArray());
            Volatile.Write(ref _rxPending, true);
        }
        return 1;
    }

}
