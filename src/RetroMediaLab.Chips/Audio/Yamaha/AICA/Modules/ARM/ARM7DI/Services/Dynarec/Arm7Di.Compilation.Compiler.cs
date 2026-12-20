using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Arm7DiCompilationConstants = RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI.Arm7DiCompilationConstants;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        internal Dynarec.IrRegion Compile()
        {
            _b.AddDependency(new(Arm7DiCompilationConstants.GuestMemorySpace, _key.Pc,
                Arm7DiCompilationConstants.InstructionBytes, _opcode));
            Charge(Arm7DiCompilationConstants.BaseCycles);
            BeginIf(Condition());
            if (!(TryEmitStatus() || TryEmitSwap() || TryEmitMultiply() ||
                  TryEmitSignedTransfer() || TryEmitSingleTransfer() ||
                  TryEmitMultipleTransfer() || TryEmitControl() || TryEmitData()))
            {
                Call(Arm7DiCompilationConstants.Helper.Undefined, U(_opcode));
                Complete();
            }
            EndIf();
            Complete();
            return _b.Finish(_entry);
        }
    }
}
