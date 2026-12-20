using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm3Constants = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private sealed unsafe partial class PortableFrontend
    {
        private uint ReadCache(uint register)
        {
            if (register >= Arm26Constants.RegisterCount)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            return (int)register switch
            {
                Arm3Constants.CacheIdRegister => Arm3Constants.Arm3Identification,
                Arm3Constants.CacheControlRegister => _cpu._cacheControl,
                Arm3Constants.CacheableRegister => _cpu._cacheable,
                Arm3Constants.CacheUpdateableRegister => _cpu._cacheUpdateable,
                Arm3Constants.CacheDisruptiveRegister => _cpu._cacheDisruptive,
                _ => 0u
            };
        }

        private void WriteCache(uint register, uint value)
        {
            if (register >= Arm26Constants.RegisterCount)
                throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
            _cpu.CompleteCacheFill();
            switch ((int)register)
            {
                case Arm3Constants.CacheFlushRegister: _cpu.FlushCache(); break;
                case Arm3Constants.CacheControlRegister: _cpu._cacheControl = value; break;
                case Arm3Constants.CacheableRegister: _cpu._cacheable = value; break;
                case Arm3Constants.CacheUpdateableRegister: _cpu._cacheUpdateable = value; break;
                case Arm3Constants.CacheDisruptiveRegister: _cpu._cacheDisruptive = value; break;
            }
            Invalidate();
            _cpu.ExportPortableControl();
        }

        private void EmitCoprocessor(Dynarec.RegionBuilder builder,
            uint instruction, Arm26Model model, uint prefix)
        {
            bool supported = model == Arm26Model.Arm3
                && (instruction & Arm26Constants.CoprocessorRegisterTransferMask) == Arm26Constants.CoprocessorRegisterTransferPattern
                && ((instruction >> Arm26Constants.CoprocessorNumberShift) & Arm26Constants.RegisterMask) == Arm3Constants.CacheCoprocessor;
            GuardFault(builder, supported ? BusUser(builder) : Arm26Compilation.Constant(builder, 1u),
                Arm26CompilationConstants.UndefinedFault, prefix);
            if (!supported)
                return;
            uint register = (instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask;
            uint armRegister = (instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask;
            CallService(builder, Arm26CompilationConstants.InternalCycleHelper, null, []);
            if ((instruction & Arm26Constants.Load) != 0)
            {
                Dynarec.Value value = CallService(builder, Arm26CompilationConstants.ReadCacheHelper, Dynarec.DataType.I32,
                    [Arm26Compilation.Constant(builder, register)]);
                if (armRegister == Arm26Constants.ProgramCounter)
                    CallService(builder, Arm26CompilationConstants.StatusHelper, null,
                        [value, Arm26Compilation.Constant(builder, 0u)]);
                else
                    StoreState(builder, checked((int)armRegister * Arm26Constants.WordBytes), value);
            }
            else
            {
                CallService(builder, Arm26CompilationConstants.WriteCacheHelper, null,
                    [Arm26Compilation.Constant(builder, register), Operand(builder, armRegister)]);
            }
        }
    }
}
