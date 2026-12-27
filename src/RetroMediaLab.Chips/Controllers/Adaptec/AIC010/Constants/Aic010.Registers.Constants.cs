namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Constants;

/// <summary>Décodage interne AIC-010, manuel constructeur Rev B pages 11–25.</summary>
internal static class Aic010RegisterConstants
{
    internal const byte EccControl = 0x71;
    internal const byte MiddleSyndrome = 0x72;
    internal const byte HighSyndrome = 0x73;
    internal const byte FirstPolynomial = 0x74;
    internal const byte LastPolynomial = 0x77;
    internal const byte Branch = 0x78;
    internal const byte StartStatus = 0x79;
    internal const byte Operation = 0x7a;
    internal const byte WriteAddressMark = 0x7b;
    internal const byte DetectAddressMark = 0x7c;
    internal const byte GpioControl = 0x7d;
    internal const byte Gpio = 0x7e;
    internal const byte ClockStack = 0x7f;
    internal const byte External6E = 0x6e;
    internal const byte External6F = 0x6f;
    internal const byte GpioMask = 0x0f;
    internal const byte BranchInputMask = 0x10;
    internal const byte SequencerOutputMask = 0x20;
    internal const int DecodeShift = 4;
    internal const int Write6EPin = 0;
    internal const int Read6EPin = 1;
    internal const int Write6FPin = 2;
    internal const int Read6FPin = 3;
}
