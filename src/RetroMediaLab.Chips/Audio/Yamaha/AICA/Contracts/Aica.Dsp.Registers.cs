using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

[StructLayout(LayoutKind.Sequential, Size = 0x15C8)]
internal unsafe struct AicaDspData
{
    internal fixed uint COEF[128];
    internal fixed uint MADRS[64];
    private fixed byte _pad0[0x100];
    internal fixed uint MPRO[128 * 4];
    private fixed byte _pad1[0x400];
    internal AicaDspTempWords TEMP;
    internal AicaDspMemsWords MEMS;
    internal AicaDspMixsWords MIXS;
    internal fixed uint EFREG[16];
    internal fixed uint EXTS[2];
}

[StructLayout(LayoutKind.Sequential)]
internal struct AicaDspMemoryWord
{
    internal uint l;
    internal uint h;
}

[InlineArray(128)]
internal struct AicaDspTempWords
{
    private AicaDspMemoryWord _element0;
}

[InlineArray(32)]
internal struct AicaDspMemsWords
{
    private AicaDspMemoryWord _element0;
}

[InlineArray(16)]
internal struct AicaDspMixsWords
{
    private AicaDspMemoryWord _element0;
}

[StructLayout(LayoutKind.Explicit, Size = 4)]
internal struct AicaDspOutputVolumeRegister
{
    [FieldOffset(0x0)] private uint _word000;

    internal uint EFPAN { readonly get => _word000 & 0x1Fu; set => _word000 = (_word000 & ~0x1Fu) | (value & 0x1Fu); }
    internal uint EFSDL { readonly get => (_word000 >> 8) & 0xFu; set => _word000 = (_word000 & ~0xF00u) | ((value & 0xFu) << 8); }
}
