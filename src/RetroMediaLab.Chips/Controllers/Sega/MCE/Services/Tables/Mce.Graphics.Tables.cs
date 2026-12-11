using RetroMediaLab.Chips.Common.Memory;
using RetroMediaLab.Chips.Common.Registers;
using System.Buffers.Binary;

namespace RetroMediaLab.Chips.Controllers.Sega.MCE;
public sealed partial class MceGraphics
{
    private void gfx_init()
    {
        unchecked
        {
            int i = default;
            int j = default;
            ushort offset = default;
            byte mask = default;
            byte row = default;
            byte col = default;
            byte temp = default;
            ClearState();
            for (i = 0; (i < 16384); i++)
            {
                offset = unchecked((ushort)(((i & 7) << 8)));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 8) & 63) << 2))));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 3) & 31) << 11))));
                gfx.lut_offset[(int)(i)] = offset;
            }

            for (i = 16384; (i < 24576); i++)
            {
                offset = unchecked((ushort)(((i & 7) << 8)));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 7) & 63) << 2))));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 3) & 15) << 11))));
                gfx.lut_offset[(int)(i)] = offset;
            }

            for (i = 24576; (i < 28672); i++)
            {
                offset = unchecked((ushort)(((i & 7) << 8)));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 6) & 63) << 2))));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 3) & 7) << 11))));
                gfx.lut_offset[(int)(i)] = unchecked((ushort)((unchecked((int)(offset)) | 32768)));
            }

            for (i = 28672; (i < 30720); i++)
            {
                offset = unchecked((ushort)(((i & 7) << 8)));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 5) & 63) << 2))));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 3) & 3) << 11))));
                gfx.lut_offset[(int)(i)] = unchecked((ushort)((unchecked((int)(offset)) | 49152)));
            }

            for (i = 30720; (i < 32768); i++)
            {
                offset = unchecked((ushort)(((i & 7) << 8)));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 5) & 63) << 2))));
                offset = unchecked((ushort)((unchecked((int)(offset)) | (((i >> 3) & 3) << 11))));
                gfx.lut_offset[(int)(i)] = unchecked((ushort)((unchecked((int)(offset)) | 57344)));
            }

            for (i = 0; (i < 256); i++)
            {
                for (j = 0; (j < 256); j++)
                {
                    gfx.lut_prio[(int)((((0 * 65536) + (i * 256)) + j))] = unchecked((byte)(j));
                    gfx.lut_prio[(int)((((1 * 65536) + (i * 256)) + j))] = unchecked((byte)(((((i & 15) != 0) ? (i & 15) : (j & 15)) | (((i & 240) != 0) ? (i & 240) : (j & 240)))));
                    gfx.lut_prio[(int)((((2 * 65536) + (i * 256)) + j))] = unchecked((byte)(((((j & 15) != 0) ? (j & 15) : (i & 15)) | (((j & 240) != 0) ? (j & 240) : (i & 240)))));
                    gfx.lut_prio[(int)((((3 * 65536) + (i * 256)) + j))] = unchecked((byte)(i));
                }
            }

            for (i = 0; (i < 256); i++)
            {
                mask = unchecked((byte)((((i & 8) != 0) ? 3 : 1)));
                row = unchecked((byte)(((i >> 6) & unchecked((int)(mask)))));
                col = unchecked((byte)(((i >> 4) & unchecked((int)(mask)))));
                if (((i & 4) != 0))
                {
                    col = unchecked((byte)((unchecked((int)(col)) ^ unchecked((int)(mask)))));
                }

                if (((i & 2) != 0))
                {
                    col = unchecked((byte)((unchecked((int)(col)) ^ unchecked((int)(mask)))));
                    row = unchecked((byte)((unchecked((int)(row)) ^ unchecked((int)(mask)))));
                }

                if (((i & 1) != 0))
                {
                    temp = col;
                    col = unchecked((byte)((unchecked((int)(row)) ^ unchecked((int)(mask)))));
                    row = temp;
                }

                gfx.lut_cell[(int)(i)] = unchecked((byte)((unchecked((int)(row)) + (unchecked((int)(col)) * (unchecked((int)(mask)) + 1)))));
            }

            for (i = 0; (i < 512); i++)
            {
                row = unchecked((byte)(((i >> 6) & 7)));
                col = unchecked((byte)(((i >> 3) & 7)));
                if (((i & 4) != 0))
                {
                    col = unchecked((byte)((unchecked((int)(col)) ^ 7)));
                }

                if (((i & 2) != 0))
                {
                    col = unchecked((byte)((unchecked((int)(col)) ^ 7)));
                    row = unchecked((byte)((unchecked((int)(row)) ^ 7)));
                }

                if (((i & 1) != 0))
                {
                    temp = col;
                    col = unchecked((byte)((unchecked((int)(row)) ^ 7)));
                    row = temp;
                }

                gfx.lut_pixel[(int)(i)] = unchecked((byte)((unchecked((int)(col)) + (unchecked((int)(row)) * 8))));
            }
        }
    }
}
