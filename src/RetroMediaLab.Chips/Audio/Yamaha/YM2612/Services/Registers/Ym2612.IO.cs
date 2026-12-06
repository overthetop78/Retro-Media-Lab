
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    private void YM2612Write(uint a, uint v)
    {
        unchecked
        {
            v &= unchecked((uint)(255));
            switch (a)
            {
                case 0:
                    ym2612.OPN.ST.address = unchecked((ushort)(v));
                    break;
                case 2:
                    ym2612.OPN.ST.address = unchecked((ushort)((v | unchecked((uint)(256)))));
                    break;
                default:
                    {
                        int addr = unchecked((int)(ym2612.OPN.ST.address));
                        switch ((addr & 496))
                        {
                            case 32:
                                switch (addr)
                                {
                                    case 42:
                                        ym2612.dacout = ((unchecked((int)(v)) - 128) << 6);
                                        break;
                                    case 43:
                                        ym2612.dacen = unchecked((byte)((v & unchecked((uint)(128)))));
                                        break;
                                    default:
                                        OPNWriteMode(addr, unchecked((int)(v)));
                                        break;
                                }
                                break;
                            default:
                                OPNWriteReg(addr, unchecked((int)(v)));
                                break;
                        }
                        break;
                    }
            }
        }
    }
    private uint YM2612Read()
    {
        unchecked
        {
            return unchecked((uint)(ym2612.OPN.ST.status));
        }
    }
}
