namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private void RunInterpreterStep()
    {
        var state = (DspState*)StateAddress;
        if (state->Stopped)
            return;

        AicaDspData* data = _aica.Memory.DspData;
        byte* ram = _aica.Port.Ram;
        uint ramMask = _aica.Port.RamMask;
        uint mdec = state->MDEC_CT;
        uint rbl = state->RBL;
        uint rbp = state->RBP;

        int accumulator = 0;
        int shifted = 0;
        int x = 0;
        int y = 0;
        int b = 0;
        int inputs = 0;
        Span<int> memoryValues = stackalloc int[DspMemoryPipelineLength];
        memoryValues.Clear();
        int fractionRegister = 0;
        int yRegister = 0;
        uint addressRegister = 0;

        for (int step = 0; step < DspProgramSteps; ++step)
        {
            ref readonly Instruction op = ref DecodedProgram[step];

            if (op.IsZero)
            {
                x = state->TEMP[mdec & DspTemporaryAddressMask];
                y = fractionRegister;
                accumulator = unchecked((int)(((long)x * y >> (int)DspProductFractionBits) + x));
                continue;
            }

            uint temporaryReadAddress = op.TRA;
            bool writeTemporary = op.TWT;

            bool selectX = op.XSEL;
            uint selectY = op.YSEL;
            uint inputReadAddress = op.IRA;
            bool writeInput = op.IWT;

            bool writeEffect = op.EWT;
            bool loadAddress = op.ADRL;
            bool loadFraction = op.FRCL;
            uint shift = op.SHIFT;
            bool loadY = op.YRL;
            bool negateB = op.NEGB;
            bool zero = op.ZERO;
            bool selectB = op.BSEL;

            uint coefficient = (uint)step;

            if (inputReadAddress <= DspMemoryInputLast)
                inputs = state->MEMS[inputReadAddress];
            else if (inputReadAddress <= DspMixedInputLast)
                inputs = state->MIXS[inputReadAddress - DspMixedInputFirst] << (int)DspMixedInputShift;
            else if (inputReadAddress <= DspExternalInputLast)
                inputs = unchecked((int)(data->EXTS[inputReadAddress - DspExternalInputFirst] << (int)DspExternalInputShift));
            else
                inputs = 0;

            if (writeInput)
            {
                uint inputWriteAddress = op.IWA;
                state->MEMS[inputWriteAddress] = memoryValues[step & DspMemoryPipelineMask];
            }

            if (!zero)
            {
                if (selectB)
                    b = accumulator;
                else
                    b = state->TEMP[(temporaryReadAddress + mdec) & DspTemporaryAddressMask];
                if (negateB)
                    b = unchecked(-b);
            }
            else
            {
                b = 0;
            }

            if (selectX)
                x = inputs;
            else
                x = state->TEMP[(temporaryReadAddress + mdec) & DspTemporaryAddressMask];

            if (selectY == DspYFromFraction)
                y = fractionRegister;
            else if (selectY == DspYFromCoefficient)
                y = unchecked((short)data->COEF[coefficient]) >> (int)DspCoefficientShift;
            else if (selectY == DspYFromRegisterHigh)
                y = yRegister >> (int)DspYRegisterHighShift;
            else if (selectY == DspYFromRegisterLow)
                y = (yRegister >> (int)DspYRegisterLowShift) & (int)DspFractionMask;

            if (loadY)
                yRegister = inputs;

            if (shift == DspShiftPassSaturated || shift == DspShiftPass)
                shifted = accumulator;
            else
                shifted = accumulator << 1;

            if (shift < DspShiftDouble)
                shifted = Math.Min(Math.Max(shifted, DspSampleMinimum), DspSampleMaximum);

            accumulator = unchecked((int)(((long)x * y >> (int)DspProductFractionBits) + b));

            if (writeTemporary)
            {
                uint temporaryWriteAddress = op.TWA;
                state->TEMP[(temporaryWriteAddress + mdec) & DspTemporaryAddressMask] = shifted;
            }

            if (loadFraction)
            {
                if (shift == DspShiftPass)
                    fractionRegister = shifted & (int)DspFractionMask;
                else
                    fractionRegister = shifted >> (int)DspYRegisterHighShift;
            }

            if ((step & 1) != 0)
            {
                bool writeMemory = op.MWT;
                bool readMemory = op.MRD;

                if (readMemory || writeMemory)
                {
                    bool table = op.TABLE;
                    uint memoryAddressSelection = op.MASA;
                    bool addAddressRegister = op.ADREB;
                    bool nextAddress = op.NXADR;

                    uint address = data->MADRS[memoryAddressSelection];
                    if (addAddressRegister)
                        address += addressRegister & DspAddressOffsetMask;
                    if (nextAddress)
                        address++;
                    if (!table)
                    {
                        address += mdec;
                        address &= rbl;
                    }
                    else
                        address &= ushort.MaxValue;

                    address <<= 1;
                    address += rbp;
                    bool noFloat = op.NOFL;
                    ushort* memory = (ushort*)(ram + (address & ramMask));
                    if (readMemory)
                    {
                        ushort raw = *memory;
                        memoryValues[(step + DspMemoryReadDelay) & DspMemoryPipelineMask] = noFloat ? unchecked((short)raw) << (int)DspSampleWordShift : Unpack(raw);
                    }
                    if (writeMemory)
                        *memory = noFloat ? unchecked((ushort)(shifted >> (int)DspSampleWordShift)) : Pack(shifted);
                }
            }

            if (loadAddress)
            {
                if (shift == DspShiftPass)
                    addressRegister = unchecked((uint)(shifted >> (int)DspAddressFromShiftedShift));
                else
                    addressRegister = unchecked((uint)(inputs >> (int)DspAddressFromInputShift));
            }

            if (writeEffect)
            {
                uint effectWriteAddress = op.EWA;
                data->EFREG[effectWriteAddress] = unchecked((uint)(shifted >> (int)DspEffectShift));
            }
        }
        --state->MDEC_CT;
        if (state->MDEC_CT == 0)
            state->MDEC_CT = state->RBL + 1;
    }
}
