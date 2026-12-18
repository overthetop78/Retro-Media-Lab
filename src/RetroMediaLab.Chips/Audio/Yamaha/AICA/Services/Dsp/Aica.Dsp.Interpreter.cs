namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    private static readonly Instruction[] DecodedProgram = new Instruction[128];

    private static void DecodeProgram()
    {
        uint* program = AicaMemory.DspData->MPRO;
        for (int step = 0; step < 128; step++)
            DecodeInstruction(program + step * 4, out DecodedProgram[step]);
    }

    private static void RunInterpreterStep()
    {
        var state = (DspState*)StateAddress;
        if (state->Stopped)
            return;

        AicaDspData* data = AicaMemory.DspData;
        byte* ram = AicaInterface.Ram;
        uint ramMask = AicaInterface.RamMask;
        uint mdec = state->MDEC_CT;
        uint rbl = state->RBL;
        uint rbp = state->RBP;

        int accumulator = 0;
        int shifted = 0;
        int x = 0;
        int y = 0;
        int b = 0;
        int inputs = 0;
        Span<int> memoryValues = stackalloc int[4];
        memoryValues.Clear();
        int fractionRegister = 0;
        int yRegister = 0;
        uint addressRegister = 0;

        for (int step = 0; step < 128; ++step)
        {
            ref readonly Instruction op = ref DecodedProgram[step];

            if (op.IsZero)
            {
                x = state->TEMP[mdec & 0x7f];
                y = fractionRegister;
                accumulator = unchecked((int)(((long)x * y >> 12) + x));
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

            if (inputReadAddress <= 0x1f)
                inputs = state->MEMS[inputReadAddress];
            else if (inputReadAddress <= 0x2f)
                inputs = state->MIXS[inputReadAddress - 0x20] << 4;
            else if (inputReadAddress <= 0x31)
                inputs = unchecked((int)(data->EXTS[inputReadAddress - 0x30] << 8));
            else
                inputs = 0;

            if (writeInput)
            {
                uint inputWriteAddress = op.IWA;
                state->MEMS[inputWriteAddress] = memoryValues[step & 3];
            }

            if (!zero)
            {
                if (selectB)
                    b = accumulator;
                else
                    b = state->TEMP[(temporaryReadAddress + mdec) & 0x7f];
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
                x = state->TEMP[(temporaryReadAddress + mdec) & 0x7f];

            if (selectY == 0)
                y = fractionRegister;
            else if (selectY == 1)
                y = unchecked((short)data->COEF[coefficient]) >> 3;
            else if (selectY == 2)
                y = yRegister >> 11;
            else if (selectY == 3)
                y = (yRegister >> 4) & 0x0fff;

            if (loadY)
                yRegister = inputs;

            if (shift == 0 || shift == 3)
                shifted = accumulator;
            else
                shifted = accumulator << 1;

            if (shift < 2)
                shifted = Math.Min(Math.Max(shifted, -0x00800000), 0x007fffff);

            accumulator = unchecked((int)(((long)x * y >> 12) + b));

            if (writeTemporary)
            {
                uint temporaryWriteAddress = op.TWA;
                state->TEMP[(temporaryWriteAddress + mdec) & 0x7f] = shifted;
            }

            if (loadFraction)
            {
                if (shift == 3)
                    fractionRegister = shifted & 0x0fff;
                else
                    fractionRegister = shifted >> 11;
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
                        address += addressRegister & 0x0fff;
                    if (nextAddress)
                        address++;
                    if (!table)
                    {
                        address += mdec;
                        address &= rbl;
                    }
                    else
                        address &= 0xffff;

                    address <<= 1;
                    address += rbp;
                    bool noFloat = op.NOFL;
                    ushort* memory = (ushort*)(ram + (address & ramMask));
                    if (readMemory)
                    {
                        ushort raw = *memory;
                        memoryValues[(step + 2) & 3] = noFloat ? unchecked((short)raw) << 8 : Unpack(raw);
                    }
                    if (writeMemory)
                        *memory = noFloat ? unchecked((ushort)(shifted >> 8)) : Pack(shifted);
                }
            }

            if (loadAddress)
            {
                if (shift == 3)
                    addressRegister = unchecked((uint)(shifted >> 12));
                else
                    addressRegister = unchecked((uint)(inputs >> 16));
            }

            if (writeEffect)
            {
                uint effectWriteAddress = op.EWA;
                data->EFREG[effectWriteAddress] = unchecked((uint)(shifted >> 8));
            }
        }
        --state->MDEC_CT;
        if (state->MDEC_CT == 0)
            state->MDEC_CT = state->RBL + 1;
    }
}
