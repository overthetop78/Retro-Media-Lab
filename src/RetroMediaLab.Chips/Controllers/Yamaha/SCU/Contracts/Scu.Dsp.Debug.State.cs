using System;

namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private struct CodeBreakpoint
    {
        public uint Address;
    }

    private sealed class BreakpointState
    {
        public readonly CodeBreakpoint[] CodeBreakpoints = new CodeBreakpoint[MaxBreakpoints];
        public int NumberOfCodeBreakpoints;
        public Action<uint>? BreakpointCallback;
        public byte InBreakpoint;
    }
}
