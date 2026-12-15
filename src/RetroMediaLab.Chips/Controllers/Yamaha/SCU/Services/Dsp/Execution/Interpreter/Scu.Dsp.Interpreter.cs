namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private void ExecuteDspInterpreter(uint timing, ref int dmaCycles)
    {
        unchecked
        {
            if (_dspHardware.ProgControlPort.EX != 0)
            {
                while (timing > 0)
                {
                    for (int i = 0; i < _breakpoints.NumberOfCodeBreakpoints; i++)
                    {
                        if (_dspHardware.PC == _breakpoints.CodeBreakpoints[i].Address && _breakpoints.InBreakpoint == 0)
                        {
                            _breakpoints.InBreakpoint = 1;
                            _breakpoints.BreakpointCallback?.Invoke(_breakpoints.CodeBreakpoints[i].Address);
                            _breakpoints.InBreakpoint = 0;
                        }
                    }

                    uint instruction = _dsp.ProgramRam[_dspHardware.PC];
                    if (_dmaQueue[0].Status == DmaStatusActive)
                    {
                        ScuDmaTick(ref _dmaQueue[0]);
                        dmaCycles -= 2;
                    }

                    _incrementFlags[0] = 0;
                    _incrementFlags[1] = 0;
                    _incrementFlags[2] = 0;
                    _incrementFlags[3] = 0;
                    ExecuteDspAlu(instruction);
                    switch (instruction >> 30)
                    {
                        case 0x00:
                        {
                            if (((instruction >> 23) & 4) != 0)
                                _dspHardware.RX = unchecked((int)ReadDspGeneralSource((instruction >> 20) & 7));
                            switch ((instruction >> 23) & 3)
                            {
                                case 2:
                                    _dspHardware.P.All = _dspHardware.Multiply;
                                    break;
                                case 3:
                                    _dspHardware.P.All = unchecked((int)ReadDspGeneralSource((instruction >> 20) & 7));
                                    break;
                            }

                            if (((instruction >> 17) & 4) != 0)
                                _dspHardware.RY = unchecked((int)ReadDspGeneralSource((instruction >> 14) & 7));
                            switch ((instruction >> 17) & 3)
                            {
                                case 1:
                                    _dspHardware.AC.All = 0;
                                    break;
                                case 2:
                                    _dspHardware.AC.All = _dspHardware.ALU.All;
                                    break;
                                case 3:
                                    _dspHardware.AC.All = unchecked((int)ReadDspGeneralSource((instruction >> 14) & 7));
                                    break;
                            }

                            if (_incrementFlags[0] != 0)
                            {
                                _dspHardware.CT0++;
                                _dspHardware.CT0 &= 0x3F;
                                _incrementFlags[0] = 0;
                            }

                            if (_incrementFlags[1] != 0)
                            {
                                _dspHardware.CT1++;
                                _dspHardware.CT1 &= 0x3F;
                                _incrementFlags[1] = 0;
                            }

                            if (_incrementFlags[2] != 0)
                            {
                                _dspHardware.CT2++;
                                _dspHardware.CT2 &= 0x3F;
                                _incrementFlags[2] = 0;
                            }

                            if (_incrementFlags[3] != 0)
                            {
                                _dspHardware.CT3++;
                                _dspHardware.CT3 &= 0x3F;
                                _incrementFlags[3] = 0;
                            }

                            uint destination = (instruction >> 8) & 0xF;
                            switch ((instruction >> 12) & 3)
                            {
                                case 1:
                                    WriteDspD1Destination(destination, unchecked((uint)(sbyte)instruction));
                                    break;
                                case 3:
                                    WriteDspD1Destination(destination, ReadDspGeneralSource(instruction & 0xF));
                                    if (_incrementFlags[0] != 0)
                                    {
                                        _dspHardware.CT0++;
                                        _dspHardware.CT0 &= 0x3F;
                                        _incrementFlags[0] = 0;
                                    }

                                    if (_incrementFlags[1] != 0)
                                    {
                                        _dspHardware.CT1++;
                                        _dspHardware.CT1 &= 0x3F;
                                        _incrementFlags[1] = 0;
                                    }

                                    if (_incrementFlags[2] != 0)
                                    {
                                        _dspHardware.CT2++;
                                        _dspHardware.CT2 &= 0x3F;
                                        _incrementFlags[2] = 0;
                                    }

                                    if (_incrementFlags[3] != 0)
                                    {
                                        _dspHardware.CT3++;
                                        _dspHardware.CT3 &= 0x3F;
                                        _incrementFlags[3] = 0;
                                    }

                                    break;
                            }

                            break;
                        }

                        case 0x02: // Load Immediate Commands
                            if (((instruction >> 25) & 1) != 0)
                            {
                                switch ((instruction >> 19) & 0x3F)
                                {
                                    case 0x01: // MVI NZ
                                        if (_dspHardware.ProgControlPort.Z == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x02: // MVI NS
                                        if (_dspHardware.ProgControlPort.S == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x03: // MVI NZS
                                        if (_dspHardware.ProgControlPort.Z == 0 && _dspHardware.ProgControlPort.S == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x04: // MVI NC
                                        if (_dspHardware.ProgControlPort.C == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x08: // MVI NT0
                                        if (_dspHardware.ProgControlPort.T0 == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x21: // MVI Z
                                        if (_dspHardware.ProgControlPort.Z != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x22: // MVI S
                                        if (_dspHardware.ProgControlPort.S != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x23: // MVI ZS
                                        if (_dspHardware.ProgControlPort.Z != 0 || _dspHardware.ProgControlPort.S != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x24: // MVI C
                                        if (_dspHardware.ProgControlPort.C != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x28: // MVI T0
                                        if (_dspHardware.ProgControlPort.T0 != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF, (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                }
                            }
                            else
                            {
                                uint value = instruction & 0x1FFFFFF;
                                if ((value & 0x1000000) != 0)
                                    value |= 0xFE000000;
                                WriteLoadImmediateDest((instruction >> 26) & 0xF, value);
                            }

                            break;
                        case 0x03:
                            switch ((instruction >> 28) & 0xF)
                            {
                                case 0x0C:
                                    if (((instruction >> 10) & 0x1F) == 0x00)
                                        DspDma01(instruction);
                                    else if (((instruction >> 10) & 0x1F) == 0x04)
                                        DspDma02(instruction);
                                    else if (((instruction >> 11) & 0x0F) == 0x04)
                                        DspDma03(instruction);
                                    else if (((instruction >> 10) & 0x1F) == 0x0C)
                                        DspDma04(instruction);
                                    else if (((instruction >> 11) & 0x0F) == 0x08)
                                        DspDma05(instruction);
                                    else if (((instruction >> 10) & 0x1F) == 0x14)
                                        DspDma06(instruction);
                                    else if (((instruction >> 11) & 0x0F) == 0x0C)
                                        DspDma07(instruction);
                                    else if (((instruction >> 10) & 0x1F) == 0x1C)
                                        DspDma08(instruction);
                                    break;
                                case 0x0D: // Jump Commands
                                    switch ((instruction >> 19) & 0x7F)
                                    {
                                        case 0x00: // JMP
                                            _dspHardware.JumpAddress = instruction & 0xFF;
                                            _dspHardware.JumpDelayed = 0;
                                            break;
                                        case 0x41: // JMP NZ
                                            if (_dspHardware.ProgControlPort.Z == 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x42: // JMP NS
                                            if (_dspHardware.ProgControlPort.S == 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x43: // JMP NZS
                                            if (_dspHardware.ProgControlPort.Z == 0 && _dspHardware.ProgControlPort.S == 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x44: // JMP NC
                                            if (_dspHardware.ProgControlPort.C == 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x48: // JMP NT0
                                            if (_dspHardware.ProgControlPort.T0 == 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x61: // JMP Z
                                            if (_dspHardware.ProgControlPort.Z != 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x62: // JMP S
                                            if (_dspHardware.ProgControlPort.S != 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x63: // JMP ZS
                                            if (_dspHardware.ProgControlPort.Z != 0 || _dspHardware.ProgControlPort.S != 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x64: // JMP C
                                            if (_dspHardware.ProgControlPort.C != 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                        case 0x68: // JMP T0
                                            if (_dspHardware.ProgControlPort.T0 != 0)
                                            {
                                                _dspHardware.JumpAddress = instruction & 0xFF;
                                                _dspHardware.JumpDelayed = 0;
                                            }

                                            break;
                                    }

                                    break;
                                case 0x0E: // Loop bottom Commands
                                    if ((instruction & 0x08000000) != 0)
                                    {
                                        // LPS
                                        if (_dspHardware.LOP != 0)
                                        {
                                            _dspHardware.JumpAddress = _dspHardware.PC;
                                            _dspHardware.JumpDelayed = 0;
                                            _dspHardware.LOP--;
                                        }
                                    }
                                    else
                                    {
                                        // BTM
                                        if (_dspHardware.LOP != 0)
                                        {
                                            _dspHardware.JumpAddress = _dspHardware.TOP;
                                            _dspHardware.JumpDelayed = 0;
                                            _dspHardware.LOP--;
                                        }
                                    }

                                    break;
                                case 0x0F:
                                    _dspHardware.ProgControlPort.EX = 0;
                                    if ((instruction & 0x08000000) != 0)
                                    {
                                        _dspHardware.ProgControlPort.E = 1;
                                        SendDspEnd();
                                    }

                                    _dspHardware.ProgControlPort.P = (byte)(_dspHardware.PC + 1);
                                    timing = 1;
                                    break;
                            }

                            break;
                        default:
                            break;
                    }

                    _dspHardware.Multiply = ((long)_dspHardware.RX * _dspHardware.RY) & DspValueMask;
                    _dspHardware.PC++;
                    if (_dspHardware.JumpAddress != uint.MaxValue)
                    {
                        if (_dspHardware.JumpDelayed != 0)
                        {
                            _dspHardware.PC = (byte)_dspHardware.JumpAddress;
                            _dspHardware.JumpAddress = uint.MaxValue;
                        }
                        else
                            _dspHardware.JumpDelayed = 1;
                    }

                    timing--;
                }
            }
        }
    }
}
