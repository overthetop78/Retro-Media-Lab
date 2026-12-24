using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

[StructLayout(LayoutKind.Sequential, Size = 0x15C8)]
internal unsafe struct AicaDspData
{
    internal fixed uint COEF[128];
    internal fixed uint MADRS[64];
    private fixed byte _pad0[0x100];
    internal fixed uint MPRO[128 * 4];
    private fixed byte _pad1[0x400];
    // TEMP/MEMS/MIXS MMIO is decoded against DspState, not this register backing.
    private fixed byte _stateRegisterWindow[0x580];
    internal fixed uint EFREG[16];
    internal fixed uint EXTS[2];
}
