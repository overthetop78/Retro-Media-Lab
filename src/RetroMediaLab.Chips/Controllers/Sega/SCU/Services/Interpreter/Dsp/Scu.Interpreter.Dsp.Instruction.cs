using RetroMediaLab.Chips.CPU.Hitachi.SH2;
#if OPTIMIZED_DMA
using System.Buffers.Binary;
using System.Runtime.InteropServices;
#endif

namespace RetroMediaLab.Chips.Controllers.Sega.SCU;

public sealed partial class ScuInterpreter
{
    public void Execute(uint cycles)
    {
        unchecked
        {
            uint timing = cycles / 2;
            int dmaCycles = (int)cycles;

            if (_dsp.ProgControlPort.EX != 0)
            {
                while (timing > 0)
                {
                    for (int i = 0; i < _breakpoints.NumberOfCodeBreakpoints; i++)
                    {
                        if (_dsp.PC == _breakpoints.CodeBreakpoints[i].Address && _breakpoints.InBreakpoint == 0)
                        {
                            _breakpoints.InBreakpoint = 1;
                            _breakpoints.BreakpointCallback?.Invoke(_breakpoints.CodeBreakpoints[i].Address);
                            _breakpoints.InBreakpoint = 0;
                        }
                    }

                    uint instruction = _dsp.ProgramRam[_dsp.PC];
                    if (_dmaQueue[0].Status == DmaStatusActive)
                    {
                        ScuDmaTick(ref _dmaQueue[0]);
                        dmaCycles -= 2;
                    }

                    _incrementFlags[0] = 0;
                    _incrementFlags[1] = 0;
                    _incrementFlags[2] = 0;
                    _incrementFlags[3] = 0;

                    int accumulator = _dsp.AC.L;
                    uint accumulatorLow = (uint)accumulator;
                    uint operandLow = (uint)_dsp.P.L;
                    long upper = accumulator & 0xFFFF00000000L;

                    switch (instruction >> 26)
                    {
                        case 0x00: // NOP
                            _dsp.ALU.All = accumulator;
                            break;
                        case 0x01: // AND
                            _dsp.ALU.All = (long)(accumulator & _dsp.P.L) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.L == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = _dsp.ALU.L < 0 ? 1u : 0u;
                            _dsp.ProgControlPort.C = 0;
                            break;
                        case 0x02: // OR
                            _dsp.ALU.All = (accumulatorLow | operandLow) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.L == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = _dsp.ALU.L < 0 ? 1u : 0u;
                            _dsp.ProgControlPort.C = 0;
                            break;
                        case 0x03: // XOR
                            _dsp.ALU.All = (accumulatorLow ^ operandLow) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.L == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = _dsp.ALU.L < 0 ? 1u : 0u;
                            _dsp.ProgControlPort.C = 0;
                            break;
                        case 0x04: // ADD
                            _dsp.ALU.All = (accumulatorLow + operandLow) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.L == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = _dsp.ALU.L < 0 ? 1u : 0u;
                            _dsp.ProgControlPort.C = (uint)(((ulong)accumulatorLow + operandLow) >> 32) & 1;
                            break;
                        case 0x05: // SUB
                            _dsp.ALU.All = (accumulatorLow - operandLow) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.L == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = _dsp.ALU.L < 0 ? 1u : 0u;
                            _dsp.ProgControlPort.C = (uint)(((ulong)accumulatorLow - operandLow) >> 32) & 1;
                            break;
                        case 0x06: // AD2
                            _dsp.ALU.All = _dsp.AC.All + _dsp.P.All;
                            _dsp.ProgControlPort.Z = _dsp.ALU.All == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = (uint)((_dsp.ALU.All >> 47) & 1);
                            _dsp.ProgControlPort.C = (uint)(((_dsp.AC.All & 0xFFFFFFFFFFFFL) +
                                (_dsp.P.All & 0xFFFFFFFFFFFFL)) >> 48) & 1;
                            break;
                        case 0x08: // SR
                            _dsp.ProgControlPort.C = accumulatorLow & 1;
                            _dsp.ALU.All = ((accumulatorLow & 0x80000000u) | (uint)(accumulator >> 1)) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.All == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = (uint)_dsp.ALU.L >> 31;
                            break;
                        case 0x09: // RR
                            _dsp.ProgControlPort.C = accumulatorLow & 1;
                            _dsp.ALU.All = ((_dsp.ProgControlPort.C << 31) | (accumulatorLow >> 1)) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.All == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = (uint)_dsp.ALU.L >> 31;
                            break;
                        case 0x0A: // SL
                            _dsp.ProgControlPort.C = accumulatorLow >> 31;
                            _dsp.ALU.All = (accumulatorLow << 1) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.L == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = _dsp.ALU.L < 0 ? 1u : 0u;
                            break;
                        case 0x0B: // RL
                            _dsp.ProgControlPort.C = accumulatorLow >> 31;
                            _dsp.ALU.All = ((accumulatorLow << 1) | _dsp.ProgControlPort.C) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.All == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = (uint)_dsp.ALU.L >> 31;
                            break;
                        case 0x0F: // RL8
                            _dsp.ALU.All = ((accumulatorLow << 8) | (accumulatorLow >> 24)) | upper;
                            _dsp.ProgControlPort.Z = _dsp.ALU.All == 0 ? 1u : 0u;
                            _dsp.ProgControlPort.S = (uint)_dsp.ALU.L >> 31;
                            _dsp.ProgControlPort.C = (accumulatorLow >> 24) & 1;
                            break;
                    }

                    switch (instruction >> 30)
                    {
                        case 0x00:
                        {
                            if (((instruction >> 23) & 4) != 0)
                                _dsp.RX = unchecked((int)ReadDspGeneralSource((instruction >> 20) & 7));

                            switch ((instruction >> 23) & 3)
                            {
                                case 2:
                                    _dsp.P.All = _dsp.Multiply;
                                    break;
                                case 3:
                                    _dsp.P.All = unchecked((int)ReadDspGeneralSource((instruction >> 20) & 7));
                                    break;
                            }

                            if (((instruction >> 17) & 4) != 0)
                                _dsp.RY = unchecked((int)ReadDspGeneralSource((instruction >> 14) & 7));

                            switch ((instruction >> 17) & 3)
                            {
                                case 1:
                                    _dsp.AC.All = 0;
                                    break;
                                case 2:
                                    _dsp.AC.All = _dsp.ALU.All;
                                    break;
                                case 3:
                                    _dsp.AC.All = unchecked((int)ReadDspGeneralSource((instruction >> 14) & 7));
                                    break;
                            }

                            if (_incrementFlags[0] != 0)
                            {
                                _dsp.CT[0]++;
                                _dsp.CT[0] &= 0x3F;
                                _incrementFlags[0] = 0;
                            }
                            if (_incrementFlags[1] != 0)
                            {
                                _dsp.CT[1]++;
                                _dsp.CT[1] &= 0x3F;
                                _incrementFlags[1] = 0;
                            }
                            if (_incrementFlags[2] != 0)
                            {
                                _dsp.CT[2]++;
                                _dsp.CT[2] &= 0x3F;
                                _incrementFlags[2] = 0;
                            }
                            if (_incrementFlags[3] != 0)
                            {
                                _dsp.CT[3]++;
                                _dsp.CT[3] &= 0x3F;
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
                                        _dsp.CT[0]++;
                                        _dsp.CT[0] &= 0x3F;
                                        _incrementFlags[0] = 0;
                                    }
                                    if (_incrementFlags[1] != 0)
                                    {
                                        _dsp.CT[1]++;
                                        _dsp.CT[1] &= 0x3F;
                                        _incrementFlags[1] = 0;
                                    }
                                    if (_incrementFlags[2] != 0)
                                    {
                                        _dsp.CT[2]++;
                                        _dsp.CT[2] &= 0x3F;
                                        _incrementFlags[2] = 0;
                                    }
                                    if (_incrementFlags[3] != 0)
                                    {
                                        _dsp.CT[3]++;
                                        _dsp.CT[3] &= 0x3F;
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
                                        if (_dsp.ProgControlPort.Z == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x02: // MVI NS
                                        if (_dsp.ProgControlPort.S == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x03: // MVI NZS
                                        if (_dsp.ProgControlPort.Z == 0 || _dsp.ProgControlPort.S == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x04: // MVI NC
                                        if (_dsp.ProgControlPort.C == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x08: // MVI NT0
                                        if (_dsp.ProgControlPort.T0 == 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x21: // MVI Z
                                        if (_dsp.ProgControlPort.Z != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x22: // MVI S
                                        if (_dsp.ProgControlPort.S != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x23: // MVI ZS
                                        if (_dsp.ProgControlPort.Z != 0 || _dsp.ProgControlPort.S != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x24: // MVI C
                                        if (_dsp.ProgControlPort.C != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
                                        break;
                                    case 0x28: // MVI T0
                                        if (_dsp.ProgControlPort.T0 != 0)
                                            WriteLoadImmediateDest((instruction >> 26) & 0xF,
                                                (instruction & 0x7FFFF) | ((instruction & 0x40000) != 0 ? 0xFFF80000u : 0u));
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
                                            _dsp.JumpAddress = instruction & 0xFF;
                                            _dsp.JumpDelayed = false;
                                            break;
                                        case 0x41: // JMP NZ
                                            if (_dsp.ProgControlPort.Z == 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x42: // JMP NS
                                            if (_dsp.ProgControlPort.S == 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x43: // JMP NZS
                                            if (_dsp.ProgControlPort.Z == 0 || _dsp.ProgControlPort.S == 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x44: // JMP NC
                                            if (_dsp.ProgControlPort.C == 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x48: // JMP NT0
                                            if (_dsp.ProgControlPort.T0 == 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x61: // JMP Z
                                            if (_dsp.ProgControlPort.Z != 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x62: // JMP S
                                            if (_dsp.ProgControlPort.S != 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x63: // JMP ZS
                                            if (_dsp.ProgControlPort.Z != 0 || _dsp.ProgControlPort.S != 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x64: // JMP C
                                            if (_dsp.ProgControlPort.C != 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                        case 0x68: // JMP T0
                                            if (_dsp.ProgControlPort.T0 != 0)
                                            {
                                                _dsp.JumpAddress = instruction & 0xFF;
                                                _dsp.JumpDelayed = false;
                                            }
                                            break;
                                    }
                                    break;
                                case 0x0E: // Loop bottom Commands
                                    if ((instruction & 0x08000000) != 0)
                                    {
                                        // LPS
                                        if (_dsp.LOP != 0)
                                        {
                                            _dsp.JumpAddress = _dsp.PC;
                                            _dsp.JumpDelayed = false;
                                            _dsp.LOP--;
                                        }
                                    }
                                    else
                                    {
                                        // BTM
                                        if (_dsp.LOP != 0)
                                        {
                                            _dsp.JumpAddress = _dsp.TOP;
                                            _dsp.JumpDelayed = false;
                                            _dsp.LOP--;
                                        }
                                    }
                                    break;
                                case 0x0F:
                                    _dsp.ProgControlPort.EX = 0;
                                    if ((instruction & 0x08000000) != 0)
                                    {
                                        _dsp.ProgControlPort.E = 1;
                                        SendDspEnd();
                                    }
                                    _dsp.ProgControlPort.P = (byte)(_dsp.PC + 1);
                                    timing = 1;
                                    break;
                            }
                            break;
                        default:
                            break;
                    }

                    _dsp.Multiply = (long)_dsp.RX * _dsp.RY;
                    _dsp.PC++;
                    if (_dsp.JumpAddress != uint.MaxValue)
                    {
                        if (_dsp.JumpDelayed)
                        {
                            _dsp.PC = (byte)_dsp.JumpAddress;
                            _dsp.JumpAddress = uint.MaxValue;
                        }
                        else
                            _dsp.JumpDelayed = true;
                    }

                    timing--;
                }
            }

            if (dmaCycles > 0)
                ScuDmaTickAll((uint)dmaCycles);
        }
    }

}
