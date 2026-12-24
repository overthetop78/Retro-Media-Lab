
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private static readonly Patch[] Ds1001InstrumentPatches =
        [
            CreatePatch([5, 0, 0, 6, 0, 0, 0, 0, 0, 1, 0, 0, 3, 1, 0, 0, 14, 8, 8, 1, 4, 2, 2, 7]),
        CreatePatch([20, 0, 1, 5, 0, 0, 0, 1, 0, 0, 1, 0, 3, 1, 0, 0, 13, 15, 8, 6, 2, 1, 3, 2]),
        CreatePatch([8, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 15, 11, 10, 2, 2, 1, 0, 2]),
        CreatePatch([12, 0, 0, 7, 0, 0, 0, 1, 1, 1, 1, 0, 1, 1, 0, 0, 10, 6, 8, 4, 6, 2, 1, 7]),
        CreatePatch([30, 0, 0, 6, 0, 0, 0, 0, 1, 1, 1, 0, 2, 1, 0, 0, 14, 7, 1, 6, 0, 2, 1, 8]),
        CreatePatch([6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 1, 0, 0, 10, 14, 3, 2, 15, 15, 4, 4]),
        CreatePatch([29, 0, 0, 7, 0, 0, 0, 1, 1, 1, 0, 0, 1, 1, 0, 0, 8, 8, 2, 1, 1, 0, 1, 7]),
        CreatePatch([34, 1, 0, 7, 0, 0, 0, 0, 1, 1, 0, 0, 3, 1, 0, 0, 10, 7, 2, 2, 0, 1, 1, 7]),
        CreatePatch([37, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 1, 5, 1, 0, 0, 4, 7, 0, 3, 7, 0, 2, 1]),
        CreatePatch([15, 0, 1, 7, 1, 0, 0, 0, 1, 0, 1, 0, 5, 1, 0, 0, 10, 10, 8, 5, 5, 0, 1, 2]),
        CreatePatch([36, 0, 0, 7, 0, 1, 0, 1, 0, 0, 1, 0, 7, 1, 0, 0, 15, 15, 8, 8, 2, 1, 2, 2]),
        CreatePatch([17, 0, 0, 6, 0, 0, 1, 0, 1, 1, 1, 0, 1, 3, 0, 0, 6, 7, 5, 4, 1, 1, 8, 6]),
        CreatePatch([19, 0, 0, 5, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3, 0, 12, 9, 9, 5, 0, 0, 3, 2]),
        CreatePatch([12, 0, 0, 0, 0, 0, 1, 1, 1, 1, 0, 0, 1, 3, 0, 0, 9, 12, 4, 0, 3, 15, 3, 6]),
        CreatePatch([13, 0, 0, 0, 0, 0, 0, 1, 1, 1, 0, 1, 1, 2, 0, 0, 12, 13, 1, 5, 5, 0, 6, 6]),
        CreatePatch([24, 0, 1, 7, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 13, 0, 15, 0, 6, 0, 10, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 12, 0, 8, 0, 10, 0, 7, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 5, 0, 0, 0, 15, 0, 8, 0, 5, 0, 9, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 15, 0, 8, 0, 6, 0, 13]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 13, 0, 8, 0, 6, 0, 8]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 10, 0, 10, 0, 5, 0, 5]),
    ];
        private static readonly Patch[] Ym2413InstrumentPatches =
        [
            DecodeInstrument(InstrumentRom.AsSpan(8, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(16, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(24, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(32, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(40, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(48, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(56, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(64, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(72, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(80, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(88, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(96, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(104, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(112, InstrumentRomBytes)),
        DecodeInstrument(InstrumentRom.AsSpan(120, InstrumentRomBytes)),
        CreatePatch([24, 0, 1, 7, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 13, 0, 15, 0, 6, 0, 10, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 12, 0, 8, 0, 10, 0, 7, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 5, 0, 0, 0, 15, 0, 8, 0, 5, 0, 9, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 15, 0, 8, 0, 6, 0, 13]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 13, 0, 8, 0, 4, 0, 8]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 10, 0, 10, 0, 5, 0, 5]),
    ];
    }
}
