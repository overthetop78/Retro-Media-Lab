
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2612;

public sealed partial class Ym2612
{
    public void Write(uint address, uint value)
    {
        unchecked
        {
            value &= RegisterDataMask;
            switch (address)
            {
                case 0:
                    _state.OPN.Control.address = unchecked((ushort)(value));
                    break;
                case SecondAddressPort:
                    _state.OPN.Control.address = unchecked((ushort)((value | SecondBankMask)));
                    break;
                default:
                    {
                        int addr = unchecked((int)(_state.OPN.Control.address));
                        switch ((addr & RegisterModeGroupMask))
                        {
                            case ModeRegisterGroup:
                                switch (addr)
                                {
                                    case DacDataRegister:
                                        _state.dacout = ((unchecked((int)(value)) - DacUnsignedMidpoint) << DacOutputShift);
                                        break;
                                    case DacEnableRegister:
                                        _state.dacen = unchecked((byte)((value & DacEnableMask)));
                                        break;
                                    default:
                                        OPNWriteMode(addr, unchecked((int)(value)));
                                        break;
                                }
                                break;
                            default:
                                OPNWriteReg(addr, unchecked((int)(value)));
                                break;
                        }
                        break;
                    }
            }
        }
    }
    public uint Read()
    {
        unchecked
        {
            return unchecked((uint)(_state.OPN.Control.status));
        }
    }
}
