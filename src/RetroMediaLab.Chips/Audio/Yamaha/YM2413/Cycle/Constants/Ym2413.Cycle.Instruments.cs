
namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
        private static readonly Patch[] patch_ds1001 =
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
        private static readonly Patch[] patch_ym2413 =
        [
            DecodeInstrument(InstrumentRom.AsSpan(8, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(16, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(24, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(32, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(40, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(48, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(56, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(64, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(72, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(80, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(88, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(96, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(104, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(112, 8)),
        DecodeInstrument(InstrumentRom.AsSpan(120, 8)),
        CreatePatch([24, 0, 1, 7, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 13, 0, 15, 0, 6, 0, 10, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 12, 0, 8, 0, 10, 0, 7, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 5, 0, 0, 0, 15, 0, 8, 0, 5, 0, 9, 0]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 15, 0, 8, 0, 6, 0, 13]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 13, 0, 8, 0, 4, 0, 8]),
        CreatePatch([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 10, 0, 10, 0, 5, 0, 5]),
    ];
        private static Patch CreatePatch(ReadOnlySpan<byte> bytes)
        {
            Patch value = new();
            value.tl = bytes[0];
            value.dc = bytes[1];
            value.dm = bytes[2];
            value.fb = bytes[3];
            bytes.Slice(4, 2).CopyTo(value.am);
            bytes.Slice(6, 2).CopyTo(value.vib);
            bytes.Slice(8, 2).CopyTo(value.et);
            bytes.Slice(10, 2).CopyTo(value.ksr);
            bytes.Slice(12, 2).CopyTo(value.multi);
            bytes.Slice(14, 2).CopyTo(value.ksl);
            bytes.Slice(16, 2).CopyTo(value.ar);
            bytes.Slice(18, 2).CopyTo(value.dr);
            bytes.Slice(20, 2).CopyTo(value.sl);
            bytes.Slice(22, 2).CopyTo(value.rr);
            return value;
        }

        private static Patch DecodeInstrument(ReadOnlySpan<byte> rom)
        {
            Patch value = new()
            {
                tl = (byte)(rom[2] & 63),
                dc = (byte)((rom[3] >> 4) & 1),
                dm = (byte)((rom[3] >> 3) & 1),
                fb = (byte)(rom[3] & 7)
            };
            for (int i = 0; i < 2; i++)
            {
                value.am[i] = (byte)(rom[i] >> 7); value.vib[i] = (byte)((rom[i] >> 6) & 1);
                value.et[i] = (byte)((rom[i] >> 5) & 1); value.ksr[i] = (byte)((rom[i] >> 4) & 1);
                value.multi[i] = (byte)(rom[i] & 15); value.ksl[i] = (byte)(rom[i + 2] >> 6);
                value.ar[i] = (byte)(rom[i + 4] >> 4); value.dr[i] = (byte)(rom[i + 4] & 15);
                value.sl[i] = (byte)(rom[i + 6] >> 4); value.rr[i] = (byte)(rom[i + 6] & 15);
            }
            return value;
        }
    }
}
