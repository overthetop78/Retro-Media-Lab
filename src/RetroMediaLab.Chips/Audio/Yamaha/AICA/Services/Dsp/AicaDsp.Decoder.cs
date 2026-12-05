using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class AicaDsp
{
    internal static void DecodeInstruction(uint* instruction, out Instruction decoded)
    {
        decoded.IsZero = instruction[0] == 0 && instruction[1] == 0 && instruction[2] == 0 && instruction[3] == 0;
        decoded.TRA = (byte)((instruction[0] >> 9) & 0x7f);
        decoded.TWT = (instruction[0] & 0x100) != 0;
        decoded.TWA = (byte)((instruction[0] >> 1) & 0x7f);

        decoded.XSEL = (instruction[1] & 0x8000) != 0;
        decoded.YSEL = (byte)((instruction[1] >> 13) & 3);
        decoded.IRA = (byte)((instruction[1] >> 7) & 0x3f);
        decoded.IWT = (instruction[1] & 0x40) != 0;
        decoded.IWA = (byte)((instruction[1] >> 1) & 0x1f);

        decoded.TABLE = (instruction[2] & 0x8000) != 0;
        decoded.MWT = (instruction[2] & 0x4000) != 0;
        decoded.MRD = (instruction[2] & 0x2000) != 0;
        decoded.EWT = (instruction[2] & 0x1000) != 0;
        decoded.EWA = (byte)((instruction[2] >> 8) & 0xf);
        decoded.ADRL = (instruction[2] & 0x80) != 0;
        decoded.FRCL = (instruction[2] & 0x40) != 0;
        decoded.SHIFT = (byte)((instruction[2] >> 4) & 3);
        decoded.YRL = (instruction[2] & 8) != 0;
        decoded.NEGB = (instruction[2] & 4) != 0;
        decoded.ZERO = (instruction[2] & 2) != 0;
        decoded.BSEL = (instruction[2] & 1) != 0;

        decoded.NOFL = (instruction[3] & 0x8000) != 0;
        decoded.MASA = (byte)((instruction[3] >> 9) & 0x3f);
        decoded.ADREB = (instruction[3] & 0x100) != 0;
        decoded.NXADR = (instruction[3] & 0x80) != 0;
    }
}
