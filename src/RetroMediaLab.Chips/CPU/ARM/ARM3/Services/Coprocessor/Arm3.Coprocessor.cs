using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm3Constants = RetroMediaLab.Chips.CPU.ARM.ARM3.Constants.Arm3Constants;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private void CoprocessorInstruction(uint instruction)
    {
        if (model != Arm26Model.Arm3 || Mode == Arm26Mode.User ||
            (instruction & Arm26Constants.CoprocessorRegisterTransferMask) != Arm26Constants.CoprocessorRegisterTransferPattern ||
            ((instruction >> Arm26Constants.CoprocessorNumberShift) & Arm26Constants.RegisterMask) != Arm3Constants.CacheCoprocessor)
        {
            UndefinedInstruction();
            return;
        }
        var register = (int)((instruction >> Arm26Constants.BaseRegisterShift) & Arm26Constants.RegisterMask);
        var armRegister = (int)((instruction >> Arm26Constants.DestinationRegisterShift) & Arm26Constants.RegisterMask);
        InternalCycle();
        if ((instruction & Arm26Constants.Load) != 0)
        {
            var value = register switch
            {
                Arm3Constants.CacheIdRegister => Arm3Constants.Arm3Identification,
                Arm3Constants.CacheControlRegister => _cacheControl,
                Arm3Constants.CacheableRegister => _cacheable,
                Arm3Constants.CacheUpdateableRegister => _cacheUpdateable,
                Arm3Constants.CacheDisruptiveRegister => _cacheDisruptive,
                _ => 0u
            };
            if (armRegister == Arm26Constants.ProgramCounter) SetStatus(value);
            else _registers[armRegister] = value;
            return;
        }
        var written = Operand(armRegister);
        CompleteCacheFill();
        switch (register)
        {
            case Arm3Constants.CacheFlushRegister: FlushCache(); break;
            case Arm3Constants.CacheControlRegister: _cacheControl = written; break;
            case Arm3Constants.CacheableRegister: _cacheable = written; break;
            case Arm3Constants.CacheUpdateableRegister: _cacheUpdateable = written; break;
            case Arm3Constants.CacheDisruptiveRegister: _cacheDisruptive = written; break;
        }
    }
}
