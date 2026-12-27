using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void Start(uint address, int cycles)
    {
        unchecked
        {
            uint mapMask = default;
            _graphicsState.TracePointer = (new ArrayPointer<byte>(_wordRam2M) + (int)((address << GraphicsTableAddressShift) & TracePointerMask)).Cast<ushort>();
            switch ((_registers[GraphicsControlRegister].Low >> GraphicsModeShift) & GraphicsModeMask)
            {
                case 0:
                    _graphicsState.DotMask = SmallMapDotMask;
                    _graphicsState.StampShift = SmallStampCoordinateShift;
                    _graphicsState.MapShift = SmallMapSmallStampShift;
                    mapMask = SmallMapSmallStampBaseMask;
                    break;
                case 1:
                    _graphicsState.DotMask = SmallMapDotMask;
                    _graphicsState.StampShift = LargeStampCoordinateShift;
                    _graphicsState.MapShift = SmallMapLargeStampShift;
                    mapMask = SmallMapLargeStampBaseMask;
                    break;
                case 2:
                    _graphicsState.DotMask = LargeMapDotMask;
                    _graphicsState.StampShift = SmallStampCoordinateShift;
                    _graphicsState.MapShift = LargeMapSmallStampShift;
                    mapMask = LargeMapSmallStampBaseMask;
                    break;
                case 3:
                    _graphicsState.DotMask = LargeMapDotMask;
                    _graphicsState.StampShift = LargeStampCoordinateShift;
                    _graphicsState.MapShift = LargeMapLargeStampShift;
                    mapMask = LargeMapLargeStampBaseMask;
                    break;
            }

            int bufferOffset = _registers[GraphicsBufferOffsetRegister].Low;
            int width = _registers[GraphicsWidthRegister].Word & GraphicsWidthMask;
            _graphicsState.MapPointer = (new ArrayPointer<byte>(_wordRam2M) + (int)(((uint)_registers[GraphicsMapBaseRegister].Word << GraphicsTableAddressShift) & mapMask)).Cast<ushort>();
            _graphicsState.BufferOffset = (ushort)((((_registers[GraphicsBufferLayoutRegister].Low & GraphicsBufferColumnMask) + 1) << GraphicsBufferColumnShift) - GraphicsBufferColumnBias);
            _graphicsState.BufferStart = ((uint)_registers[GraphicsBufferBaseRegister].Word << GraphicsBufferAddressShift) & GraphicsBufferAddressMask;
            _graphicsState.BufferStart += (uint)(bufferOffset & GraphicsBufferOffsetMask);
            _graphicsState.Cycles = (uint)cycles;
            _graphicsState.CyclesPerLine = (uint)(GraphicsCyclesPerAccess *
                (GraphicsTraceReadsPerLine + GraphicsStampReadsPerPixel * width +
                    ((width + (bufferOffset & GraphicsBufferAlignmentMask) + GraphicsBufferAlignmentMask) >> GraphicsBufferAlignmentShift)));
            _registers[GraphicsControlRegister].High = GraphicsBusyValue;
        }
    }
}
