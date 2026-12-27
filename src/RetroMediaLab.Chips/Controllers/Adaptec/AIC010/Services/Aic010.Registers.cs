using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using Aic010RegisterConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants.Aic010RegisterConstants;
using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Services;

public sealed partial class Aic010
{
    public bool CanRead(byte register) => register is Aic010RegisterConstants.MiddleSyndrome or Aic010RegisterConstants.HighSyndrome
        or Aic010RegisterConstants.Branch or Aic010RegisterConstants.StartStatus or Aic010RegisterConstants.Operation or Aic010RegisterConstants.Gpio
        || register == Aic010RegisterConstants.ClockStack && Sequencer.StackHasData || IsProgramRegister(register);

    public bool CanWrite(byte register) => register is >= Aic010RegisterConstants.EccControl and <= Aic010RegisterConstants.ClockStack || IsProgramRegister(register);

    private static bool IsProgramRegister(byte register) => register >= Aic010SequencerConstants.RamBase && (register & Aic010SequencerConstants.StateMask) < Aic010SequencerConstants.StateCount;

    public void SetGpioInputs(byte levels) => gpioInputs = (byte)(levels & Aic010RegisterConstants.GpioMask);

    public void SetBranchInput(bool level)
    {
        branchInput = level;
        Sequencer.SetInput(level);
    }

    /// <summary>Reconnaissance du registre NRZ en présence du signal AMD du décodeur externe.</summary>
    public bool TrySynchronizeRead(byte shiftedNrz, bool addressMarkDetected)
    {
        if (!addressMarkDetected || !Sequencer.WaitingForReadSync) return false;
        var mask = (byte)(byte.MaxValue << CompareStartBit);
        if (((shiftedNrz ^ DetectAddressMarkControl) & mask) != 0) return false;
        return Sequencer.AcceptReadAddressMark(shiftedNrz);
    }

    /// <summary>Broches actives à zéro pendant le cycle d'un port externe ; le propriétaire fournit ses données.</summary>
    public byte DecodeExternalCycle(byte register, bool writing)
    {
        var pin = register switch
        {
            Aic010RegisterConstants.External6E => writing ? Aic010RegisterConstants.Write6EPin : Aic010RegisterConstants.Read6EPin,
            Aic010RegisterConstants.External6F => writing ? Aic010RegisterConstants.Write6FPin : Aic010RegisterConstants.Read6FPin,
            _ => -1
        };
        if (pin < 0) return 0;
        var selected = 1 << pin;
        return (byte)((gpioControl & (gpioControl >> Aic010RegisterConstants.DecodeShift)) & selected);
    }

    public void BeginExternalCycle(byte register, bool writing) => externalDecode = DecodeExternalCycle(register, writing);
    public void EndExternalCycle() => externalDecode = 0;

    public bool TryRead(byte register, out byte value)
    {
        switch (register)
        {
            case Aic010RegisterConstants.MiddleSyndrome: value = Ecc.ReadMiddleSyndrome(); return true;
            case Aic010RegisterConstants.HighSyndrome: value = Ecc.ReadHighSyndrome(); return true;
            case Aic010RegisterConstants.Branch: value = Sequencer.ReadBranch(); return true;
            case Aic010RegisterConstants.StartStatus: value = Sequencer.ReadStatus(); return true;
            case Aic010RegisterConstants.Operation: value = Sequencer.ReadOperation(); return true;
            case Aic010RegisterConstants.Gpio:
                value = (byte)(((gpioInputs & ~PinOutputEnable) | PinOutputLevels)
                    | (branchInput ? Aic010RegisterConstants.BranchInputMask : 0)
                    | (Sequencer.Output ? Aic010RegisterConstants.SequencerOutputMask : 0));
                return true;
            case Aic010RegisterConstants.ClockStack: return Sequencer.TryPop(out value);
            default: return Sequencer.TryReadProgram(register, out value);
        }
    }

    public bool TryWrite(byte register, byte value)
    {
        if (Ecc.ResetAsserted && register is >= Aic010RegisterConstants.Branch and <= Aic010RegisterConstants.Gpio) return true;
        switch (register)
        {
            case Aic010RegisterConstants.EccControl:
                Ecc.WriteControl(value);
                if (Ecc.ResetAsserted) ResetRegisters();
                return true;
            case Aic010RegisterConstants.MiddleSyndrome:
            case Aic010RegisterConstants.HighSyndrome: return true; // Read-only decoding: no write effect.
            case >= Aic010RegisterConstants.FirstPolynomial and <= Aic010RegisterConstants.LastPolynomial:
                Ecc.WritePolynomial(register, value);
                return true;
            case Aic010RegisterConstants.Branch: Sequencer.WriteBranch(value); return true;
            case Aic010RegisterConstants.StartStatus: Sequencer.Start(value); return true;
            case Aic010RegisterConstants.Operation: Sequencer.WriteOperation(value); return true;
            case Aic010RegisterConstants.WriteAddressMark: WriteAddressMarkControl = value; return true;
            case Aic010RegisterConstants.DetectAddressMark: DetectAddressMarkControl = value; return true;
            case Aic010RegisterConstants.GpioControl: gpioControl = value; return true;
            case Aic010RegisterConstants.Gpio: gpioOutput = (byte)(value & Aic010RegisterConstants.GpioMask); return true;
            case Aic010RegisterConstants.ClockStack: Clocks.WriteControl(value); return true;
            default: return Sequencer.TryWriteProgram(register, value);
        }
    }

    /// <summary>Entrée RST : conserve les broches empruntées et les registres hors du groupe 71h–7Eh.</summary>
    public void Reset()
    {
        Ecc.Reset();
        ResetRegisters();
    }

    private void ResetRegisters()
    {
        Sequencer.ResetEngine();
        Clocks.SelectReference(false);
        Clocks.ResetPhase();
        gpioControl = gpioOutput = 0;
        externalDecode = 0;
        WriteAddressMarkControl = DetectAddressMarkControl = 0;
    }
}
