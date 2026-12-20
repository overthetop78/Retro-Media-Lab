using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private static readonly uint[] AsciiMultiplyAdjustReciprocals = CreateAsciiMultiplyAdjustReciprocals();

    private static uint[] CreateAsciiMultiplyAdjustReciprocals()
    {
        var table = new uint[checked((int)Cpu80186CompilationConstants.ByteMask + 1)];
        for (uint radix = 1; radix < table.Length; radix++)
            table[radix] = (Cpu80186CompilationConstants.AsciiReciprocalScale + radix - 1) / radix;
        return table;
    }
}
