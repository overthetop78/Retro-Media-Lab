using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private ulong PortableSwapBus(uint address, uint source, bool user, bool octet)
    {
        _nextFetchSequential = false;
        CompleteCacheFill();
        uint value;
        bool success;
        _busLocked = true;
        try
        {
            bus.SetBusLock(true);
            if (octet)
            {
                bool read = ReadByte(address, user, out byte data);
                value = data;
                success = read && WriteByte(address, (byte)source, user);
            }
            else
            {
                bool read = ReadWord(address, false, user, false, out value);
                success = read && WriteWord(address, source, false, user);
            }
        }
        finally
        {
            _busLocked = false;
            bus.SetBusLock(false);
        }
        return value | ((success ? 1UL : 0UL) << C.WordBits);
    }

    private sealed unsafe partial class PortableFrontend
    {
        private J.CallbackEffect ReadBus(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            if (arguments.Length != N.ReadBusArguments)
                throw new InvalidOperationException(N.StateInvariant);
            uint address = (uint)arguments[N.BusAddressArgument].Low;
            bool sequential = arguments[N.ReadSequentialArgument].Low != 0;
            bool user = arguments[N.ReadUserArgument].Low != 0;
            bool octet = arguments[N.ReadByteArgument].Low != 0;
            long before = _cpu.Cycles;
            _cpu._nextFetchSequential = false;
            uint value;
            bool success;
            if (octet)
            {
                success = _cpu.ReadByte(address, user, out byte data);
                value = data;
            }
            else
            {
                success = _cpu.ReadWord(address, sequential, user, false, out value);
            }
            result = new J.Slot
            {
                Low = value | ((success ? 1UL : 0UL) << C.WordBits)
            };
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private J.CallbackEffect WriteBus(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            if (arguments.Length != N.WriteBusArguments)
                throw new InvalidOperationException(N.StateInvariant);
            uint address = (uint)arguments[N.BusAddressArgument].Low;
            uint value = (uint)arguments[N.WriteValueArgument].Low;
            bool sequential = arguments[N.WriteSequentialArgument].Low != 0;
            bool user = arguments[N.WriteUserArgument].Low != 0;
            bool octet = arguments[N.WriteByteArgument].Low != 0;
            long before = _cpu.Cycles;
            _cpu._nextFetchSequential = false;
            bool success = octet
                ? _cpu.WriteByte(address, (byte)value, user)
                : _cpu.WriteWord(address, value, sequential, user);
            result = new J.Slot { Low = success ? 1UL : 0UL };
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private J.CallbackEffect SwapBus(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            if (arguments.Length != N.SwapBusArguments)
                throw new InvalidOperationException(N.StateInvariant);
            long before = _cpu.Cycles;
            result = new J.Slot
            {
                Low = _cpu.PortableSwapBus(
                    (uint)arguments[N.BusAddressArgument].Low,
                    (uint)arguments[N.WriteValueArgument].Low,
                    arguments[N.SwapUserArgument].Low != 0,
                    arguments[N.SwapByteArgument].Low != 0)
            };
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }
    }
}
