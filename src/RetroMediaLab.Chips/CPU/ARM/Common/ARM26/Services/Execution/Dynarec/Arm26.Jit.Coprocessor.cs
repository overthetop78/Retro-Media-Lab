using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26JitConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private JitApi.CallbackEffect ReadCache(ReadOnlySpan<JitApi.Slot> arguments, out JitApi.Slot result)
        {
            if (arguments.Length != 1 || arguments[0].Low >= Arm26Constants.RegisterCount)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
            uint value = (int)arguments[0].Low switch
            {
                A3.CacheIdRegister => A3.Arm3Identification,
                A3.CacheControlRegister => _cpu._cacheControl,
                A3.CacheableRegister => _cpu._cacheable,
                A3.CacheUpdateableRegister => _cpu._cacheUpdateable,
                A3.CacheDisruptiveRegister => _cpu._cacheDisruptive,
                _ => 0u
            };
            result = new JitApi.Slot { Low = value };
            return new(JitApi.CallbackResult.Completed);
        }

        private JitApi.CallbackEffect WriteCache(ReadOnlySpan<JitApi.Slot> arguments)
        {
            if (arguments.Length != 2 || arguments[0].Low >= Arm26Constants.RegisterCount)
                throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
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
            return new(JitApi.CallbackResult.Completed,
                checked((uint)(_cpu.Cycles - before)), 0, true);
        }

        private static void EmitCoprocessor(JitApi.Builder builder,
            uint instruction, Arm26Model model, uint prefix)
        {
            bool supported = model == Arm26Model.Arm3
                && (instruction & Arm26Constants.CoprocessorRegisterTransferMask) == Arm26Constants.CoprocessorRegisterTransferPattern
                && ((instruction >> Arm26Constants.CoprocessorNumberShift) & Arm26Constants.RegisterMask) == A3.CacheCoprocessor;
            GuardFault(builder, supported ? BusUser(builder) : builder.Constant(1u),
                Arm26JitConstants.UndefinedFault, prefix);
            if (!supported)
                return;
            uint register = (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask;
            uint armRegister = (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask;
            builder.Call(Arm26JitConstants.InternalCycleHelper, null, [], cyclesBeforeCall: 1);
            if ((instruction & Arm26Constants.Load) != 0)
            {
                JitApi.Value value = builder.Call(Arm26JitConstants.ReadCacheHelper, JitApi.IrType.I32,
                    [builder.Constant(register)], cyclesBeforeCall: 1);
                if (armRegister == Arm26Constants.ProgramCounter)
                    builder.Call(Arm26JitConstants.StatusHelper, null,
                        [value, builder.Constant(0u)], cyclesBeforeCall: 1);
                else
                    builder.StoreState(checked((int)armRegister * Arm26Constants.WordBytes), value);
            }
            else
            {
                builder.Call(Arm26JitConstants.WriteCacheHelper, null,
                    [builder.Constant(register), Operand(builder, armRegister)], cyclesBeforeCall: 1);
            }
        }
    }
}
