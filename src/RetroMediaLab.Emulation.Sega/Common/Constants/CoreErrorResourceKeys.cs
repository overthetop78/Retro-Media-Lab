namespace RetroMediaLab.Emulation.Sega.Common.Constants;

/// <summary>ClÃƒÂ©s des ressources utilisÃƒÂ©es pour rÃƒÂ©soudre les diagnostics Common du module.</summary>
/// <remarks>Ces valeurs identifient les textes, elles ne contiennent aucune traduction. ExceptionText
/// consulte le catalogue dans la culture demandÃƒÂ©e ; ErrorMessages et CoreHostErrors choisissent la situation.
/// Une clÃƒÂ© partagÃƒÂ©e n'est dÃƒÂ©finie qu'une fois ici. Les fichiers de ressources conservent les valeurs
/// traduites et les paramÃƒÂ¨tres de formatage, qui sont appliquÃƒÂ©s aprÃƒÂ¨s la rÃƒÂ©solution du texte.</remarks>
internal static class CoreErrorResourceKeys
{
    /// <summary>ClÃƒÂ© de la ressource ArchiveMissingLibrary ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string ArchiveMissingLibrary = "Emulation.Error.Core.ArchiveMissingLibrary";
    /// <summary>ClÃƒÂ© de la ressource ContentRefused ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string ContentRefused = "Emulation.Error.Core.ContentRefused";
    /// <summary>ClÃƒÂ© de la ressource CoreNotFound ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string CoreNotFound = "Emulation.Error.Core.CoreNotFound";
    /// <summary>ClÃƒÂ© de la ressource CoreNotInitialized ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string CoreNotInitialized = "Emulation.Error.Core.CoreNotInitialized";
    /// <summary>ClÃƒÂ© de la ressource CoreNotLoaded ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string CoreNotLoaded = "Emulation.Error.Core.CoreNotLoaded";
    /// <summary>ClÃƒÂ© de la ressource CorePathNotAbsolute ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string CorePathNotAbsolute = "Emulation.Error.Core.CorePathNotAbsolute";
    /// <summary>ClÃƒÂ© de la ressource DiskControlIncomplete ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string DiskControlIncomplete = "Emulation.Error.Core.DiskControlIncomplete";
    /// <summary>ClÃƒÂ© de la ressource DiskControlUnavailable ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string DiskControlUnavailable = "Emulation.Error.Core.DiskControlUnavailable";
    /// <summary>ClÃƒÂ© de la ressource DownloadedCoreInvalidPe ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string DownloadedCoreInvalidPe = "Emulation.Error.Core.DownloadedCoreInvalidPe";
    /// <summary>ClÃƒÂ© de la ressource DownloadedCoreNotPe ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string DownloadedCoreNotPe = "Emulation.Error.Core.DownloadedCoreNotPe";
    /// <summary>ClÃƒÂ© de la ressource DownloadedCoreWrongArchitecture ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string DownloadedCoreWrongArchitecture = "Emulation.Error.Core.DownloadedCoreWrongArchitecture";
    /// <summary>ClÃƒÂ© de la ressource HostConfigurationInvalid ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string HostConfigurationInvalid = "Emulation.Error.Core.HostConfigurationInvalid";
    /// <summary>ClÃƒÂ© de la ressource HostExecutableNotFound ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string HostExecutableNotFound = "Emulation.Error.Core.HostExecutableNotFound";
    /// <summary>ClÃƒÂ© de la ressource HostNotInitialized ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string HostNotInitialized = "Emulation.Error.Core.HostNotInitialized";
    /// <summary>ClÃƒÂ© de la ressource HostResponseUnavailable ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string HostResponseUnavailable = "Emulation.Error.Core.HostResponseUnavailable";
    /// <summary>ClÃƒÂ© de la ressource InvalidOptionValue ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string InvalidOptionValue = "Emulation.Error.Core.InvalidOptionValue";
    /// <summary>ClÃƒÂ© de la ressource InvalidResponseLength ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string InvalidResponseLength = "Emulation.Error.Core.InvalidResponseLength";
    /// <summary>ClÃƒÂ© de la ressource InvalidStateSize ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string InvalidStateSize = "Emulation.Error.Core.InvalidStateSize";
    /// <summary>ClÃƒÂ© de la ressource LibraryIdentityMismatch ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string LibraryIdentityMismatch = "Emulation.Error.Core.LibraryIdentityMismatch";
    /// <summary>ClÃƒÂ© de la ressource MediaEjectFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string MediaEjectFailed = "Emulation.Error.Core.MediaEjectFailed";
    /// <summary>ClÃƒÂ© de la ressource MediaInsertFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string MediaInsertFailed = "Emulation.Error.Core.MediaInsertFailed";
    /// <summary>ClÃƒÂ© de la ressource MediaNotFound ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string MediaNotFound = "Emulation.Error.Core.MediaNotFound";
    /// <summary>ClÃƒÂ© de la ressource MediaRefused ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string MediaRefused = "Emulation.Error.Core.MediaRefused";
    /// <summary>ClÃƒÂ© de la ressource MediaSelectionFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string MediaSelectionFailed = "Emulation.Error.Core.MediaSelectionFailed";
    /// <summary>ClÃƒÂ© de la ressource MediaSlotCreationFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string MediaSlotCreationFailed = "Emulation.Error.Core.MediaSlotCreationFailed";
    /// <summary>ClÃƒÂ© de la ressource ProcessAlreadyInitialized ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string ProcessAlreadyInitialized = "Emulation.Error.Core.ProcessAlreadyInitialized";
    /// <summary>ClÃƒÂ© de la ressource ProcessCommunicationFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string ProcessCommunicationFailed = "Emulation.Error.Core.ProcessCommunicationFailed";
    /// <summary>ClÃƒÂ© de la ressource ProcessNotInitialized ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string ProcessNotInitialized = "Emulation.Error.Core.ProcessNotInitialized";
    /// <summary>ClÃƒÂ© de la ressource ProcessStartFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string ProcessStartFailed = "Emulation.Error.Core.ProcessStartFailed";
    /// <summary>ClÃƒÂ© de la ressource ProcessTimeout ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string ProcessTimeout = "Emulation.Error.Core.ProcessTimeout";
    /// <summary>ClÃƒÂ© de la ressource ProcessUnavailable ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string ProcessUnavailable = "Emulation.Error.Core.ProcessUnavailable";
    /// <summary>ClÃƒÂ© de la ressource RequestedDiskSelectionFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string RequestedDiskSelectionFailed = "Emulation.Error.Core.RequestedDiskSelectionFailed";
    /// <summary>ClÃƒÂ© de la ressource RequestedMediaInsertFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string RequestedMediaInsertFailed = "Emulation.Error.Core.RequestedMediaInsertFailed";
    /// <summary>ClÃƒÂ© de la ressource StartWithoutMediaUnsupported ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string StartWithoutMediaUnsupported = "Emulation.Error.Core.StartWithoutMediaUnsupported";
    /// <summary>ClÃƒÂ© de la ressource StateEmpty ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string StateEmpty = "Emulation.Error.Core.StateEmpty";
    /// <summary>ClÃƒÂ© de la ressource StateRestoreFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string StateRestoreFailed = "Emulation.Error.Core.StateRestoreFailed";
    /// <summary>ClÃƒÂ© de la ressource StateSaveFailed ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string StateSaveFailed = "Emulation.Error.Core.StateSaveFailed";
    /// <summary>ClÃƒÂ© de la ressource UnknownCoreOption ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string UnknownCoreOption = "Emulation.Error.Core.UnknownCoreOption";
    /// <summary>ClÃƒÂ© de la ressource UnknownHostCommand ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string UnknownHostCommand = "Emulation.Error.Core.UnknownHostCommand";
    /// <summary>ClÃƒÂ© de la ressource UnsupportedApiVersion ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string UnsupportedApiVersion = "Emulation.Error.Core.UnsupportedApiVersion";
    /// <summary>ClÃƒÂ© de la ressource UnsupportedContentExtension ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string UnsupportedContentExtension = "Emulation.Error.Core.UnsupportedContentExtension";
    /// <summary>ClÃƒÂ© de la ressource UnsupportedPixelFormat ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string UnsupportedPixelFormat = "Emulation.Error.Core.UnsupportedPixelFormat";
    /// <summary>ClÃƒÂ© de la ressource VideoBufferUnavailable ; sa valeur est rÃƒÂ©solue par le catalogue de localisation.</summary>
    internal const string VideoBufferUnavailable = "Emulation.Error.Core.VideoBufferUnavailable";
    internal const string DestinationTooShort = "Emulation.Error.Buffer.DestinationTooShort";
    internal const string OverlappingBuffers = "Emulation.Error.Buffer.Overlap";
    internal const string BootFileIncomplete = "Emulation.Error.Dreamcast.BootFileIncomplete";
    internal const string BootDiscMissing = "Emulation.Error.Dreamcast.BootDiscMissing";
    internal const string BootRootMissing = "Emulation.Error.Dreamcast.BootRootMissing";
    internal const string BootFileMissing = "Emulation.Error.Dreamcast.BootFileMissing";
    internal const string BootFileTooLarge = "Emulation.Error.Dreamcast.BootFileTooLarge";
    internal const string BootFlashSettingsMissing = "Emulation.Error.Dreamcast.BootFlashSettingsMissing";
    internal const string WorkerState = "Emulation.Error.Dreamcast.WorkerState";
    internal const string StartState = "Emulation.Error.Dreamcast.StartState";
    internal const string UnsupportedGdRomOperation = "Emulation.Error.Dreamcast.UnsupportedGdRomOperation";
    internal const string FlashSettingsSaveFailed = "Emulation.Error.Dreamcast.FlashSettingsSaveFailed";
    internal const string FlashSaveMissing = "Emulation.Error.Dreamcast.FlashSaveMissing";
    internal const string VmuFileMissing = "Emulation.Error.Dreamcast.VmuFileMissing";
    internal const string VmuReadFailed = "Emulation.Error.Dreamcast.VmuReadFailed";
    internal const string VmuCreateFailed = "Emulation.Error.Dreamcast.VmuCreateFailed";
    internal const string NetworkConfigureDcNetMessage21 = "Emulation.Error.Dreamcast.Network.ConfigureDcNetMessage21";
    internal const string NetworkConfigureDcNetMessage22 = "Emulation.Error.Dreamcast.Network.ConfigureDcNetMessage22";
    internal const string NetworkConfigureIpv4Message23 = "Emulation.Error.Dreamcast.Network.ConfigureIpv4Message23";
    internal const string NetworkConfigureIpv4Message24 = "Emulation.Error.Dreamcast.Network.ConfigureIpv4Message24";
    internal const string NetworkConfigureIpv4Message25 = "Emulation.Error.Dreamcast.Network.ConfigureIpv4Message25";
    internal const string NetworkConfigureIpv4Message26 = "Emulation.Error.Dreamcast.Network.ConfigureIpv4Message26";
    internal const string NetworkConfigureIpv4Message27 = "Emulation.Error.Dreamcast.Network.ConfigureIpv4Message27";
    internal const string NetworkConfigureBridgeMessage28 = "Emulation.Error.Dreamcast.Network.ConfigureBridgeMessage28";
    internal const string NetworkParseBridgeIpv4Message29 = "Emulation.Error.Dreamcast.Network.ParseBridgeIpv4Message29";
    internal const string NetworkParseBridgeIpv4Message30 = "Emulation.Error.Dreamcast.Network.ParseBridgeIpv4Message30";
    internal const string NetworkWriteBridgeIpv4Message31 = "Emulation.Error.Dreamcast.Network.WriteBridgeIpv4Message31";
    internal const string NetworkConfigureTcpTunnelMessage32 = "Emulation.Error.Dreamcast.Network.ConfigureTcpTunnelMessage32";
    internal const string NetworkConfigureTcpTunnelMessage33 = "Emulation.Error.Dreamcast.Network.ConfigureTcpTunnelMessage33";
    internal const string NetworkConfigureUdpTunnelMessage34 = "Emulation.Error.Dreamcast.Network.ConfigureUdpTunnelMessage34";
    internal const string NetworkConfigureUdpTunnelMessage35 = "Emulation.Error.Dreamcast.Network.ConfigureUdpTunnelMessage35";
    internal const string NetworkConfigureUdpTunnelMessage36 = "Emulation.Error.Dreamcast.Network.ConfigureUdpTunnelMessage36";
    internal const string NetworkConfigureTcpListenerMessage37 = "Emulation.Error.Dreamcast.Network.ConfigureTcpListenerMessage37";
    internal const string NetworkReadCidrMessage38 = "Emulation.Error.Dreamcast.Network.ReadCidrMessage38";
    internal const string NetworkMacUnicastRequired = "Emulation.Error.Dreamcast.Network.MacUnicastRequired";
    internal const string NetworkInvalidEthernetMode = "Emulation.Error.Dreamcast.Network.InvalidEthernetMode";
    internal const string NetworkEthernetSwitchRequired = "Emulation.Error.Dreamcast.Network.EthernetSwitchRequired";
    internal const string NetworkGatewayRequired = "Emulation.Error.Dreamcast.Network.GatewayRequired";
    internal const string NetworkUplinkChoice = "Emulation.Error.Dreamcast.Network.UplinkChoice";
    internal const string NetworkTunnelPeerRequired = "Emulation.Error.Dreamcast.Network.TunnelPeerRequired";
    internal const string NetworkUdpVersionMismatch = "Emulation.Error.Dreamcast.Network.UdpVersionMismatch";
    internal const string NetworkTapAdapterRequired = "Emulation.Error.Dreamcast.Network.TapAdapterRequired";
    internal const string NetworkEndpointRequired = "Emulation.Error.Dreamcast.Network.EndpointRequired";
    internal const string NetworkSessionNotConfigured = "Emulation.Error.Dreamcast.Network.SessionNotConfigured";
    internal const string RebootToBios = "Emulation.Error.Dreamcast.RebootToBios";
    internal const string NativeMemoryMappingDisabled = "Emulation.Error.Dreamcast.NativeMemoryMappingDisabled";
    internal const string NativeMemoryMappingEnabled = "Emulation.Error.Dreamcast.NativeMemoryMappingEnabled";
    internal const string FirmwareImageLoaded = "Emulation.Error.Dreamcast.FirmwareImageLoaded";
    internal const string DreamcastStateIncompatibleRamSize = "Emulation.Error.Dreamcast.State.IncompatibleRamSize";
    internal const string DreamcastStateReadOverflow = "Emulation.Error.Dreamcast.State.ReadOverflow";
    internal const string DreamcastStateWriteOverflow = "Emulation.Error.Dreamcast.State.WriteOverflow";
    internal const string DreamcastStateInvalidPosition = "Emulation.Error.Dreamcast.State.InvalidPosition";
    internal const string DreamcastStateInvalidVideoConfiguration = "Emulation.Error.Dreamcast.State.InvalidVideoConfiguration";
    internal const string DreamcastStateSavedBytes = "Emulation.Error.Dreamcast.State.SavedBytes";
    internal const string DreamcastStateLoadedBytes = "Emulation.Error.Dreamcast.State.LoadedBytes";
    internal const string DcNetDisconnected = "Emulation.Error.Dreamcast.DcNet.Disconnected";
    internal const string DcNetDiscoveryFailed = "Emulation.Error.Dreamcast.DcNet.DiscoveryFailed";
    internal const string DcNetConnectedEthernet = "Emulation.Error.Dreamcast.DcNet.ConnectedEthernet";
    internal const string DcNetConnectedModem = "Emulation.Error.Dreamcast.DcNet.ConnectedModem";
    internal const string DcNetConnectionError = "Emulation.Error.Dreamcast.DcNet.ConnectionError";
    internal const string DcNetConnectionFailed = "Emulation.Error.Dreamcast.DcNet.ConnectionFailed";
    internal const string DcNetSocketError = "Emulation.Error.Dreamcast.DcNet.SocketError";
    internal const string DcNetInvalidFrameSize = "Emulation.Error.Dreamcast.DcNet.InvalidFrameSize";
    internal const string DcNetDiscoveryNoReply = "Emulation.Error.Dreamcast.DcNet.DiscoveryNoReply";
    internal const string DcNetDiscoveryPing = "Emulation.Error.Dreamcast.DcNet.DiscoveryPing";
    internal const string DcNetEthernetBufferFull = "Emulation.Error.Dreamcast.DcNet.EthernetBufferFull";
    internal const string DcNetPppBufferFull = "Emulation.Error.Dreamcast.DcNet.PppBufferFull";
    internal const string DreamcastAudioInvalidPendingSampleCount = "Emulation.Error.Dreamcast.Audio.InvalidPendingSampleCount";
    internal const string DreamcastLoadingGame = "Emulation.Error.Dreamcast.Content.LoadingGame";
    internal const string DreamcastBiosMissing = "Emulation.Error.Dreamcast.Content.BiosMissing";
    internal const string DreamcastUsingHle = "Emulation.Error.Dreamcast.Content.UsingHle";
    internal const string DreamcastRealBiosRequired = "Emulation.Error.Dreamcast.Content.RealBiosRequired";
    internal const string InvalidVmuDefaultImage = "Emulation.Error.Dreamcast.Vmu.InvalidDefaultImage";
    internal const string VmuStorageError = "Emulation.Error.Dreamcast.Vmu.StorageError";
    internal const string VmuInitializeEmpty = "Emulation.Error.Dreamcast.Vmu.InitializeEmpty";
    internal const string DreamcastVideoDeviceContextFailed = "Emulation.Error.Dreamcast.Video.DeviceContextFailed";
    internal const string DreamcastVideoPixelFormatFailed = "Emulation.Error.Dreamcast.Video.PixelFormatFailed";
    internal const string DreamcastVideoContextFailed = "Emulation.Error.Dreamcast.Video.ContextFailed";
    internal const string GamePatchRenderToTexture = "Emulation.Error.Dreamcast.Compatibility.RenderToTexture";
    internal const string GamePatchTranslucentDepth = "Emulation.Error.Dreamcast.Compatibility.TranslucentDepth";
    internal const string GamePatchExtraDepthScale = "Emulation.Error.Dreamcast.Compatibility.ExtraDepthScale";
    internal const string GamePatchVgaUnsupported = "Emulation.Error.Dreamcast.Compatibility.VgaUnsupported";
    internal const string GamePatchRgbUnsupported = "Emulation.Error.Dreamcast.Compatibility.RgbUnsupported";
    internal const string GamePatchRealBios = "Emulation.Error.Dreamcast.Compatibility.RealBios";
    internal const string GamePatchHleBios = "Emulation.Error.Dreamcast.Compatibility.HleBios";
    internal const string GamePatchNtsc = "Emulation.Error.Dreamcast.Compatibility.Ntsc";
    internal const string GamePatchPal = "Emulation.Error.Dreamcast.Compatibility.Pal";
    internal const string GamePatchFramebuffer = "Emulation.Error.Dreamcast.Compatibility.Framebuffer";
    internal const string GamePatchEnglish = "Emulation.Error.Dreamcast.Compatibility.English";
    internal const string GamePatchDepthInterpolation = "Emulation.Error.Dreamcast.Compatibility.DepthInterpolation";
    internal const string GamePatchTransparentLayers = "Emulation.Error.Dreamcast.Compatibility.TransparentLayers";
    internal const string GamePatchDcNet = "Emulation.Error.Dreamcast.Compatibility.DcNet";
    internal const string GamePatchProductId = "Emulation.Error.Dreamcast.Compatibility.ProductId";
    internal const string GamePatchJapanToUsa = "Emulation.Error.Dreamcast.Compatibility.JapanToUsa";
    internal const string GamePatchJapanToEurope = "Emulation.Error.Dreamcast.Compatibility.JapanToEurope";
    internal const string GamePatchUsaToEurope = "Emulation.Error.Dreamcast.Compatibility.UsaToEurope";
    internal const string GamePatchUsaToJapan = "Emulation.Error.Dreamcast.Compatibility.UsaToJapan";
    internal const string GamePatchEuropeToUsa = "Emulation.Error.Dreamcast.Compatibility.EuropeToUsa";
    internal const string GamePatchEuropeToJapan = "Emulation.Error.Dreamcast.Compatibility.EuropeToJapan";
    internal const string GamePatchMissingRegion = "Emulation.Error.Dreamcast.Compatibility.MissingRegion";
    internal const string BbaInvalidReceiveQueueCount = "Emulation.Error.Dreamcast.Bba.InvalidReceiveQueueCount";
    internal const string BbaInvalidFrameLength = "Emulation.Error.Dreamcast.Bba.InvalidFrameLength";
    internal const string FirmwareImageSaveFailed = "Emulation.Error.Dreamcast.Firmware.FirmwareImageSaveFailed";
    internal const string FirmwareImageSaved = "Emulation.Error.Dreamcast.Firmware.FirmwareImageSaved";
    internal const string FlashInvalidAccessSize = "Emulation.Error.Dreamcast.Firmware.FlashInvalidAccessSize";
    internal const string FlashUnknownWriteMode = "Emulation.Error.Dreamcast.Firmware.FlashUnknownWriteMode";
    internal const string FlashUnexpectedWrite = "Emulation.Error.Dreamcast.Firmware.FlashUnexpectedWrite";
    internal const string FlashEraseChip = "Emulation.Error.Dreamcast.Firmware.FlashEraseChip";
    internal const string FlashEraseSector = "Emulation.Error.Dreamcast.Firmware.FlashEraseSector";
    internal const string FlashInvalidStateWrite = "Emulation.Error.Dreamcast.Firmware.FlashInvalidStateWrite";
    internal const string FlashProtectionAddress = "Emulation.Error.Dreamcast.Firmware.FlashProtectionAddress";
    internal const string FlashUnknownSelectAddress = "Emulation.Error.Dreamcast.Firmware.FlashUnknownSelectAddress";
    internal const string FlashInvalidPartition = "Emulation.Error.Dreamcast.Firmware.FlashInvalidPartition";
    internal const string FlashResetPartition = "Emulation.Error.Dreamcast.Firmware.FlashResetPartition";
    internal const string FlashAllocationFull = "Emulation.Error.Dreamcast.Firmware.FlashAllocationFull";
    internal const string FlashInvalidBlockCrc = "Emulation.Error.Dreamcast.Firmware.FlashInvalidBlockCrc";
    internal const string GdRomInvalidInternalState = "Emulation.Error.Dreamcast.GdRom.InvalidInternalState";
    internal const string GdRomInvalidControlContext = "Emulation.Error.Dreamcast.GdRom.InvalidControlContext";
    internal const string GdRomATAIDENTIFYDEVOffsetLen = "Emulation.Error.Dreamcast.GdRom.ATAIDENTIFYDEVOffsetLen";
    internal const string GdRomUnknownATACommand = "Emulation.Error.Dreamcast.GdRom.UnknownATACommand";
    internal const string GdRomUnhandledGDROMState = "Emulation.Error.Dreamcast.GdRom.UnhandledGDROMState";
    internal const string GdRomInvalidGDROMDMABufferSize = "Emulation.Error.Dreamcast.GdRom.InvalidGDROMDMABufferSize";
    internal const string GdRomInvalidOpticalTrackCount = "Emulation.Error.Dreamcast.GdRom.InvalidOpticalTrackCount";
    internal const string GdRomInvalidGDROMPIOBufferState = "Emulation.Error.Dreamcast.GdRom.InvalidGDROMPIOBufferState";
    internal const string GdRomGDROMReadFromGDBYCTLLO = "Emulation.Error.Dreamcast.GdRom.GDROMReadFromGDBYCTLLO";
    internal const string GdRomGDROMReadFromGDBYCTLHI = "Emulation.Error.Dreamcast.GdRom.GDROMReadFromGDBYCTLHI";
    internal const string GdRomGDROMBadSizeOnDATAREGRead = "Emulation.Error.Dreamcast.GdRom.GDROMBadSizeOnDATAREGRead";
    internal const string GdRomGDROMIllegalReadFromDATAUnderflow = "Emulation.Error.Dreamcast.GdRom.GDROMIllegalReadFromDATAUnderflow";
    internal const string GdRomGDROMReadFromDriveSel = "Emulation.Error.Dreamcast.GdRom.GDROMReadFromDriveSel";
    internal const string GdRomGDROMReadFromERRORRegister = "Emulation.Error.Dreamcast.GdRom.GDROMReadFromERRORRegister";
    internal const string GdRomGDROMReadFromINTREASONRegister = "Emulation.Error.Dreamcast.GdRom.GDROMReadFromINTREASONRegister";
    internal const string GdRomGDROMUnhandledReadFromAddressSize = "Emulation.Error.Dreamcast.GdRom.GDROMUnhandledReadFromAddressSize";
    internal const string GdRomGDROMWriteToGDBYCTLLOSize = "Emulation.Error.Dreamcast.GdRom.GDROMWriteToGDBYCTLLOSize";
    internal const string GdRomGDROMWriteToGDBYCTLHISize = "Emulation.Error.Dreamcast.GdRom.GDROMWriteToGDBYCTLHISize";
    internal const string GdRomGDROMBadSizeOnDATAREG = "Emulation.Error.Dreamcast.GdRom.GDROMBadSizeOnDATAREG";
    internal const string GdRomGDROMIllegalWriteToDATA = "Emulation.Error.Dreamcast.GdRom.GDROMIllegalWriteToDATA";
    internal const string GdRomGDDRVSELSlaveDriveSelected = "Emulation.Error.Dreamcast.GdRom.GDDRVSELSlaveDriveSelected";
    internal const string GdRomGDROMWriteToGDFEATURES = "Emulation.Error.Dreamcast.GdRom.GDROMWriteToGDFEATURES";
    internal const string GdRomGDROMWriteToSecCount = "Emulation.Error.Dreamcast.GdRom.GDROMWriteToSecCount";
    internal const string GdRomGDROMWriteToSecNumNotPossible = "Emulation.Error.Dreamcast.GdRom.GDROMWriteToSecNumNotPossible";
    internal const string GdRomGDROMBadSizeOnGDCOMMANDReg = "Emulation.Error.Dreamcast.GdRom.GDROMBadSizeOnGDCOMMANDReg";
    internal const string GdRomATACommandToSlaveDriveIgnored = "Emulation.Error.Dreamcast.GdRom.ATACommandToSlaveDriveIgnored";
    internal const string GdRomGDROMUnhandledWriteToAddressSize = "Emulation.Error.Dreamcast.GdRom.GDROMUnhandledWriteToAddressSize";
    internal const string GdRomSense = "Emulation.Error.Dreamcast.GdRom.Sense";
    internal const string GdRomSPICommand = "Emulation.Error.Dreamcast.GdRom.SPICommand";
    internal const string GdRomParams = "Emulation.Error.Dreamcast.GdRom.Params";
    internal const string GdRomSPIUnknownX70 = "Emulation.Error.Dreamcast.GdRom.SPIUnknownX70";
    internal const string GdRomSPIUnknownX71 = "Emulation.Error.Dreamcast.GdRom.SPIUnknownX71";
    internal const string GdRomGDROMUnhandledSegaSPIFrame = "Emulation.Error.Dreamcast.GdRom.GDROMUnhandledSegaSPIFrame";
    internal const string GdRomSPIREQMODECdRomSpeedFlags = "Emulation.Error.Dreamcast.GdRom.SPIREQMODECdRomSpeedFlags";
    internal const string GdRomSPICDPLAYParamType = "Emulation.Error.Dreamcast.GdRom.SPICDPLAYParamType";
    internal const string GdRomCDDAStartAddrEndAddrRepeatsStatusCurrAddr = "Emulation.Error.Dreamcast.GdRom.CDDAStartAddrEndAddrRepeatsStatusCurrAddr";
    internal const string GdRomSPICDREADSectorSizeDMA = "Emulation.Error.Dreamcast.GdRom.SPICDREADSectorSizeDMA";
    internal const string GdRomSPICDSEEKParamType = "Emulation.Error.Dreamcast.GdRom.SPICDSEEKParamType";
    internal const string GdRomGdGetSubcode = "Emulation.Error.Dreamcast.GdRom.GdGetSubcode";
    internal const string GdRomGdGetSubcodeFormatMediaCatalogNumber = "Emulation.Error.Dreamcast.GdRom.GdGetSubcodeFormatMediaCatalogNumber";
    internal const string GdRomSPIREQSTATStatusFmtFad = "Emulation.Error.Dreamcast.GdRom.SPIREQSTATStatusFmtFad";
    internal const string GdRomSPIREQSESStatus = "Emulation.Error.Dreamcast.GdRom.SPIREQSESStatus";
    internal const string GdRomInvalidGDROMCDDASampleIndex = "Emulation.Error.Dreamcast.GdRom.InvalidGDROMCDDASampleIndex";
    internal const string MemoryBiosMirrorRead = "Emulation.Error.Dreamcast.Memory.BiosMirrorRead";
    internal const string MemoryFlashMirrorRead = "Emulation.Error.Dreamcast.Memory.FlashMirrorRead";
    internal const string MemoryArea0Read = "Emulation.Error.Dreamcast.Memory.Area0Read";
    internal const string MemoryBootRomWrite = "Emulation.Error.Dreamcast.Memory.BootRomWrite";
    internal const string MemoryArea0Write = "Emulation.Error.Dreamcast.Memory.Area0Write";
    internal const string MemoryExternalRead = "Emulation.Error.Dreamcast.Memory.ExternalRead";
    internal const string MemoryExternalWrite = "Emulation.Error.Dreamcast.Memory.ExternalWrite";
    internal const string MemoryNativePointers = "Emulation.Error.Dreamcast.Memory.NativePointers";
    internal const string MemoryRegionPointers = "Emulation.Error.Dreamcast.Memory.RegionPointers";
    internal const string ModemUnsupportedDspAccess = "Emulation.Error.Dreamcast.Modem.UnsupportedDspAccess";
    internal const string ModemInvalidContext = "Emulation.Error.Dreamcast.Modem.InvalidContext";
    internal const string NetworkOnlineState = "Emulation.Error.Dreamcast.Network.OnlineState";
}
