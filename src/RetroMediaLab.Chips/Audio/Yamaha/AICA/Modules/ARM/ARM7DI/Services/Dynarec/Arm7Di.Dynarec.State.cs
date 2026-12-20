using System.Runtime.InteropServices;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private static Span<uint> PortableWords => MemoryMarshal.Cast<ulong, uint>(RegisterStorage.AsSpan());
    private static ref uint PortableWord(int word) => ref PortableWords[word];
    private static JitApi.Key GetPortableKey()
    {
        Span<ulong> wide = RegisterStorage;
        wide[Arm7JitConstants.ModeWord / 2] = PortableWord(Arm7JitConstants.PointWord)
            | ((ulong)PortableWord(Arm7JitConstants.OpcodeWord) << Arm7JitConstants.PointBits);
        wide[Arm7JitConstants.VariantWord / 2] = unchecked((uint)ArmMode);
        return new(PortableWord(Arm7JitConstants.FetchWord), wide[Arm7JitConstants.ModeWord / 2], wide[Arm7JitConstants.VariantWord / 2]);
    }
}
