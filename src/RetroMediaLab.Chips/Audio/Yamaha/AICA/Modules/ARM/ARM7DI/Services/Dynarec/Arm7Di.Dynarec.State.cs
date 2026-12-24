using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private Span<uint> PortableWords => MemoryMarshal.Cast<ulong, uint>(RegisterStorage.AsSpan());
    private ref uint PortableWord(int word) => ref PortableWords[word];
    private Dynarec.TranslationLocation GetPortableKey()
    {
        Span<ulong> wide = RegisterStorage;
        uint point = PortableWord(CompilationConstants.PointWord);
        wide[CompilationConstants.ModeWord / 2] = point |
            (point == (uint)PortablePoint.Execute ? 0 :
                (ulong)PortableWord(CompilationConstants.OpcodeWord) << CompilationConstants.PointBits);
        wide[CompilationConstants.VariantWord / 2] = unchecked((uint)ArmMode);
        return new(PortableWord(CompilationConstants.FetchWord), wide[CompilationConstants.ModeWord / 2], wide[CompilationConstants.VariantWord / 2], 0);
    }
}
