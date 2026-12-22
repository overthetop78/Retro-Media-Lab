using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private Span<uint> PortableWords => MemoryMarshal.Cast<ulong, uint>(RegisterStorage.AsSpan());
    private ref uint PortableWord(int word) => ref PortableWords[word];
    private Dynarec.TranslationLocation GetPortableKey()
    {
        Span<ulong> wide = RegisterStorage;
        uint point = PortableWord(Arm7DiCompilationConstants.PointWord);
        wide[Arm7DiCompilationConstants.ModeWord / 2] = point |
            (point == (uint)Arm7DiCompilationConstants.Point.Execute ? 0 :
                (ulong)PortableWord(Arm7DiCompilationConstants.OpcodeWord) << Arm7DiCompilationConstants.PointBits);
        wide[Arm7DiCompilationConstants.VariantWord / 2] = unchecked((uint)ArmMode);
        return new(PortableWord(Arm7DiCompilationConstants.FetchWord), wide[Arm7DiCompilationConstants.ModeWord / 2], wide[Arm7DiCompilationConstants.VariantWord / 2], 0);
    }
}
