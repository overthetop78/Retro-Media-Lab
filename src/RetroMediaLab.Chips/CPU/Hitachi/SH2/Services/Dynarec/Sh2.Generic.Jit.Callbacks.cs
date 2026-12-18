using System.Buffers.Binary;
using RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : ISh2Bus
{
    private sealed unsafe partial class PortableFrontend
    {
        private ulong ReadDtIdleWindow(uint index)
        {
            if (index >= N.RegisterCount) throw new InvalidOperationException(N.StateError);
            if (!_cpu.AccelerateIdleLoops || _cpu.ObserveInstructions || _cpu.R[index] <= 1) return 0;
            if (_cpu._bus.Fetch16(unchecked(_cpu.PC - sizeof(ushort))) != N.DtLoopOpcode) return 0;
            int clocks = unchecked(3 + _cpu._bus.WaitStates(unchecked(_cpu.PC - N.PcAdvance), false)
                + _cpu._bus.WaitStates(unchecked(_cpu.PC - sizeof(ushort)), false));
            uint loops = _cpu.IdleIterations(unchecked(_cpu.R[index] - 1), clocks);
            return loops | ((ulong)(uint)clocks << 32);
        }
        private void EnterSleep()
        {
            _cpu.Sleeping = true;
            if (_cpu._bus is ISh2PowerControlBus power)
            {
                _cpu.step(2);
                _cpu.SynchronizeBusClock();
                power.EnterSleepInstruction();
                _cpu.YieldExecution();
            }
        }
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            uint address = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
            uint value = arguments.Length > 1 ? (uint)arguments[1].Low : 0;
            try
            {
                switch ((N.Helper)helper)
                {
                    case N.Helper.Read8: result.Low = _cpu.readByte(address); break;
                    case N.Helper.Read16: result.Low = _cpu.readWord(address); break;
                    case N.Helper.Read32: result.Low = _cpu.readLong(address); break;
                    case N.Helper.Write8: _cpu.writeByte(address, value); break;
                    case N.Helper.Write16: _cpu.writeWord(address, value); break;
                    case N.Helper.Write32: _cpu.writeLong(address, value); break;
                    case N.Helper.Charge: _cpu.step(unchecked((int)address)); break;
                    case N.Helper.Illegal: _cpu.illegalInstruction(); break;
                    case N.Helper.IllegalSlot: _cpu.illegalSlotInstruction(); break;
                    case N.Helper.Sleep: EnterSleep(); break;
                    case N.Helper.DtIdleWindow: result.Low = ReadDtIdleWindow(address); break;
                    case N.Helper.RefreshReadPage: RefreshReadPage(address); break;
                    default: throw new InvalidOperationException(N.StateError);
                }
            }
            finally { _cpu.GetPortableKey(); }
            return new(J.CallbackResult.Completed, 0, 0, true);
        }
        private static int RegisterIndex(J.Access access, ulong address, int length)
        {
            if (access.Space != N.RegisterSpace || access.Bytes != sizeof(uint) || length != sizeof(uint) ||
                address >= N.RegisterBytes || (address & (sizeof(uint) - 1)) != 0)
                throw new InvalidOperationException(N.MemoryError);
            return checked((int)(address / sizeof(uint)));
        }
        public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, _cpu.R[RegisterIndex(access, address, bytes.Length)]);
            return new(J.CallbackResult.Completed, 0, 0, true);
        }
        public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
        {
            _cpu.R[RegisterIndex(access, address, bytes.Length)] = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            return new(J.CallbackResult.Completed, 0, 0, true);
        }
    }
}
