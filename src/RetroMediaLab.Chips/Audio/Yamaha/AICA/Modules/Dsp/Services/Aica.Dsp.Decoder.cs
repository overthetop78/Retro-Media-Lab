namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private static void DecodeInstruction(uint* instruction, out Instruction decoded)
    {
        uint temporaryWord = instruction[0];
        uint inputWord = instruction[1];
        uint operationWord = instruction[2];
        uint addressWord = instruction[3];
        decoded.IsZero = temporaryWord == 0 && inputWord == 0 && operationWord == 0 && addressWord == 0;
        decoded.TRA = (byte)((temporaryWord >> TemporaryReadShift) & DspTemporaryAddressMask);
        decoded.TWT = (temporaryWord & TemporaryWriteMask) != 0;
        decoded.TWA = (byte)((temporaryWord >> TemporaryWriteShift) & DspTemporaryAddressMask);

        decoded.XSEL = (inputWord & InputSelectXMask) != 0;
        decoded.YSEL = (byte)((inputWord >> InputSelectYShift) & SelectionMask);
        decoded.IRA = (byte)((inputWord >> InputReadShift) & InputReadMask);
        decoded.IWT = (inputWord & InputWriteMask) != 0;
        decoded.IWA = (byte)((inputWord >> InputWriteShift) & DspMemoryInputLast);

        decoded.TABLE = (operationWord & OperationTableMask) != 0;
        decoded.MWT = (operationWord & MemoryWriteMask) != 0;
        decoded.MRD = (operationWord & MemoryReadMask) != 0;
        decoded.EWT = (operationWord & EffectWriteMask) != 0;
        decoded.EWA = (byte)((operationWord >> EffectAddressShift) & EffectAddressMask);
        decoded.ADRL = (operationWord & LoadAddressMask) != 0;
        decoded.FRCL = (operationWord & LoadFractionMask) != 0;
        decoded.SHIFT = (byte)((operationWord >> ShiftSelectionShift) & SelectionMask);
        decoded.YRL = (operationWord & LoadYMask) != 0;
        decoded.NEGB = (operationWord & NegateBMask) != 0;
        decoded.ZERO = (operationWord & ZeroBMask) != 0;
        decoded.BSEL = (operationWord & SelectBMask) != 0;

        decoded.NOFL = (addressWord & MemoryNoFloatMask) != 0;
        decoded.MASA = (byte)((addressWord >> MemoryAddressShift) & MemoryAddressMask);
        decoded.ADREB = (addressWord & MemoryAddAddressMask) != 0;
        decoded.NXADR = (addressWord & MemoryNextAddressMask) != 0;
    }
    private void DecodeProgram()
    {
        uint* program = _aica.Memory.DspData->MPRO;
        for (int step = 0; step < DspProgramSteps; step++)
            DecodeInstruction(program + step * DspInstructionWords, out DecodedProgram[step]);
    }

}
