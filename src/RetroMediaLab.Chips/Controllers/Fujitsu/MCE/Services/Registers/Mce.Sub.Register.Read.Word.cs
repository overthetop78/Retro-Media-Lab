namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public uint ReadSubWord(uint address)
    {
        unchecked
        {
            if ((address & SubRegisterAreaBit) == 0)
                return _bus.ReadPcm((address >> 1) & PcmAddressMask, unchecked((uint)SubCycles));
            address &= unchecked((uint)(511));
            if ((address == unchecked((uint)(2))))
            {
                _bus.DetectSubPolling(unchecked((uint)((1 << 3))));
                return unchecked((uint)((unchecked((int)(_registers[((3 >> 1))].Word)) & 65311)));
            }

            if ((address == unchecked((uint)(8))))
            {
                return unchecked((uint)(_bus.ReadCdcHost(unchecked((byte)(67)))));
            }

            if ((address == unchecked((uint)(0))))
            {
                return unchecked((uint)(_registers[((6 >> 1))].Word));
            }

            if ((address == unchecked((uint)(12))))
            {
                return unchecked((uint)(((unchecked((int)(_registers[((12 >> 1))].Word)) + ((SubCycles - Stopwatch) / (384 * 4))) & 4095)));
            }

            if (((address >= unchecked((uint)(80))) && (address <= unchecked((uint)(86)))))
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
                return unchecked((uint)(data));
            }

            if ((address == unchecked((uint)(6))))
            {
                return unchecked((uint)(_bus.ReadCdcRegister()));
            }

            if (((address & unchecked((uint)(496))) == unchecked((uint)(16))))
            {
                _bus.SynchronizeMainCpu();
                _bus.DetectSubPolling(unchecked((uint)((3 << unchecked((int)((address & unchecked((uint)(30)))))))));
            }
            else if (((address & unchecked((uint)(256))) != 0))
            {
                address &= unchecked((uint)(383));
            }

            return unchecked((uint)(_registers[(int)((address >> 1))].Word));
        }
    }
}
