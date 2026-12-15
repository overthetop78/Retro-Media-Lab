using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    private void RenderLine(uint bufferIndex, uint width)
    {
        unchecked
        {
            byte pixel_in = default;
            byte pixel_out = default;
            ushort stamp_data = default;
            uint stamp_index = default;
            uint stamp_mask = unchecked((uint)((((unchecked((int)(_registers[((88 >> 1))].Low)) & 2) != 0) ? 2044 : 2047)));
            uint xpos = unchecked((uint)((unchecked((int)((_graphicsState.TracePointer++)[0])) << 8)));
            uint ypos = unchecked((uint)((unchecked((int)((_graphicsState.TracePointer++)[0])) << 8)));
            uint xoffset = unchecked((uint)(unchecked((short)((_graphicsState.TracePointer++)[0]))));
            uint yoffset = unchecked((uint)(unchecked((short)((_graphicsState.TracePointer++)[0]))));
            if (_graphicsState.TracePointer.Same((new ArrayPointer<byte>(_wordRam2M) + 262144).Cast<ushort>()))
            {
                _graphicsState.TracePointer = new ArrayPointer<byte>(_wordRam2M).Cast<ushort>();
            }

            while (((width--) != 0))
            {
                if (((unchecked((int)(_registers[((88 >> 1))].Low)) & 1) != 0))
                {
                    xpos &= _graphicsState.DotMask;
                    ypos &= _graphicsState.DotMask;
                }
                else
                {
                    xpos &= unchecked((uint)(16777215));
                    ypos &= unchecked((uint)(16777215));
                }

                if ((((xpos | ypos) & (~_graphicsState.DotMask)) != 0))
                {
                    pixel_out = unchecked((byte)(0));
                }
                else
                {
                    stamp_data = _graphicsState.MapPointer[(int)(((xpos >> unchecked((int)(_graphicsState.StampShift))) | ((ypos >> unchecked((int)(_graphicsState.StampShift))) << unchecked((int)(_graphicsState.MapShift)))))];
                    stamp_index = ((unchecked((uint)(stamp_data)) & stamp_mask) << 8);
                    if ((stamp_index != 0))
                    {
                        stamp_data = unchecked((ushort)(((unchecked((int)(stamp_data)) >> 13) & 7)));
                        stamp_index |= unchecked((uint)((unchecked((int)(StampCellTable[(int)(((unchecked((uint)((unchecked((int)(stamp_data)) | ((unchecked((int)(_registers[((88 >> 1))].Low)) & 2) << 2)))) | ((ypos >> 8) & unchecked((uint)(192)))) | ((xpos >> 10) & unchecked((uint)(48)))))])) << 6)));
                        stamp_index |= unchecked((uint)(StampPixelTable[(int)(((unchecked((uint)(stamp_data)) | ((xpos >> 8) & unchecked((uint)(56)))) | ((ypos >> 5) & unchecked((uint)(448)))))]));
                        pixel_out = _wordRam2M[(int)(((stamp_index >> 1) ^ unchecked((uint)(1))))];
                        if (((stamp_index & unchecked((uint)(1))) != 0))
                        {
                            pixel_out &= unchecked((byte)(15));
                        }
                        else
                        {
                            pixel_out >>= 4;
                        }
                    }
                    else
                    {
                        pixel_out = unchecked((byte)(0));
                    }
                }

                pixel_in = _wordRam2M[(int)((((bufferIndex >> 1) & unchecked((uint)(262143))) ^ unchecked((uint)(1))))];
                if (((bufferIndex & unchecked((uint)(1))) != 0))
                {
                    pixel_out |= unchecked((byte)((unchecked((int)(pixel_in)) & 240)));
                }
                else
                {
                    pixel_out = unchecked((byte)(((unchecked((int)(pixel_out)) << 4) | (unchecked((int)(pixel_in)) & 15))));
                }

                pixel_out = PixelPriorityTable[((((((unchecked((int)(_registers[(int)((2 >> 1))].Word)) >> 3) & 3) * 65536) + (unchecked((int)(pixel_in)) * 256)) + unchecked((int)(pixel_out))))];
                _wordRam2M[(int)((((bufferIndex >> 1) & unchecked((uint)(262143))) ^ unchecked((uint)(1))))] = unchecked((byte)((unchecked((int)(pixel_out)) & 255)));
                if (((bufferIndex & unchecked((uint)(7))) != unchecked((uint)(7))))
                {
                    bufferIndex++;
                }
                else
                {
                    bufferIndex += unchecked((uint)(_graphicsState.BufferOffset));
                }

                xpos += xoffset;
                ypos += yoffset;
            }
        }
    }
}
