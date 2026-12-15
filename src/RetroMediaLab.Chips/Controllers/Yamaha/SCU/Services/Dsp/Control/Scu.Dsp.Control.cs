using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void SetDspProgram(uint value)
    {
        WriteDspProgramWord(_dspHardware.PC, value);
        _dspHardware.PC = unchecked((byte)(_dspHardware.PC + 1));
        _dspHardware.ProgControlPort.P = _dspHardware.PC;
    }

    private void SetDspDataAddress(uint value)
    {
        _dspHardware.DataRamPage = (byte)((value >> 6) & 3);
        _dspHardware.DataRamReadAddress = (byte)(value & 0x3F);
    }

    private void SetDspDataRamData(uint value)
    {
        if (_dspHardware.ProgControlPort.EX == 0)
        {
            byte address = _dspHardware.DataRamReadAddress;
            _dsp.MD[_dspHardware.DataRamPage, address & 0x3F] = value;
            _dspHardware.DataRamReadAddress = unchecked((byte)(address + 1));
        }
    }

    private void SetDspProgramControl(uint value)
    {
        _dspHardware.ProgControlPort.All = (_dspHardware.ProgControlPort.All & 0x00FC0000) | (value & 0x060380FF);
        if (_dspHardware.ProgControlPort.LE != 0)
            _dspHardware.PC = (byte)_dspHardware.ProgControlPort.P;
    }

    private uint GetDspProgramControl() => _dspHardware.ProgControlPort.All & 0x00FD00FF;
    private uint GetDspDataRam()
    {
        if (_dspHardware.ProgControlPort.EX == 0)
        {
            byte address = _dspHardware.DataRamReadAddress;
            uint value = _dsp.MD[_dspHardware.DataRamPage, address & 0x3F];
            _dspHardware.DataRamReadAddress = unchecked((byte)(address + 1));
            return value;
        }

        return 0;
    }

    private DspInterface InitializeDspInterface() => new(SetDspProgram, SetDspDataAddress, SetDspDataRamData, SetDspProgramControl, GetDspProgramControl, GetDspDataRam);
}
