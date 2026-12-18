using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7JitConstants;
using R = RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.CPU.ARM.ARM7.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend
    {
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            uint first = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
            uint second = arguments.Length > 1 ? (uint)arguments[1].Low : 0;
            try
            {
                switch ((N.Helper)helper)
                {
                    case N.Helper.Read8: result.Low = CPUReadByte(first); break;
                    case N.Helper.Read16: result.Low = CPUReadHalfWord(first); break;
                    case N.Helper.Read32: result.Low = CPUReadMemory(first); break;
                    case N.Helper.ReadSigned16: result.Low = unchecked((uint)CPUReadHalfWordSigned(first)); break;
                    case N.Helper.Write8: CPUWriteByte(first, unchecked((byte)second)); break;
                    case N.Helper.Write16: CPUWriteHalfWord(first, unchecked((ushort)second)); break;
                    case N.Helper.Write32: CPUWriteMemory(first, second); break;
                    case N.Helper.UpdateCpsr: CPUUpdateCPSR(); break;
                    case N.Helper.RestoreCpsr: CPUSwitchMode((int)(Reg[(int)R.RN_SPSR].I & 31), false); break;
                    case N.Helper.MsrCpsr: ApplyPortableStatus(first, second, false); break;
                    case N.Helper.MsrSpsr: ApplyPortableStatus(first, second, true); break;
                    case N.Helper.SoftwareInterrupt: CPUSoftwareInterrupt(unchecked((int)first)); break;
                    case N.Helper.Undefined: UndefinedDispatchOpcode(first); break;
                    default: throw new InvalidOperationException(N.StateError);
                }
            }
            finally { GetPortableKey(); }
            return new(J.CallbackResult.Completed, 0, 0, true);
        }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
            => throw new InvalidOperationException(N.StateError);
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
            => throw new InvalidOperationException(N.StateError);
    }
}
