using RetroMediaLab.Chips.CPU.Hitachi.SH2;
#if OPTIMIZED_DMA
using System.Buffers.Binary;
using System.Runtime.InteropServices;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;

public sealed partial class ScuInterpreter
{
    public byte ReadByte(uint address) =>
        (address & 0xFF) == 0xA7 ? unchecked((byte)_registers.IST) : (byte)0;

    public ushort ReadWord(uint address) => 0;

    private void SetDspProgram(uint value)
    {
        _dsp.ProgramRam[_dsp.PC] = value;
        _dsp.PC = unchecked((byte)(_dsp.PC + 1));
        _dsp.ProgControlPort.P = _dsp.PC;
    }

    private void SetDspDataAddress(uint value)
    {
        _dsp.DataRamPage = (byte)((value >> 6) & 3);
        _dsp.DataRamReadAddress = (byte)(value & 0x3F);
    }

    private void SetDspDataRamData(uint value)
    {
        if (_dsp.ProgControlPort.EX == 0)
        {
            byte address = _dsp.DataRamReadAddress;
            _dsp.MD[_dsp.DataRamPage, address & 0x3F] = value;
            _dsp.DataRamReadAddress = unchecked((byte)(address + 1));
        }
    }

    private void SetDspProgramControl(uint value)
    {
        _dsp.ProgControlPort.All = (_dsp.ProgControlPort.All & 0x00FC0000) | (value & 0x060380FF);
        if (_dsp.ProgControlPort.LE != 0)
            _dsp.PC = (byte)_dsp.ProgControlPort.P;
    }

    private uint GetDspProgramControl() => _dsp.ProgControlPort.All & 0x00FD00FF;

    private uint GetDspDataRam()
    {
        if (_dsp.ProgControlPort.EX == 0)
        {
            byte address = _dsp.DataRamReadAddress;
            uint value = _dsp.MD[_dsp.DataRamPage, address & 0x3F];
            _dsp.DataRamReadAddress = unchecked((byte)(address + 1));
            return value;
        }

        return 0;
    }

    private DspInterface InitializeDspInterface() => new(
        SetDspProgram, SetDspDataAddress, SetDspDataRamData,
        SetDspProgramControl, GetDspProgramControl, GetDspDataRam);

    public uint ReadLong(uint address)
    {
        address &= 0xFF;
        switch (address)
        {
            case 0x00: return _registers.D0R;
            case 0x04: return _registers.D0W;
            case 0x08: return _registers.D0C;
            case 0x20: return _registers.D1R;
            case 0x24: return _registers.D1W;
            case 0x28: return _registers.D1C;
            case 0x40: return _registers.D2R;
            case 0x44: return _registers.D2W;
            case 0x48: return _registers.D2C;
            case 0x7C: return _registers.DSTA;
            case 0x80: return _dspInterface.GetProgramControl();
            case 0x8C: return _dspInterface.GetDataRam();
            case 0xA4: return _registers.IST;
            case 0xA8: return _registers.AIACK;
            case 0xC4: return _registers.RSEL;
            case 0xC8: return _registers.VER;
            default: return 0;
        }
    }

    public void WriteByte(uint address, byte value)
    {
        if ((address & 0xFF) == 0xA7)
            _registers.IST &= 0xFFFFFF00u | value;
    }

    public void WriteWord(uint address, ushort value) { }

    public void WriteLong(uint address, uint value)
    {
        address &= 0xFF;
        switch (address)
        {
            case 0x00:
                _registers.D0R = value;
                break;
            case 0x04:
                _registers.D0W = value;
                break;
            case 0x08:
                _registers.D0C = value;
                break;
            case 0x0C:
                _registers.D0AD = value;
                break;
            case 0x10:
                if ((value & 1) != 0 && (_registers.D0MD & 7) == 7)
                {
                    if (_useDmaTiming)
                    {
                        ScuInsertDma(_registers.D0R, _registers.D0W, _registers.D0C, _registers.D0AD, _registers.D0MD, 0);
                    }
                    else
                    {
                        ScuDma(new DmaInfo
                        {
                            Mode = 0,
                            ReadAddress = _registers.D0R,
                            WriteAddress = _registers.D0W,
                            TransferNumber = _registers.D0C,
                            AddValue = _registers.D0AD,
                            ModeAddressUpdate = _registers.D0MD,
                        });
                    }
                }
                _registers.D0EN = value;
                break;
            case 0x14:
                _registers.D0MD = value;
                break;
            case 0x20:
                _registers.D1R = value;
                break;
            case 0x24:
                _registers.D1W = value;
                break;
            case 0x28:
                _registers.D1C = value;
                break;
            case 0x2C:
                _registers.D1AD = value;
                break;
            case 0x30:
                if ((value & 1) != 0 && (_registers.D1MD & 7) == 7)
                {
                    if (_useDmaTiming)
                    {
                        ScuInsertDma(_registers.D1R, _registers.D1W, _registers.D1C, _registers.D1AD, _registers.D1MD, 1);
                    }
                    else
                    {
                        ScuDma(new DmaInfo
                        {
                            Mode = 1,
                            ReadAddress = _registers.D1R,
                            WriteAddress = _registers.D1W,
                            TransferNumber = _registers.D1C,
                            AddValue = _registers.D1AD,
                            ModeAddressUpdate = _registers.D1MD,
                        });
                    }
                }
                _registers.D1EN = value;
                break;
            case 0x34:
                _registers.D1MD = value;
                break;
            case 0x40:
                _registers.D2R = value;
                break;
            case 0x44:
                _registers.D2W = value;
                break;
            case 0x48:
                _registers.D2C = value;
                break;
            case 0x4C:
                _registers.D2AD = value;
                break;
            case 0x50:
                if ((value & 1) != 0 && (_registers.D2MD & 7) == 7)
                {
                    if (_useDmaTiming)
                    {
                        ScuInsertDma(_registers.D2R, _registers.D2W, _registers.D2C, _registers.D2AD, _registers.D2MD, 2);
                    }
                    else
                    {
                        ScuDma(new DmaInfo
                        {
                            Mode = 2,
                            ReadAddress = _registers.D2R,
                            WriteAddress = _registers.D2W,
                            TransferNumber = _registers.D2C,
                            AddValue = _registers.D2AD,
                            ModeAddressUpdate = _registers.D2MD,
                        });
                    }
                }
                _registers.D2EN = value;
                break;
            case 0x54:
                _registers.D2MD = value;
                break;
            case 0x60:
                _registers.DSTP = value;

                break;
            case 0x80:
                _dspInterface.SetProgramControl(value);
                break;
            case 0x84:
                _dspInterface.SetProgram(value);
                break;
            case 0x88:
                _dspInterface.SetDataAddress(value);
                break;
            case 0x8C:
                _dspInterface.SetDataRamData(value);
                break;
            case 0x90:
                _registers.T0C = value;
                break;
            case 0x94:
                _registers.T1S = value;
                break;
            case 0x98:
                _registers.T1MD = value;
                break;
            case 0xA0:
                _registers.IMS = value;
                TestInterruptMask();
                break;
            case 0xA4:
                _registers.IST &= value;
                break;
            case 0xA8:
                _registers.AIACK = value;
                if ((value & 1) != 0)
                {
                    _cdInterruptProhibited = false;
                    CheckCdInterruptLine();
                }
                TestInterruptMask();
                break;
            case 0xB0:
                _registers.ASR0 = value;
                break;
            case 0xB4:
                _registers.ASR1 = value;
                break;
            case 0xB8:
                _registers.AREF = value;
                break;
            case 0xC4:
                _registers.RSEL = value;
                break;
        }
    }

}
