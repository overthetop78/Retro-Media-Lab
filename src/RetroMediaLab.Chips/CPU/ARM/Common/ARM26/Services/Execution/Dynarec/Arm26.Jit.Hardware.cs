using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using C = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using N = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private ulong PortableModeKey
        => ((ulong)(uint)model << N.ModelKeyShift) | (uint)Mode;

    private ulong PortableVariantKey
        => ((ulong)_pipeline[0] << C.WordBits) | _pipeline[1];

    private bool PortableInterruptPending
        => (bus.Fiq && (_status & C.FiqDisable) == 0)
        || (bus.Irq && (_status & C.IrqDisable) == 0);

    private J.Key ExportPortableControl()
    {
        ulong variant = PortableVariantKey;
        ulong modeKey = PortableModeKey;
        _registers[N.StatusWord] = _status;
        _registers[N.AddressWord] = _address;
        _registers[N.InstructionAddressWord] = InstructionAddress;
        _registers[N.VariantLowWord] = (uint)variant;
        _registers[N.VariantHighWord] = (uint)(variant >> C.WordBits);
        _registers[N.ModeLowWord] = (uint)modeKey;
        _registers[N.ModeHighWord] = (uint)(modeKey >> C.WordBits);
        return new J.Key(_address, modeKey, variant);
    }

    private void ImportPortableStatus()
    {
        uint status = _registers[N.StatusWord];
        if (((status ^ _status) & ~C.FlagsMask) != 0)
            throw new InvalidOperationException(N.StateInvariant);
        _status = status;
    }

    private void SetPortableInstructionPoint(J.Key instruction)
    {
        ImportPortableStatus();
        if (instruction.Pc > uint.MaxValue)
            throw new InvalidOperationException(N.StateInvariant);
        InstructionAddress = (uint)instruction.Pc;
        _registers[N.InstructionAddressWord] = InstructionAddress;
    }

    private void CommitPortableKey(J.Key key)
    {
        ImportPortableStatus();
        // Le fetch architectural a déjà avancé le PC et les deux mots du pipeline.
        // Une sortie native n'a pas le droit de les reconstruire ou de les rembobiner.
        if (key.Pc != _address || key.Mode != PortableModeKey)
        {
            throw new InvalidOperationException(N.StateInvariant);
        }
        ExportPortableControl();
    }

    private void ServicePortableInterrupt()
    {
        if (bus.Fiq && (_status & C.FiqDisable) == 0)
        {
            EnterException(C.FiqVector, Arm26Mode.Fiq,
                _address + C.ExceptionReturnOffset, maskFiq: true);
        }
        else if (bus.Irq && (_status & C.IrqDisable) == 0)
        {
            EnterException(C.IrqVector, Arm26Mode.Irq,
                _address + C.ExceptionReturnOffset);
        }
    }
}
