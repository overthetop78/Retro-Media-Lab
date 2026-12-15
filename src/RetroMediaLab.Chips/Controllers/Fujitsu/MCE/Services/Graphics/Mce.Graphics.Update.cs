namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void Update(int cycles) => UpdateGraphics(cycles);
    private void UpdateGraphics(int cycles)
    {
        unchecked
        {
            if (((unchecked((int)(_registers[((2 >> 1))].Low)) & 5) != 1))
            {
                cycles -= unchecked((int)(_graphicsState.Cycles));
                if ((cycles > 0))
                {
                    uint lines = (((unchecked((uint)(cycles)) + _graphicsState.CyclesPerLine) - unchecked((uint)(1))) / _graphicsState.CyclesPerLine);
                    if ((lines < unchecked((uint)(_registers[((100 >> 1))].Low))))
                    {
                        _registers[((100 >> 1))].Low -= unchecked((byte)(lines));
                        _graphicsState.Cycles += (lines * _graphicsState.CyclesPerLine);
                    }
                    else
                    {
                        lines = unchecked((uint)(_registers[((100 >> 1))].Low));
                        _registers[((100 >> 1))].Low = unchecked((byte)(0));
                        _graphicsState.Cycles += (lines * _graphicsState.CyclesPerLine);
                        _registers[((88 >> 1))].High = unchecked((byte)(0));
                        if (((SubStopped & unchecked((uint)((1 << 8)))) != 0))
                        {
                            if ((unchecked((uint)(SubCycles)) < _graphicsState.Cycles))
                            {
                                SubCycles = unchecked((int)(_graphicsState.Cycles));
                            }

                            SubStopped = unchecked((uint)(0));
                        }

                        if (((unchecked((int)(_registers[((50 >> 1))].Low)) & 2) != 0))
                        {
                            PendingInterrupts |= unchecked((byte)((1 << 1)));
                            UpdateSubIrq(unchecked((uint)(((unchecked((int)(PendingInterrupts)) & unchecked((int)(_registers[((50 >> 1))].Low))) >> 1))));
                        }
                    }

                    while (((lines--) != 0))
                    {
                        RenderLine(_graphicsState.BufferStart, unchecked((uint)((unchecked((int)(_registers[((98 >> 1))].Word)) & 511))));
                        _graphicsState.BufferStart += unchecked((uint)(8));
                    }
                }
            }
            else
            {
                _graphicsState.Cycles = unchecked((uint)(cycles));
            }
        }
    }
}
