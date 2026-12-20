using RetroMediaLab.Chips.CPU.ARM.ARM250.Contracts;
using Arm250IoExtensionConstants = RetroMediaLab.Chips.CPU.ARM.ARM250.Constants.Arm250IoExtensionConstants;

namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Services;

public sealed partial class Arm250
{
    /// <summary>Lit l’IOEB intégré. Les niveaux des broches externes sont fournis par la carte.</summary>
    public byte ReadIoExtension(Arm250IoExtensionRegister register, byte inputPins = Arm250IoExtensionConstants.OpenInputs)
    {
        switch (register)
        {
            case Arm250IoExtensionRegister.DeviceId:
                return Arm250IoExtensionConstants.DeviceId;
            case Arm250IoExtensionRegister.MonitorId:
                return (byte)(inputPins & Arm250IoExtensionConstants.MonitorIdMask);
            case Arm250IoExtensionRegister.PrinterClear:
                _ioc.SetIrqA(Arm250IoExtensionConstants.PrinterInterrupt, false);
                return 0;
            case Arm250IoExtensionRegister.Joystick1:
            case Arm250IoExtensionRegister.Joystick2:
                return inputPins;
            default:
                throw new ArgumentOutOfRangeException(nameof(register));
        }
    }

    /// <summary>Écrit les commandes internes IOEB sélectionnées par la carte.</summary>
    public void WriteIoExtension(Arm250IoExtensionRegister register, byte value)
    {
        switch (register)
        {
            case Arm250IoExtensionRegister.VideoControl:
                WriteVideoControl(value);
                break;
            case Arm250IoExtensionRegister.PrinterClear:
                _ioc.SetIrqA(Arm250IoExtensionConstants.PrinterInterrupt, false);
                break;
        }
    }
}
