using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        // Mednafen scsp.inc, RunDSP.
        private void ExecuteInterpreter()
        {
            Span<ushort> soundRam = MemoryMarshal.Cast<byte, ushort>(_soundRam.Span);
            DspState dsp = _dsp;
            int inputRegister = dsp.Inputs;
            int shiftRegister = dsp.Shifted;
            int yRegister = dsp.YReg;
            ushort fractionRegister = dsp.FrcReg;
            ushort addressRegister = dsp.AdrsReg;
            uint readValue = dsp.MrdValue;
            int readPending = dsp.NeedRead;
            int writePending = dsp.NeedWrite;
            uint ioAddress = dsp.IoAddr;
            ushort writeValue = dsp.WriteData;
            var tempMemory = dsp.Temp;
            var memsMemory = dsp.Mems;
            var mixMemory = dsp.Mixs;
            var externalInputs = dsp.Exts;
            var coefficients = dsp.Coef;
            var memoryAddresses = dsp.Madrs;
            var effectOutputs = dsp.Efreg;
            for (int i = 0; i < ProgramStepCount; i++)
            {
                ref readonly Scsp.Dsp.Instruction instruction = ref _decodedProgram[i];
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
                                inputRegister = externalInputs[inputAddress & 1] << 8;
                        }
                        else
                        {
                            inputRegister = mixMemory[inputAddress & 0xF] << 4;
                        }
                    }
                    else
                    {
                        inputRegister = memsMemory[inputAddress & 0x1F];
                    }

                    int inputs = (inputRegister << 8) >> 8;
                    int y = instruction.Ysel switch
                    {
                        0 => fractionRegister,
                        1 => coefficients[instruction.Coef],
                        2 => (yRegister >> 11) & 0x1FFF,
                        _ => (yRegister >> 4) & 0xFFF,
                    };
                    if (instruction.Yrl != 0)
                        yRegister = inputs & 0xFFFFFF;

                    int shiftLow = (int)instruction.Shift & 1;
                    int shiftHigh = (int)instruction.Shift >> 1;
                    int shifterOutput = ((shiftRegister << 6) >> 6) << (shiftLow ^ shiftHigh);
                    if (shiftHigh == 0)
                        shifterOutput = Math.Clamp(shifterOutput, -0x800000, 0x7FFFFF);
                    shifterOutput &= 0xFFFFFF;

                    if (instruction.Frcl != 0)
                        fractionRegister = (ushort)(instruction.Shift == 3 ? shifterOutput & 0xFFF : shifterOutput >> 11);

                    int temp = (tempMemory[tempReadAddress] << 8) >> 8;
                    int x = instruction.Xsel != 0 ? inputs : temp;
                    int product = (int)(((long)((y << 19) >> 19) * x) >> 12);
                    int addend = instruction.Bsel != 0 ? shiftRegister : temp;
                    if (instruction.Negb != 0)
                        addend = -addend;
                    if (instruction.Zero != 0)
                        addend = 0;
                    shiftRegister = (product + addend) & 0x3FFFFFF;

                    if (instruction.Ewt != 0)
                        effectOutputs[instruction.Ewa] = (short)(shifterOutput >> 8);
                    if (instruction.Twt != 0)
                        tempMemory[tempWriteAddress] = shifterOutput;
                    if (instruction.Iwt != 0)
                        memsMemory[instruction.Iwa] = (int)readValue;

                    if (readPending != 0)
                    {
                        ushort data = ioAddress < soundRam.Length ? soundRam[(int)ioAddress] : (ushort)0;
                        readValue = readPending == 2 ? (uint)data << 8 : (uint)FloatToInt(data);
                        readPending = 0;
                    }
                    else if (writePending != 0)
                    {
                        if (ioAddress < soundRam.Length)
                            soundRam[(int)ioAddress] = writeValue;
                        writePending = 0;
                    }

                    ushort address = (ushort)(memoryAddresses[instruction.Masa] + instruction.Nxadr);
                    if (instruction.Adreb != 0)
                        address = (ushort)(address + ((addressRegister << 20) >> 20));
                    if (instruction.Table == 0)
                    {
                        address = (ushort)(address + dsp.MdecCt);
                        address &= (ushort)((0x2000 << dsp.Rbl) - 1);
                    }
                    ioAddress = (uint)(address + (dsp.Rbp << 12)) & 0x7FFFF;

                    if (instruction.Mrd != 0)
                        readPending = 1 + (int)instruction.Nofl;
                    if (instruction.Mwt != 0)
                    {
                        writePending = 1;
                        writeValue = instruction.Nofl != 0
                            ? (ushort)(shifterOutput >> 8)
                            : (ushort)IntToFloat((uint)shifterOutput);
                    }

                    if (instruction.Adrl != 0)
                    {
                        addressRegister = (ushort)(instruction.Shift == 3
                            ? shifterOutput >> 12
                            : (inputs >> 16) & 0xFFF);
                    }

                }
            }

            dsp.Inputs = inputRegister;
            dsp.Shifted = shiftRegister;
            dsp.YReg = yRegister;
            dsp.FrcReg = fractionRegister;
            dsp.AdrsReg = addressRegister;
            dsp.MrdValue = readValue;
            dsp.NeedRead = readPending;
            dsp.NeedWrite = writePending;
            dsp.IoAddr = ioAddress;
            dsp.WriteData = writeValue;

            if (_dsp.MdecCt == 0)
                _dsp.MdecCt = 0x2000u << _dsp.Rbl;
            _dsp.MdecCt--;

            for (int i = 0; i < MixRegisterCount; i++)
                _dsp.Mixs[i] = 0;
        }

    }
}
