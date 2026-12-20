using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Arm7JitConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7JitConstants;
using Arm7Register = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7Register;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal static unsafe partial class Arm7Di
{
    private sealed partial class PortableFrontend
    {
        public JitApi.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<JitApi.Slot> arguments, out JitApi.Slot result)
        {
            result = default;
            uint first = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
            uint second = arguments.Length > 1 ? (uint)arguments[1].Low : 0;
            try
            {
                switch ((Arm7JitConstants.Helper)helper)
                {
                    case Arm7JitConstants.Helper.Read8: result.Low = CPUReadByte(first); break;
                    case Arm7JitConstants.Helper.Read16: result.Low = CPUReadHalfWord(first); break;
                    case Arm7JitConstants.Helper.Read32: result.Low = CPUReadMemory(first); break;
                    case Arm7JitConstants.Helper.ReadSigned16: result.Low = unchecked((uint)CPUReadHalfWordSigned(first)); break;
                    case Arm7JitConstants.Helper.Write8: CPUWriteByte(first, unchecked((byte)second)); break;
                    case Arm7JitConstants.Helper.Write16: CPUWriteHalfWord(first, unchecked((ushort)second)); break;
                    case Arm7JitConstants.Helper.Write32: CPUWriteMemory(first, second); break;
                    case Arm7JitConstants.Helper.UpdateCpsr: CPUUpdateCPSR(); break;
                    case Arm7JitConstants.Helper.RestoreCpsr: CPUSwitchMode((int)(Reg[(int)Arm7Register.RN_SPSR].I & 31), false); break;
                    case Arm7JitConstants.Helper.MsrCpsr: ApplyPortableStatus(first, second, false); break;
                    case Arm7JitConstants.Helper.MsrSpsr: ApplyPortableStatus(first, second, true); break;
                    case Arm7JitConstants.Helper.SoftwareInterrupt: CPUSoftwareInterrupt(unchecked((int)first)); break;
                    case Arm7JitConstants.Helper.Undefined: UndefinedDispatchOpcode(first); break;
                    default: throw new InvalidOperationException(Arm7JitConstants.StateError);
                }
            }
            finally { GetPortableKey(); }
            return new(JitApi.CallbackResult.Completed, 0, 0, true);
        }
        public JitApi.CallbackEffect ReadMemorySlow(JitApi.Access access, ulong address, Span<byte> bytes)
            => throw new InvalidOperationException(Arm7JitConstants.StateError);
        public JitApi.CallbackEffect WriteMemorySlow(JitApi.Access access, ulong address, ReadOnlySpan<byte> bytes)
            => throw new InvalidOperationException(Arm7JitConstants.StateError);
    }
}
