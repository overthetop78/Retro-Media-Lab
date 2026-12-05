using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static partial class Aica
{
    internal const uint SCIEB_addr = 0x289C;
    internal const uint SCIPD_addr = (0x289C+4);
    internal const uint SCIRE_addr = (0x289C+8);
    internal const uint MCIEB_addr = 0x28B4;
    internal const uint MCIPD_addr = (0x28B4+4);
    internal const uint MCIRE_addr = (0x28B4+8);
    internal const uint TIMER_A = 0x2890;
    internal const uint TIMER_B = (0x2890+4);
    internal const uint TIMER_C = (0x2890+8);
    internal const uint REG_L = (0x2D00);
    internal const uint REG_M = (0x2D04);
    internal const uint SCILV0_addr = 0x28A8;
    internal const uint SCILV1_addr = 0x28AC;
    internal const uint SCILV2_addr = 0x28B0;
}
