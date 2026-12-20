using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26JitConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26JitConstants;
using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private ulong PortableModeKey
        => ((ulong)(uint)model << Arm26JitConstants.ModelKeyShift) | (uint)Mode;

    private ulong PortableVariantKey
        => ((ulong)_pipeline[0] << Arm26Constants.WordBits) | _pipeline[1];

    private bool PortableInterruptPending
        => (bus.Fiq && (_status & Arm26Constants.FiqDisable) == 0)
        || (bus.Irq && (_status & Arm26Constants.IrqDisable) == 0);

    private JitApi.Key ExportPortableControl()
    {
        ulong variant = PortableVariantKey;
        ulong modeKey = PortableModeKey;
        _registers[Arm26JitConstants.StatusWord] = _status;
        _registers[Arm26JitConstants.AddressWord] = _address;
        _registers[Arm26JitConstants.InstructionAddressWord] = InstructionAddress;
        _registers[Arm26JitConstants.VariantLowWord] = (uint)variant;
        _registers[Arm26JitConstants.VariantHighWord] = (uint)(variant >> Arm26Constants.WordBits);
        _registers[Arm26JitConstants.ModeLowWord] = (uint)modeKey;
        _registers[Arm26JitConstants.ModeHighWord] = (uint)(modeKey >> Arm26Constants.WordBits);
        return new JitApi.Key(_address, modeKey, variant);
    }

    private void ImportPortableStatus()
    {
        uint status = _registers[Arm26JitConstants.StatusWord];
        if (((status ^ _status) & ~Arm26Constants.FlagsMask) != 0)
            throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
        _status = status;
    }

    private void SetPortableInstructionPoint(JitApi.Key instruction)
    {
        ImportPortableStatus();
        if (instruction.Pc > uint.MaxValue)
            throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
        InstructionAddress = (uint)instruction.Pc;
        _registers[Arm26JitConstants.InstructionAddressWord] = InstructionAddress;
    }

    private void CommitPortableKey(JitApi.Key key)
    {
        ImportPortableStatus();
        // Le fetch architectural a déjà avancé le PC et les deux mots du pipeline.
        // Une sortie native n'a pas le droit de les reconstruire ou de les rembobiner.
        if (key.Pc != _address || key.Mode != PortableModeKey)
        {
            throw new InvalidOperationException(Arm26JitConstants.StateInvariant);
        }
        ExportPortableControl();
    }

    private void ServicePortableInterrupt()
    {
        if (bus.Fiq && (_status & Arm26Constants.FiqDisable) == 0)
        {
            EnterException(Arm26Constants.FiqVector, Arm26Mode.Fiq,
                _address + Arm26Constants.ExceptionReturnOffset, maskFiq: true);
        }
        else if (bus.Irq && (_status & Arm26Constants.IrqDisable) == 0)
        {
            EnterException(Arm26Constants.IrqVector, Arm26Mode.Irq,
                _address + Arm26Constants.ExceptionReturnOffset);
        }
    }
}
