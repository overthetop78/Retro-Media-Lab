namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadSubByte(uint address)
    {
        unchecked
        {
            if ((address & SubRegisterAreaBit) == 0)
            {
                if ((address & 1) != 0)
                    return _bus.ReadPcm((address >> 1) & PcmAddressMask, unchecked((uint)SubCycles));
                return _bus.ReadSubOpenBusByte(address);
            }

            address &= unchecked((uint)(511));
            if ((address == unchecked((uint)(3))))
            {
                _bus.DetectSubPolling(unchecked((uint)((1 << 3))));
                return unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Low)) & 31)));
            }

            if ((address == unchecked((uint)(14))))
            {
                _bus.DetectSubPolling(unchecked((uint)((1 << 14))));
                return unchecked((uint)(_registers[((14 >> 1))].High));
            }

            if ((address == unchecked((uint)(4))))
            {
                _bus.DetectSubPolling(unchecked((uint)((1 << 4))));
                return unchecked((uint)(_registers[((4 >> 1))].High));
            }

            if ((address == unchecked((uint)(88))))
            {
                _bus.DetectSubPolling(unchecked((uint)((1 << 8))));
                return unchecked((uint)(_registers[((88 >> 1))].High));
            }

            if ((address == unchecked((uint)(7))))
            {
                return unchecked((uint)(_bus.ReadCdcRegister()));
            }

            if ((address == unchecked((uint)(0))))
            {
                return unchecked((uint)(_registers[((6 >> 1))].High));
            }

            if ((address == unchecked((uint)(1))))
            {
                return unchecked((uint)(1));
            }

            if (((address >= unchecked((uint)(80))) && (address <= unchecked((uint)(87)))))
            {
                byte bits = unchecked((byte)(((unchecked((int)(_registers[((78 >> 1))].Word)) >> unchecked((int)((((address & unchecked((uint)(6))) ^ unchecked((uint)(6))) << 1)))) << 2)));
                byte code = _registers[((76 >> 1))].Low;
                ushort data = unchecked((ushort)(((unchecked((int)(code)) >> (unchecked((int)(bits)) & 4)) & 15)));
                bits = unchecked((byte)((unchecked((int)(bits)) >> 1)));
                data = unchecked((ushort)((unchecked((int)(data)) | (((unchecked((int)(code)) >> (unchecked((int)(bits)) & 4)) << 4) & 240))));
                bits = unchecked((byte)((unchecked((int)(bits)) >> 1)));
                data = unchecked((ushort)((unchecked((int)(data)) | (((unchecked((int)(code)) >> (unchecked((int)(bits)) & 4)) << 8) & 3840))));
                bits = unchecked((byte)((unchecked((int)(bits)) >> 1)));
                data = unchecked((ushort)((unchecked((int)(data)) | (((unchecked((int)(code)) >> (unchecked((int)(bits)) & 4)) << 12) & 61440))));
                return unchecked((uint)((((address & unchecked((uint)(1))) != 0) ? (unchecked((int)(data)) & 255) : (unchecked((int)(data)) >> 8))));
            }

            if (((address & unchecked((uint)(496))) == unchecked((uint)(16))))
            {
                _bus.DetectSubPolling(unchecked((uint)((1 << unchecked((int)((address & unchecked((uint)(31)))))))));
            }
            else if (((address & unchecked((uint)(256))) != 0))
            {
                address &= unchecked((uint)(383));
            }

            if (((address & unchecked((uint)(1))) != 0))
            {
                return unchecked((uint)(_registers[(int)((address >> 1))].Low));
            }

            return unchecked((uint)(_registers[(int)((address >> 1))].High));
        }
    }
}
