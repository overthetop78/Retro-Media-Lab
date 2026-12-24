using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private sealed partial class PortableEmitter
    {
        private readonly Dynarec.RegionBuilder _builder;
        private readonly Dynarec.TranslationLocation _key;
        private readonly ulong _generation;
        private readonly int _entry;
        private int _step;
    }
}
