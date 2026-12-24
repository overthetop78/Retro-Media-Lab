namespace RetroMediaLab.Chips.Audio.Yamaha.YM2413;

public sealed partial class Ym2413
{
    public sealed partial class Cycle
    {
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
            for (int i = 0; i < InstrumentOperatorCount; i++)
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
