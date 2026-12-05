using System.Numerics;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        // Mednafen scsp.inc, RunDSP.
        private static void ExecuteInstruction(DspState dsp, in Scsp.Dsp.Instruction instruction, Span<ushort> soundRam)
        {
            unchecked
            {
                uint tempWriteAddress = (instruction.Twa + dsp.MdecCt) & 0x7F;
                uint tempReadAddress = (instruction.Tra + dsp.MdecCt) & 0x7F;
                uint inputAddress = instruction.Ira;

                if ((inputAddress & 0x20) != 0)
                {
                    if ((inputAddress & 0x10) != 0)
                    {
                        if ((inputAddress & 0xE) == 0)
                            dsp.Inputs = dsp.Exts[inputAddress & 1] << 8;
                    }
                    else
                    {
                        dsp.Inputs = dsp.Mixs[inputAddress & 0xF] << 4;
                    }
                }
                else
                {
                    dsp.Inputs = dsp.Mems[inputAddress & 0x1F];
                }

                int inputs = (dsp.Inputs << 8) >> 8;
                int y = instruction.Ysel switch
                {
                    0 => dsp.FrcReg,
                    1 => dsp.Coef[instruction.Coef],
                    2 => (dsp.YReg >> 11) & 0x1FFF,
                    _ => (dsp.YReg >> 4) & 0xFFF,
                };
                if (instruction.Yrl != 0)
                    dsp.YReg = inputs & 0xFFFFFF;

                int shiftLow = (int)instruction.Shift & 1;
                int shiftHigh = (int)instruction.Shift >> 1;
                int shifterOutput = ((dsp.Shifted << 6) >> 6) << (shiftLow ^ shiftHigh);
                if (shiftHigh == 0)
                    shifterOutput = Math.Clamp(shifterOutput, -0x800000, 0x7FFFFF);
                shifterOutput &= 0xFFFFFF;

                if (instruction.Frcl != 0)
                    dsp.FrcReg = (ushort)(instruction.Shift == 3 ? shifterOutput & 0xFFF : shifterOutput >> 11);

                int temp = (dsp.Temp[tempReadAddress] << 8) >> 8;
                int x = instruction.Xsel != 0 ? inputs : temp;
                int product = (int)(((long)((y << 19) >> 19) * x) >> 12);
                int addend = instruction.Bsel != 0 ? dsp.Shifted : temp;
                if (instruction.Negb != 0)
                    addend = -addend;
                if (instruction.Zero != 0)
                    addend = 0;
                dsp.Shifted = (product + addend) & 0x3FFFFFF;

                if (instruction.Ewt != 0)
                    dsp.Efreg[instruction.Ewa] = (short)(shifterOutput >> 8);
                if (instruction.Twt != 0)
                    dsp.Temp[tempWriteAddress] = shifterOutput;
                if (instruction.Iwt != 0)
                    dsp.Mems[instruction.Iwa] = (int)dsp.MrdValue;

                if (dsp.NeedRead != 0)
                {
                    ushort data = dsp.IoAddr < soundRam.Length ? soundRam[(int)dsp.IoAddr] : (ushort)0;
                    dsp.MrdValue = dsp.NeedRead == 2 ? (uint)data << 8 : (uint)FloatToInt(data);
                    dsp.NeedRead = 0;
                }
                else if (dsp.NeedWrite != 0)
                {
                    if (dsp.IoAddr < soundRam.Length)
                        soundRam[(int)dsp.IoAddr] = dsp.WriteData;
                    dsp.NeedWrite = 0;
                }

                ushort address = (ushort)(dsp.Madrs[instruction.Masa] + instruction.Nxadr);
                if (instruction.Adreb != 0)
                    address = (ushort)(address + ((dsp.AdrsReg << 20) >> 20));
                if (instruction.Table == 0)
                {
                    address = (ushort)(address + dsp.MdecCt);
                    address &= (ushort)((0x2000 << dsp.Rbl) - 1);
                }
                dsp.IoAddr = (uint)(address + (dsp.Rbp << 12)) & 0x7FFFF;

                if (instruction.Mrd != 0)
                    dsp.NeedRead = 1 + (int)instruction.Nofl;
                if (instruction.Mwt != 0)
                {
                    dsp.NeedWrite = 1;
                    dsp.WriteData = instruction.Nofl != 0
                        ? (ushort)(shifterOutput >> 8)
                        : (ushort)IntToFloat((uint)shifterOutput);
                }

                if (instruction.Adrl != 0)
                {
                    dsp.AdrsReg = (ushort)(instruction.Shift == 3
                        ? shifterOutput >> 12
                        : (inputs >> 16) & 0xFFF);
                }
            }
        }

        internal void Execute()
        {
            Span<ushort> soundRam = MemoryMarshal.Cast<byte, ushort>(_soundRam.Span);
            for (int i = 0; i < 128; i++)
            {
                ref readonly Scsp.Dsp.Instruction instruction = ref _decodedProgram[i];
                ExecuteInstruction(_dsp, in instruction, soundRam);
            }

            if (_dsp.MdecCt == 0)
                _dsp.MdecCt = 0x2000u << _dsp.Rbl;
            _dsp.MdecCt--;

            for (int i = 0; i < 16; i++)
                _dsp.Mixs[i] = 0;
        }

    }
}
