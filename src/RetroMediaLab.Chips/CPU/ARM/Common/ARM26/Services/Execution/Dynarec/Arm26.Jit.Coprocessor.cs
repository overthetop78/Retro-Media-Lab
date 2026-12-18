using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private J.CallbackEffect ReadCache(ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            if (arguments.Length != 1 || arguments[0].Low >= C.RegisterCount)
                throw new InvalidOperationException(N.StateInvariant);
            uint value = (int)arguments[0].Low switch
            {
                A3.CacheIdRegister => A3.Arm3Identification,
                A3.CacheControlRegister => _cpu._cacheControl,
                A3.CacheableRegister => _cpu._cacheable,
                A3.CacheUpdateableRegister => _cpu._cacheUpdateable,
                A3.CacheDisruptiveRegister => _cpu._cacheDisruptive,
                _ => 0u
            };
            result = new J.Slot { Low = value };
            return new(J.CallbackResult.Completed);
        }

        private J.CallbackEffect WriteCache(ReadOnlySpan<J.Slot> arguments)
        {
            if (arguments.Length != 2 || arguments[0].Low >= C.RegisterCount)
                throw new InvalidOperationException(N.StateInvariant);
            long before = _cpu.Cycles;
            _cpu.CompleteCacheFill();
            uint value = (uint)arguments[1].Low;
            switch ((int)arguments[0].Low)
            {
                case A3.CacheFlushRegister: _cpu.FlushCache(); break;
                case A3.CacheControlRegister: _cpu._cacheControl = value; break;
                case A3.CacheableRegister: _cpu._cacheable = value; break;
                case A3.CacheUpdateableRegister: _cpu._cacheUpdateable = value; break;
                case A3.CacheDisruptiveRegister: _cpu._cacheDisruptive = value; break;
            }
            Invalidate();
            _cpu.ExportPortableControl();
            return new(J.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private static void EmitCoprocessor(J.Builder builder,
            uint instruction, Arm26Model model, uint prefix)
        {
            bool supported = model == Arm26Model.Arm3
                && (instruction & C.CoprocessorRegisterTransferMask) == C.CoprocessorRegisterTransferPattern
                && ((instruction >> C.CoprocessorNumberShift) & C.RegisterMask) == A3.CacheCoprocessor;
            GuardFault(builder, supported ? BusUser(builder) : builder.Constant(1u),
                N.UndefinedFault, prefix);
            if (!supported)
                return;
            uint register = (instruction >> C.BaseRegisterShift) & C.RegisterMask;
            uint armRegister = (instruction >> C.DestinationRegisterShift) & C.RegisterMask;
            builder.Call(N.InternalCycleHelper, null, [], cyclesBeforeCall: 1);
            if ((instruction & C.Load) != 0)
            {
                J.Value value = builder.Call(N.ReadCacheHelper, J.IrType.I32,
                    [builder.Constant(register)], cyclesBeforeCall: 1);
                if (armRegister == C.ProgramCounter)
                    builder.Call(N.StatusHelper, null,
                        [value, builder.Constant(0u)], cyclesBeforeCall: 1);
                else
                    builder.StoreState(checked((int)armRegister * C.WordBytes), value);
            }
            else
            {
                builder.Call(N.WriteCacheHelper, null,
                    [builder.Constant(register), Operand(builder, armRegister)], cyclesBeforeCall: 1);
            }
        }
    }
}
