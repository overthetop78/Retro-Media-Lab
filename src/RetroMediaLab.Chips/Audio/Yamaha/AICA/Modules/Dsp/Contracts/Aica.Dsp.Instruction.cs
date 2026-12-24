namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.Dsp;

internal sealed unsafe partial class AicaDsp
{
    private struct Instruction
    {
        internal bool IsZero;
        internal byte TRA;
        internal bool TWT;
        internal byte TWA;
        internal bool XSEL;
        internal byte YSEL;
        internal byte IRA;
        internal bool IWT;
        internal byte IWA;
        internal bool EWT;
        internal byte EWA;
        internal bool ADRL;
        internal bool FRCL;
        internal byte SHIFT;
        internal bool YRL;
        internal bool NEGB;
        internal bool ZERO;
        internal bool BSEL;
        internal bool NOFL;
        internal bool TABLE;
        internal bool MWT;
        internal bool MRD;
        internal byte MASA;
        internal bool ADREB;
        internal bool NXADR;
    }
}
