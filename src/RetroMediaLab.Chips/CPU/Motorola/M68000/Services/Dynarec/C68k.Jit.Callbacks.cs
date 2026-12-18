using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed unsafe partial class PortableFrontend
    {
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            uint address = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
            uint value = arguments.Length > 1 ? (uint)arguments[1].Low : 0;
            try
            {
                switch ((N.Helper)helper)
                {
                    case N.Helper.ReadByte: result.Low = _cpu.ReadByteFast(address); break;
                    case N.Helper.ReadWord: result.Low = _cpu.ReadWordFast(address); break;
                    case N.Helper.ReadLong: result.Low = _cpu.ReadLongFast(address); break;
                    case N.Helper.ReadLongDecrement: result.Low = _cpu.ReadLongDecrementFast(address); break;
                    case N.Helper.WriteByte: _cpu.WriteByteFast(address, value); break;
                    case N.Helper.WriteWord: _cpu.WriteWordFast(address, value); break;
                    case N.Helper.WriteLong: _cpu.WriteLongFast(address, value); break;
                    case N.Helper.WriteLongDecrement: _cpu.WriteLongDecrementFast(address, value); break;
                    case N.Helper.SetExecutionPc:
                        _cpu.SetExecutionProgramCounter(ref _cpu._jitExecutionPc, address);
                        break;
                    case N.Helper.ResetSignal: _cpu._resetCallback(); break;
                    default: throw new InvalidOperationException(N.StateError);
                }
            }
            finally
            {
                try { RefreshFetchMemory(); }
                finally { _cpu.GetJitKey(); }
            }
            return new(J.CallbackResult.Completed, 0, 0, true);
        }
    }
}
