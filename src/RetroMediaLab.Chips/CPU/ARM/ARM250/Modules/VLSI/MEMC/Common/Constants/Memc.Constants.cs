namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.MEMC.Common.Constants;

public static class MemcConstants
{
    public const uint LogicalLimit = 0x02000000;
    public const uint PhysicalBase = 0x02000000;
    public const uint PhysicalLimit = 0x03000000;
    public const uint HighRomBase = 0x03800000;
    public const uint RomOffsetMask = 0x001fffff;
    public const uint BootLowAddressMask = 0x03000000;
    public const int WordBytes = sizeof(uint);
    public const int Megabyte = 1024 * 1024;
    public const uint OpenBusWord = uint.MaxValue;
    public const byte OpenBusByte = byte.MaxValue;
    public const int MaximumControllers = 4;
    public const int PhysicalPagesPerController = 128;
    public const int PhysicalPageCount = MaximumControllers * PhysicalPagesPerController;
    public const int ControllerBytes = 4 * Megabyte;
    public const int MinimumRamBytes = Megabyte / 2;
    public const int MinimumPageShift = 12;
    public const int MaximumPageShift = 15;
    public const int LogicalPageCount = 8192;
    public const int Unmapped = -1;
    public const int PageSizeShift = 2;
    public const uint PageSizeMask = 3;
    public const int CamProtectionShift = 8;
    public const uint CamProtectionMask = 3;
    public const int CamLogicalHighShift = 10;
    public const uint CamLogicalHighMask = 3;
    public const uint CamPhysicalMask = 0x7f;
    public const int CamControllerLowShift = 7;
    public const int CamControllerHighShift = 12;
    public const uint ControlMask = 0x3ffc;
    public const uint VideoDmaEnable = 0x400;
    public const uint SoundDmaEnable = 0x800;
    public const uint OsModeEnable = 0x1000;
    public const int RegisterShift = 17;
    public const uint RegisterMask = 7;
    public const int VideoInitRegister = 0;
    public const int VideoStartRegister = 1;
    public const int VideoEndRegister = 2;
    public const int CursorInitRegister = 3;
    public const int SoundStartRegister = 4;
    public const int SoundEndRegister = 5;
    public const int SoundPointerRegister = 6;
    public const int ControlRegister = 7;
    public const int DmaInputShift = 2;
    public const uint DmaInputMask = 0x7fff;
    public const int DmaAddressShift = 4;
    public const int DmaBurstBytes = 16;
    public const uint DmaAddressMask = 0x001fffff;
    public const int DramRowShift = 4;
    public const int DramCasBits = 2;
    public const uint DramCasMask = 3;
    public const int DramSmallRowBits = 8;
    public const int DramMediumRowBits = 9;
    public const int DramLargeRowBits = 10;
    public const int DramSmallColumnBits = 9;
    public const int DramLargeColumnBits = 10;
    public const int DramColumnLowShift = 2;
    public const int DramColumnMiddleShift = 10;
    public const int DramColumnHighShift = 11;
    public const int DramColumnBitTwoShift = 17;
    public const int DramColumnBitThreeShift = 18;
    public const uint DramColumnLowMask = 0x003;
    public const uint DramColumnFourKMask = 0x1fc;
    public const uint DramColumnEightKMask = 0x1f8;
    public const uint DramColumnThirtyTwoKMask = 0x1f0;
    public const uint DramColumnBitTwo = 0x004;
    public const uint DramColumnBitThree = 0x008;
    public const uint DramColumnBitNine = 0x200;
    public const int RomLowTimingShift = 4;
    public const int RomHighTimingShift = 6;
    public const uint RomTimingMask = 3;
    public const int RomTiming450Ns = 4;
    public const int RomTiming325Ns = 3;
    public const int RomTiming200Ns = 2;
    public const int RomTimingNibble = 1;
    public const int DramNonSequentialCycles = 2;
    public const int DramSequentialCycles = 1;
    public const uint DramAddressLowMask =
        (1u << DramRowShift) - 1;

    public const uint DramAddressLowRowMask =
        ((1u << DramSmallRowBits) - 1) << DramRowShift;

    public const int DramAddressHighCount =
        (MaximumControllers * ControllerBytes) >> MinimumPageShift;
}
