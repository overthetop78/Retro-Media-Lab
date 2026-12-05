using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Instruction
    {
        internal bool IsZero;
        internal byte TRA;
        [MarshalAs(UnmanagedType.U1)]
        internal bool TWT;
        internal byte TWA;

        [MarshalAs(UnmanagedType.U1)]
        internal bool XSEL;
        internal byte YSEL;
        internal byte IRA;
        [MarshalAs(UnmanagedType.U1)]
        internal bool IWT;
        internal byte IWA;

        [MarshalAs(UnmanagedType.U1)]
        internal bool EWT;
        internal byte EWA;
        [MarshalAs(UnmanagedType.U1)]
        internal bool ADRL;
        [MarshalAs(UnmanagedType.U1)]
        internal bool FRCL;
        internal byte SHIFT;
        [MarshalAs(UnmanagedType.U1)]
        internal bool YRL;
        [MarshalAs(UnmanagedType.U1)]
        internal bool NEGB;
        [MarshalAs(UnmanagedType.U1)]
        internal bool ZERO;
        [MarshalAs(UnmanagedType.U1)]
        internal bool BSEL;

        [MarshalAs(UnmanagedType.U1)]
        internal bool NOFL;
        [MarshalAs(UnmanagedType.U1)]
        internal bool TABLE;
        [MarshalAs(UnmanagedType.U1)]
        internal bool MWT;
        [MarshalAs(UnmanagedType.U1)]
        internal bool MRD;
        internal byte MASA;
        [MarshalAs(UnmanagedType.U1)]
        internal bool ADREB;
        [MarshalAs(UnmanagedType.U1)]
        internal bool NXADR;
    }
}
