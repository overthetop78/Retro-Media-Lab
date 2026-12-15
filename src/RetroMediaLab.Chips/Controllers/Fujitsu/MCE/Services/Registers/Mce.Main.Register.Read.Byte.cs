namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadMainByte(uint address)
    {
        unchecked
        {
            byte index = unchecked((byte)((address & unchecked((uint)(63)))));
            if ((unchecked((int)(index)) == 3))
            {
                _bus.DetectMainPolling(unchecked((uint)((1 << 3))));
                return unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Low)) & 199)));
            }

            if ((unchecked((int)(index)) == 4))
            {
                _bus.SynchronizeSubCpu();
                return unchecked((uint)((unchecked((int)(_registers[((4 >> 1))].High)) & 199)));
            }

            if ((unchecked((int)(index)) == 5))
            {
                return unchecked((uint)(0));
            }

            if ((unchecked((int)(index)) == 15))
            {
                _bus.SynchronizeSubCpu();
                _bus.DetectMainPolling(unchecked((uint)((1 << 15))));
                return unchecked((uint)(_registers[((15 >> 1))].Low));
            }

            if ((unchecked((int)(index)) == 0))
            {
                _bus.SynchronizeSubCpu();
                return unchecked((uint)(_registers[((0 >> 1))].High));
            }

            if ((unchecked((int)(index)) < 48))
            {
                if ((unchecked((int)(index)) >= 32))
                {
                    _bus.DetectMainPolling(unchecked((uint)((1 << (unchecked((int)(index)) - 16)))));
                }

                if (((address & unchecked((uint)(1))) != 0))
                {
                    return unchecked((uint)(_registers[((unchecked((int)(index)) >> 1))].Low));
                }

                return unchecked((uint)(_registers[((unchecked((int)(index)) >> 1))].High));
            }

            return _bus.ReadMainBusByte(address);
        }
    }
}
