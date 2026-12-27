namespace RetroMediaLab.Chips.Controllers.Fujitsu.MCE;
public sealed partial class Mce
{
    public void Update(int cycles)
    {
        unchecked
        {
            if ((_registers[MemoryControlRegister].Low & GraphicsMemoryModeMask) == GraphicsMainWordRamOwner)
            {
                _graphicsState.Cycles = (uint)cycles;
                return;
            }

            int elapsed = cycles - (int)_graphicsState.Cycles;
            if (elapsed <= 0)
                return;

            uint cyclesPerLine = _graphicsState.CyclesPerLine;
            uint requestedLines = ((uint)elapsed + cyclesPerLine - 1) / cyclesPerLine;
            uint remainingLines = _registers[GraphicsHeightRegister].Low;
            bool completed = requestedLines >= remainingLines;
            uint lines = completed ? remainingLines : requestedLines;
            _registers[GraphicsHeightRegister].Low -= (byte)lines;
            _graphicsState.Cycles += lines * cyclesPerLine;
            if (completed)
            {
                _registers[GraphicsControlRegister].High = 0;
                if ((SubStopped & GraphicsPollingMask) != 0)
                {
                    if ((uint)SubCycles < _graphicsState.Cycles)
                        SubCycles = (int)_graphicsState.Cycles;
                    SubStopped = 0;
                }

                if ((_registers[InterruptMaskRegister].Low & GraphicsInterruptMask) != 0)
                {
                    PendingInterrupts |= GraphicsInterruptMask;
                    UpdateSubIrq((uint)((PendingInterrupts & _registers[InterruptMaskRegister].Low) >> 1));
                }
            }

            uint width = (uint)(_registers[GraphicsWidthRegister].Word & GraphicsWidthMask);
            while (lines-- != 0)
            {
                RenderLine(_graphicsState.BufferStart, width);
                _graphicsState.BufferStart += GraphicsNextLineAdvance;
            }
        }
    }
}
