using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;
using Arm26Constants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26Constants;
using Arm26CompilationConstants = RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Constants.Arm26CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Services;

public sealed partial class CpuArm26
{
    private ulong PortableModeKey
        => ((ulong)(uint)model << Arm26CompilationConstants.ModelKeyShift) | (uint)Mode;

    private Dynarec.TranslationLocation ExportPortableControl()
    {
        ulong modeKey = PortableModeKey;
        _registers[Arm26CompilationConstants.StatusWord] = _status;
        _registers[Arm26CompilationConstants.AddressWord] = _address;
        _registers[Arm26CompilationConstants.InstructionAddressWord] = InstructionAddress;
        _registers[Arm26CompilationConstants.ModeLowWord] = (uint)modeKey;
        _registers[Arm26CompilationConstants.ModeHighWord] = (uint)(modeKey >> Arm26Constants.WordBits);
        return new Dynarec.TranslationLocation(_address, modeKey, 0, 0);
    }

    private void ImportPortableStatus()
    {
        uint status = _registers[Arm26CompilationConstants.StatusWord];
        if (((status ^ _status) & ~Arm26Constants.FlagsMask) != 0)
            throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
        _status = status;
    }

    private void CommitPortableKey(Dynarec.TranslationLocation key)
    {
        ImportPortableStatus();
        // Le fetch architectural a déjà avancé le PC et les deux mots du pipeline.
        // Une sortie native n'a pas le droit de les reconstruire ou de les rembobiner.
        if (key.Pc != _address || key.Mode != PortableModeKey)
        {
            throw new InvalidOperationException(Arm26CompilationConstants.StateInvariant);
        }
        ExportPortableControl();
    }
}
