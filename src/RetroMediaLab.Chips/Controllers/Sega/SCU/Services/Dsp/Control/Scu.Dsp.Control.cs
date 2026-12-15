using System;

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;
public sealed partial class Scu
{
    private void SetDspProgram(uint value)
    {
        InvalidateDspProgram();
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

    private DspInterface InitializeDspInterface() => new(SetDspProgram, SetDspDataAddress, SetDspDataRamData, SetDspProgramControl, GetDspProgramControl, GetDspDataRam);
}
