namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Bba;

internal sealed partial class Bba
{
    private readonly object RxLock = new();
    private readonly byte[]?[] _rxBuffers = new byte[RxQueueMax][];
    private readonly int[] _rxLengths = new int[RxQueueMax];
    private int _rxHead;
    private int _rxCount;
    private uint _rxGeneration;
    private bool _rxPending;
    private int _rxSchedulerId = -1;
    private void ClearReceive(bool releaseBuffers = false)
    {
        lock (RxLock)
        {
            _rxGeneration++;
            _rxHead = _rxCount = 0;
            if (releaseBuffers)
                Array.Clear(_rxBuffers);
            Volatile.Write(ref _rxPending, false);
        }
    }
    public int ReceiveFrame(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < EthernetAddressLength || packet.Length > MaxEthernetFrameSize)
            return 0;
        lock (RxLock)
        {
            if (_rxCount >= RxQueueMax)
                return 0;
            int slot = (_rxHead + _rxCount) & (RxQueueMax - 1);
            byte[] buffer = _rxBuffers[slot] ??= new byte[MaxEthernetFrameSize];
            packet.CopyTo(buffer);
            _rxLengths[slot] = packet.Length;
            _rxCount++;
            Volatile.Write(ref _rxPending, true);
        }
        return 1;
    }

}
