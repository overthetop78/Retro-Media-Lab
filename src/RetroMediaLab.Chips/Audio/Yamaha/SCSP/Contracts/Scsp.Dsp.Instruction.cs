namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        internal readonly struct Instruction
        {
            public readonly byte Nxadr;
            public readonly byte Adreb;
            public readonly byte Masa;
            public readonly byte Nofl;
            public readonly byte Coef;
            public readonly byte Bsel;
            public readonly byte Zero;
            public readonly byte Negb;
            public readonly byte Yrl;
            public readonly byte Shift;
            public readonly byte Frcl;
            public readonly byte Adrl;
            public readonly byte Ewa;
            public readonly byte Ewt;
            public readonly byte Mrd;
            public readonly byte Mwt;
            public readonly byte Table;
            public readonly byte Iwa;
            public readonly byte Iwt;
            public readonly byte Ira;
            public readonly byte Unknown2;
            public readonly byte Ysel;
            public readonly byte Xsel;
            public readonly byte Twa;
            public readonly byte Twt;
            public readonly byte Tra;
            public readonly byte Unknown;

            public Instruction(ulong all)
            {
                Nxadr = (byte)((all >> 0) & 0x1);
                Adreb = (byte)((all >> 1) & 0x1);
                Masa = (byte)((all >> 2) & 0x1F);
                Nofl = (byte)((all >> 8) & 0x1);
                Coef = (byte)((all >> 9) & 0x3F);
                Bsel = (byte)((all >> 16) & 0x1);
                Zero = (byte)((all >> 17) & 0x1);
                Negb = (byte)((all >> 18) & 0x1);
                Yrl = (byte)((all >> 19) & 0x1);
                Shift = (byte)((all >> 20) & 0x3);
                Frcl = (byte)((all >> 22) & 0x1);
                Adrl = (byte)((all >> 23) & 0x1);
                Ewa = (byte)((all >> 24) & 0xF);
                Ewt = (byte)((all >> 28) & 0x1);
                Mrd = (byte)((all >> 29) & 0x1);
                Mwt = (byte)((all >> 30) & 0x1);
                Table = (byte)((all >> 31) & 0x1);
                Iwa = (byte)((all >> 32) & 0x1F);
                Iwt = (byte)((all >> 37) & 0x1);
                Ira = (byte)((all >> 38) & 0x3F);
                Unknown2 = (byte)((all >> 44) & 0x1);
                Ysel = (byte)((all >> 45) & 0x3);
                Xsel = (byte)((all >> 47) & 0x1);
                Twa = (byte)((all >> 48) & 0x7F);
                Twt = (byte)((all >> 55) & 0x1);
                Tra = (byte)((all >> 56) & 0x7F);
                Unknown = (byte)((all >> 63) & 0x1);
            }
        }
    }
}
