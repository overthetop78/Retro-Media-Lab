using RetroMediaLab.Chips.Common.Memory;

namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void Start(uint address, int cycles) => StartGraphics(address, cycles);
    private void StartGraphics(uint @base, int cycles)
    {
        unchecked
        {
            uint mask = default;
            _graphicsState.TracePointer = (new ArrayPointer<byte>(_wordRam2M) + unchecked((int)(((@base << 2) & unchecked((uint)(262136)))))).Cast<ushort>();
            switch (((unchecked((int)(_registers[((88 >> 1))].Low)) >> 1) & 3))
            {
                case 0:
                    _graphicsState.DotMask = ProgramRamByteMask;
                    _graphicsState.StampShift = unchecked((byte)((11 + 4)));
                    _graphicsState.MapShift = unchecked((byte)(4));
                    mask = unchecked((uint)(261632));
                    break;
                case 1:
                    _graphicsState.DotMask = ProgramRamByteMask;
                    _graphicsState.StampShift = unchecked((byte)((11 + 5)));
                    _graphicsState.MapShift = unchecked((byte)(3));
                    mask = unchecked((uint)(262016));
                    break;
                case 2:
                    _graphicsState.DotMask = unchecked((uint)(8388607));
                    _graphicsState.StampShift = unchecked((byte)((11 + 4)));
                    _graphicsState.MapShift = unchecked((byte)(8));
                    mask = unchecked((uint)(131072));
                    break;
                case 3:
                    _graphicsState.DotMask = unchecked((uint)(8388607));
                    _graphicsState.StampShift = unchecked((byte)((11 + 5)));
                    _graphicsState.MapShift = unchecked((byte)(7));
                    mask = unchecked((uint)(229376));
                    break;
            }

            _graphicsState.MapPointer = (new ArrayPointer<byte>(_wordRam2M) + unchecked((int)((unchecked((uint)((unchecked((int)(_registers[((90 >> 1))].Word)) << 2))) & mask)))).Cast<ushort>();
            _graphicsState.BufferOffset = unchecked((ushort)(((((unchecked((int)(_registers[((92 >> 1))].Low)) & 31) + 1) << 6) - 7)));
            _graphicsState.BufferStart = unchecked((uint)(((unchecked((int)(_registers[((94 >> 1))].Word)) << 3) & 524224)));
            _graphicsState.BufferStart += unchecked((uint)((unchecked((int)(_registers[((96 >> 1))].Low)) & 63)));
            _graphicsState.Cycles = unchecked((uint)(cycles));
            _graphicsState.CyclesPerLine = unchecked((uint)(((4 * 3) * ((4 + (2 * (unchecked((int)(_registers[((98 >> 1))].Word)) & 511))) + ((((unchecked((int)(_registers[((98 >> 1))].Word)) & 511) + (unchecked((int)(_registers[((96 >> 1))].Low)) & 3)) + 3) >> 2)))));
            _registers[((88 >> 1))].High = unchecked((byte)(128));
        }
    }
}
