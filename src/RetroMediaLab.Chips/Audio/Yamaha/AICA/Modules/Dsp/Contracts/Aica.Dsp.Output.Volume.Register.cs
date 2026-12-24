using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

[StructLayout(LayoutKind.Explicit, Size = 4)]
internal struct AicaDspOutputVolumeRegister
{
    [FieldOffset(0x0)] private uint _word000;

    internal readonly uint EFPAN => _word000 & 0x1Fu;
    internal readonly uint EFSDL => (_word000 >> 8) & 0xFu;
}
