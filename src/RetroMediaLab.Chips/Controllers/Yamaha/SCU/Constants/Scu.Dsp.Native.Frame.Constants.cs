namespace RetroMediaLab.Chips.Controllers.Yamaha.SCU;
public sealed partial class Scu
{
    private const byte DspUnwindVersion = 1;
    private const int DspUnwindVersionOffset = 0;
    private const int DspUnwindPrologueOffset = 1;
    private const int DspUnwindCountOffset = 2;
    private const int DspUnwindHeaderBytes = 4;
    private const int DspUnwindCodeBytes = 2;
    private const int DspUnwindAlignment = 4;
    private const int DspRegisterShift = 4;
    private const int DspStackWordBytes = 8;
    private const byte DspCfiAdvanceLocation = 0x04;
    private const byte DspCfiDefineCfa = 0x0c;
    private const byte DspCfiDefineCfaOffset = 0x0e;
    private const byte DspCfiOffset = 0x80;
    private const byte DspCfiRestore = 0xc0;
    private const byte DspCfiStackRegister = 7;
    private const byte DspCfiRbxRegister = 3;
    private const byte DspCfiRsiRegister = 4;
    private const byte DspCfiRdiRegister = 5;
    private const byte DspCfiReturnRegister = 16;
    private const byte DspCfiDataAlignment = 0x78;
    private const byte DspCfiUnsignedMask = 0x7f;
    private const byte DspCfiUnsignedContinuation = 0x80;
    private const int DspCfiUnsignedShift = 7;
    private const string DspCfiAugmentation = "zR";
}
