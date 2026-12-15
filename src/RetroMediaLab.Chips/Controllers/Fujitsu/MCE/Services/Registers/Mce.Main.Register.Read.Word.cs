namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadMainWord(uint address)
    {
        unchecked
        {
            byte index = unchecked((byte)((address & unchecked((uint)(63)))));
            if ((unchecked((int)(index)) == 2))
            {
                _bus.DetectMainPolling(unchecked((uint)((1 << 3))));
                return unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Word)) & 65479)));
            }

            if ((unchecked((int)(index)) == 8))
            {
                if ((!((unchecked((int)(_registers[((4 >> 1))].High)) & 64) != 0)))
                {
                    _bus.SynchronizeSubCpu();
                }

                return unchecked((uint)(_bus.ReadCdcHost(unchecked((byte)(66)))));
            }

            if ((unchecked((int)(index)) == 6))
            {
                return unchecked((uint)(_bus.BootLatch));
            }

            if ((unchecked((int)(index)) == 12))
            {
                uint cycles = _bus.MainCycleInSubClock;
                return ((unchecked((uint)(_registers[((12 >> 1))].Word)) + ((cycles - unchecked((uint)(Stopwatch))) / unchecked((uint)((384 * 4))))) & unchecked((uint)(4095)));
            }

            if ((unchecked((int)(index)) == 4))
            {
                return unchecked((uint)((unchecked((int)(_registers[((unchecked((int)(index)) >> 1))].High)) << 8)));
            }

            if ((unchecked((int)(index)) < 48))
            {
                if ((unchecked((int)(index)) >= 32))
                {
                    _bus.SynchronizeSubCpu();
                    _bus.DetectMainPolling(unchecked((uint)((3 << (unchecked((int)(index)) - 16)))));
                }

                return unchecked((uint)(_registers[((unchecked((int)(index)) >> 1))].Word));
            }

            return _bus.ReadMainBusWord(address);
        }
    }
}
