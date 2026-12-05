using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

[StructLayout(LayoutKind.Explicit, Size = 4)]
internal struct AicaInterruptInfo
{
    [FieldOffset(0)] internal uint Full;
    [FieldOffset(0x0)] private uint _word000;

    internal uint INTON { readonly get => _word000 & 0x1u; set => _word000 = (_word000 & ~0x1u) | (value & 0x1u); }
    internal uint MIDI_IN { readonly get => (_word000 >> 3) & 0x1u; set => _word000 = (_word000 & ~0x8u) | ((value & 0x1u) << 3); }
    internal uint DMA_END { readonly get => (_word000 >> 4) & 0x1u; set => _word000 = (_word000 & ~0x10u) | ((value & 0x1u) << 4); }
    internal uint SCPU { readonly get => (_word000 >> 5) & 0x1u; set => _word000 = (_word000 & ~0x20u) | ((value & 0x1u) << 5); }
    internal uint TimerA { readonly get => (_word000 >> 6) & 0x1u; set => _word000 = (_word000 & ~0x40u) | ((value & 0x1u) << 6); }
    internal uint TimerB { readonly get => (_word000 >> 7) & 0x1u; set => _word000 = (_word000 & ~0x80u) | ((value & 0x1u) << 7); }
    internal uint TimerC { readonly get => (_word000 >> 8) & 0x1u; set => _word000 = (_word000 & ~0x100u) | ((value & 0x1u) << 8); }
    internal uint MIDI_OUT { readonly get => (_word000 >> 9) & 0x1u; set => _word000 = (_word000 & ~0x200u) | ((value & 0x1u) << 9); }
    internal uint SAMPLE_DONE { readonly get => (_word000 >> 10) & 0x1u; set => _word000 = (_word000 & ~0x400u) | ((value & 0x1u) << 10); }
}
