

namespace RetroMediaLab.Chips.Controllers.Sega.SMPC;


public sealed partial class Smpc
{

    public void WriteByte(uint address, byte value)
    {
        address &= 0x7F;
        _state.Registers[address >> 1] = value;

        const byte gun = 0x25;
        switch (address)
        {
            case 0x01:
                if (_state.Intback != 0)
                {
                    if ((value & 0x40) != 0)
                    {
                        EndIntback();
                        _state.Status &= 0x0F;
                    }
                    else if ((value & 0x80) != 0)
                    {
                        _state.Command = 0x10;
                        SetTiming();
                        _state.StatusFlag = 1;
                    }
                }
                return;
            case 0x1F:
                SetTiming();
                return;
            case 0x63:
                _state.StatusFlag = (byte)(value & 1);
                return;
            case 0x75:
            {
                byte[] data = _connections.Port1.Data;
                switch (_state.DataDirection[0] & 0x7F)
                {
                    case 0x00:
                        if (data[1] == gun && (value & 0x7F) == 0x7F)
                            _state.PortDataRegisters[0] = data[2];
                        break;
                    case 0x40:
                        _state.PortDataRegisters[0] = DoThMode(value, _connections.Port1);
                        break;
                    case 0x60:
                        switch (value & 0x60)
                        {
                            case 0x60: value = (byte)((value & 0x80) | 0x14 | (data[3] & 8)); break;
                            case 0x20: value = (byte)((value & 0x80) | 0x10 | ((data[2] >> 4) & 0xF)); break;
                            case 0x40: value = (byte)((value & 0x80) | 0x10 | (data[2] & 0xF)); break;
                            case 0x00: value = (byte)((value & 0x80) | 0x10 | ((data[3] >> 4) & 0xF)); break;
                        }
                        _state.PortDataRegisters[0] = value;
                        break;
                }
                break;
            }
            case 0x77:
            {
                byte[] data = _connections.Port2.Data;
                switch (_state.DataDirection[1] & 0x7F)
                {
                    case 0x00:
                        if (data[1] == gun && (value & 0x7F) == 0x7F)
                            _state.PortDataRegisters[1] = data[2];
                        break;
                    case 0x60:
                        switch (value & 0x60)
                        {
                            case 0x60: value = (byte)((value & 0x80) | 0x14 | (data[3] & 8)); break;
                            case 0x20: value = (byte)((value & 0x80) | 0x10 | ((data[2] >> 4) & 0xF)); break;
                            case 0x40: value = (byte)((value & 0x80) | 0x10 | (data[2] & 0xF)); break;
                            case 0x00: value = (byte)((value & 0x80) | 0x10 | ((data[3] >> 4) & 0xF)); break;
                        }
                        _state.PortDataRegisters[1] = value;
                        break;
                }
                break;
            }
            case 0x79:
                switch (_state.DataDirection[0] & 0x7F)
                {
                    case 0x00:
                    case 0x40:
                        switch (_connections.Port1.Data[0])
                        {
                            case 0xA0:
                                if (_connections.Port1.Data[1] == gun)
                                    _state.PortDataRegisters[0] = 0x7C;
                                break;
                            case 0xF0:
                                _state.PortDataRegisters[0] = 0x7F;
                                break;
                            case 0xF1:
                                switch (_connections.Port1.Data[1])
                                {
                                    case 0x02: _state.PortDataRegisters[0] = 0x7C; break;
                                    case 0x16:
                                    case 0x34: _state.PortDataRegisters[0] = 0x71; break;
                                    case 0xE3: _state.PortDataRegisters[0] = 0x70; break;
                                }
                                break;
                            default:
                                _state.PortDataRegisters[0] = 0x71;
                                break;
                        }
                        break;
                }
                break;
            case 0x7B:
                break;
            case 0x7D:
                _state.IoSelect = value;
                break;
            case 0x7F:
                _state.ExternalLatchEnable = value;
                break;
            default:
                return;
        }
    }

    public void WriteWord(uint address, ushort value) { }

    public void WriteLong(uint address, uint value) { }
}
