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
            int control = _registers[GraphicsControlRegister].Low;
            uint stamp_mask = (control & GraphicsLargeStampBit) != 0 ? LargeStampIndexMask : SmallStampIndexMask;
            uint xpos = unchecked((uint)((unchecked((int)((_graphicsState.TracePointer++)[0])) << GraphicsCoordinateFractionBits)));
            uint ypos = unchecked((uint)((unchecked((int)((_graphicsState.TracePointer++)[0])) << GraphicsCoordinateFractionBits)));
            uint xoffset = unchecked((uint)(unchecked((short)((_graphicsState.TracePointer++)[0]))));
            uint yoffset = unchecked((uint)(unchecked((short)((_graphicsState.TracePointer++)[0]))));
            if (_graphicsState.TracePointer.Same((new ArrayPointer<byte>(_wordRam2M) + WordRamSize).Cast<ushort>()))
            {
                _graphicsState.TracePointer = new ArrayPointer<byte>(_wordRam2M).Cast<ushort>();
            }

            if (width == 0)
                return;
            ArrayPointer<ushort> map = _graphicsState.MapPointer;
            int priorityOffset = ((_registers[PriorityRegister].Word >> PriorityRegisterShift) & PriorityMask) * (1 << PriorityTableShift);

            while (((width--) != 0))
            {
                if (((control & GraphicsRepeatBit) != 0))
                {
                    xpos &= _graphicsState.DotMask;
                    ypos &= _graphicsState.DotMask;
                }
                else
                {
                    xpos &= GraphicsCoordinateMask;
                    ypos &= GraphicsCoordinateMask;
                }

                if ((((xpos | ypos) & (~_graphicsState.DotMask)) != 0))
                {
                    pixel_out = unchecked((byte)(0));
                }
                else
                {
                    stamp_data = map[(int)(((xpos >> unchecked((int)(_graphicsState.StampShift))) | ((ypos >> unchecked((int)(_graphicsState.StampShift))) << unchecked((int)(_graphicsState.MapShift)))))];
                    stamp_index = ((unchecked((uint)(stamp_data)) & stamp_mask) << StampAddressShift);
                    if ((stamp_index != 0))
                    {
                        stamp_data = unchecked((ushort)(((unchecked((int)(stamp_data)) >> StampTransformShift) & StampTransformMask)));
                        stamp_index |= unchecked((uint)((unchecked((int)(StampCellTable[(int)(((unchecked((uint)((unchecked((int)(stamp_data)) | ((control & GraphicsLargeStampBit) << StampCellModeShift)))) | ((ypos >> GraphicsCoordinateFractionBits) & StampCellYMask)) | ((xpos >> StampCellXShift) & StampCellXMask)))])) << StampCellAddressShift)));
                        stamp_index |= unchecked((uint)(StampPixelTable[(int)(((unchecked((uint)(stamp_data)) | ((xpos >> GraphicsCoordinateFractionBits) & StampPixelXMask)) | ((ypos >> StampPixelYShift) & StampPixelYMask)))]));
                        pixel_out = _wordRam2M[(int)(((stamp_index >> PackedPixelAddressShift) ^ unchecked((uint)(WordRamByteOrderXor))))];
                        if (((stamp_index & unchecked((uint)(1))) != 0))
                        {
                            pixel_out &= unchecked((byte)PixelMask);
                        }
                        else
                        {
                            pixel_out >>= PixelBits;
                        }
                    }
                    else
                    {
                        pixel_out = unchecked((byte)(0));
                    }
                }

                int bufferAddress = (int)(((bufferIndex >> PackedPixelAddressShift) & WordRamByteMask) ^ (uint)WordRamByteOrderXor);
                pixel_in = _wordRam2M[bufferAddress];
                if (((bufferIndex & unchecked((uint)(1))) != 0))
                {
                    pixel_out |= unchecked((byte)((unchecked((int)(pixel_in)) & HighPixelMask)));
                }
                else
                {
                    pixel_out = unchecked((byte)(((unchecked((int)(pixel_out)) << PixelBits) | (unchecked((int)(pixel_in)) & PixelMask))));
                }

                pixel_out = PixelPriorityTable[(((priorityOffset + (unchecked((int)(pixel_in)) * (1 << PreviousPixelTableShift))) + unchecked((int)(pixel_out))))];
                _wordRam2M[bufferAddress] = unchecked((byte)((unchecked((int)(pixel_out)) & (HighPixelMask | PixelMask))));
                if (((bufferIndex & GraphicsPixelGroupMask) != GraphicsPixelGroupMask))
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
