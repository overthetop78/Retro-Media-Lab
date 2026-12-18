using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7JitConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private static Span<uint> PortableWords => MemoryMarshal.Cast<ulong, uint>(RegisterStorage.AsSpan());
    private static ref uint PortableWord(int word) => ref PortableWords[word];
    private static J.Key GetPortableKey()
    {
        Span<ulong> wide = RegisterStorage;
        wide[N.ModeWord / 2] = PortableWord(N.PointWord)
            | ((ulong)PortableWord(N.OpcodeWord) << N.PointBits);
        wide[N.VariantWord / 2] = unchecked((uint)ArmMode);
        return new(PortableWord(N.FetchWord), wide[N.ModeWord / 2], wide[N.VariantWord / 2]);
    }
}
