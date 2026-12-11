namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants;

internal static class MegaCdCdcConstants
{
    internal const int DecoderInterruptDelay = 267000;
    internal const int InterruptMaskRegister = 0x32 >> 1, ControlRegister = 0x04 >> 1, HostDataRegister = 0x08 >> 1;
    internal const int ResetRegister = 0, RamControlRegister = 1;
    internal const byte Interrupt = 0x20, InterruptClear = 0xdf, DestinationMask = 7;
    internal const byte TransferComplete = 0x80, DataReady = 0x40, DataReadyClear = 0xbf, HostAccessMask = 0x47;
    internal const uint DmaStopped = 0x10;
    internal const int ProgramRamHeld = 2, SplitWordRam = 4, WordRamOwnerOrBank = 1;
    internal const byte RouteNone = 0, RoutePcm = 1, RouteProgram = 2, RouteWord0 = 3, RouteWord1 = 4, RouteWord2M = 5;
    internal const byte RouteSuspendedProgram = 6, RouteSuspendedWord2M = 7;
    internal const byte MainCpuDestination = 2, SubCpuDestination = 3, PcmDestination = 4, ProgramDestination = 5, WordDestination = 7;
    internal const byte ExtendedBiosType0 = 2, ExtendedBiosType1 = 3, ExtendedAddressMask = 0x1f, StandardAddressMask = 0x0f;
    internal const int MaximumTracks = 99, HeaderDataSize = 2048;
    internal const int AudioTrackType = 0, Mode1TrackType = 1, Mode2TrackType = 2;
    internal const int CdcContextPrefixSize = 512 + 14;
}
