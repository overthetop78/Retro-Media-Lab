using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using A3 = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void CoprocessorInstruction(uint instruction)
    {
        if (model != Arm26Model.Arm3 || Mode == Arm26Mode.User ||
            (instruction & C.CoprocessorRegisterTransferMask) != C.CoprocessorRegisterTransferPattern ||
            ((instruction >> C.CoprocessorNumberShift) & C.RegisterMask) != A3.CacheCoprocessor)
        {
            UndefinedInstruction();
            return;
        }
        var register = (int)((instruction >> C.BaseRegisterShift) & C.RegisterMask);
        var armRegister = (int)((instruction >> C.DestinationRegisterShift) & C.RegisterMask);
        InternalCycle();
        if ((instruction & C.Load) != 0)
        {
            var value = register switch
            {
                A3.CacheIdRegister => A3.Arm3Identification,
                A3.CacheControlRegister => _cacheControl,
                A3.CacheableRegister => _cacheable,
                A3.CacheUpdateableRegister => _cacheUpdateable,
                A3.CacheDisruptiveRegister => _cacheDisruptive,
                _ => 0u
            };
            if (armRegister == C.ProgramCounter) SetStatus(value);
            else _registers[armRegister] = value;
            return;
        }
        var written = Operand(armRegister);
        CompleteCacheFill();
        switch (register)
        {
            case A3.CacheFlushRegister: FlushCache(); break;
            case A3.CacheControlRegister: _cacheControl = written; break;
            case A3.CacheableRegister: _cacheable = written; break;
            case A3.CacheUpdateableRegister: _cacheUpdateable = written; break;
            case A3.CacheDisruptiveRegister: _cacheDisruptive = written; break;
        }
    }
}
