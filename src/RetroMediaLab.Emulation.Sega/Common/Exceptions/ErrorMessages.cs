namespace RetroMediaLab.Emulation.Sega.Common.Exceptions;

/// <summary>Messages de validation et d'exécution du module, résolus par ExceptionText.</summary>
internal static class ErrorMessages
{
    internal static string BbaInvalidReceiveQueueCount() => ExceptionText.Get(CoreErrorResourceKeys.BbaInvalidReceiveQueueCount);
    internal static string BbaInvalidFrameLength() => ExceptionText.Get(CoreErrorResourceKeys.BbaInvalidFrameLength);
    internal static string GamePatchProductId(string productId) => ExceptionText.Get(CoreErrorResourceKeys.GamePatchProductId, productId);
    internal static string DreamcastVideoDeviceContextFailed() => ExceptionText.Get(CoreErrorResourceKeys.DreamcastVideoDeviceContextFailed);
    internal static string DreamcastVideoPixelFormatFailed() => ExceptionText.Get(CoreErrorResourceKeys.DreamcastVideoPixelFormatFailed);
    internal static string DreamcastVideoContextFailed() => ExceptionText.Get(CoreErrorResourceKeys.DreamcastVideoContextFailed);
    internal static string InvalidVmuDefaultImage() => ExceptionText.Get(CoreErrorResourceKeys.InvalidVmuDefaultImage);
    internal static string VmuStorageError(string port, string error) => ExceptionText.Get(CoreErrorResourceKeys.VmuStorageError, port, error);
    internal static string VmuInitializeEmpty(string port) => ExceptionText.Get(CoreErrorResourceKeys.VmuInitializeEmpty, port);
    internal static string DreamcastLoadingGame(string path) => ExceptionText.Get(CoreErrorResourceKeys.DreamcastLoadingGame, path);
    internal static string DreamcastBiosMissing(string path) => ExceptionText.Get(CoreErrorResourceKeys.DreamcastBiosMissing, path);
    internal static string DreamcastUsingHle() => ExceptionText.Get(CoreErrorResourceKeys.DreamcastUsingHle);
    internal static string DreamcastRealBiosRequired() => ExceptionText.Get(CoreErrorResourceKeys.DreamcastRealBiosRequired);

    internal static string CoreNotInitialized() => ExceptionText.Get(CoreErrorResourceKeys.CoreNotInitialized);
    internal static string MediaNotFound() => ExceptionText.Get(CoreErrorResourceKeys.MediaNotFound);
    internal static string StartWithoutMediaUnsupported() => ExceptionText.Get(CoreErrorResourceKeys.StartWithoutMediaUnsupported);
    internal static string ContentRefused() => ExceptionText.Get(CoreErrorResourceKeys.ContentRefused);
    internal static string StateSaveFailed() => ExceptionText.Get(CoreErrorResourceKeys.StateSaveFailed);
    internal static string StateEmpty() => ExceptionText.Get(CoreErrorResourceKeys.StateEmpty);
    internal static string StateRestoreFailed() => ExceptionText.Get(CoreErrorResourceKeys.StateRestoreFailed);
    internal static string CoreNotLoaded() => ExceptionText.Get(CoreErrorResourceKeys.CoreNotLoaded);
    internal static string CorePathNotAbsolute() => ExceptionText.Get(CoreErrorResourceKeys.CorePathNotAbsolute);
    internal static string CoreNotFound() => ExceptionText.Get(CoreErrorResourceKeys.CoreNotFound);
    internal static string ArchiveMissingLibrary() => ExceptionText.Get(CoreErrorResourceKeys.ArchiveMissingLibrary);
    internal static string DownloadedCoreNotPe() => ExceptionText.Get(CoreErrorResourceKeys.DownloadedCoreNotPe);
    internal static string DownloadedCoreInvalidPe() => ExceptionText.Get(CoreErrorResourceKeys.DownloadedCoreInvalidPe);
    internal static string DownloadedCoreWrongArchitecture() => ExceptionText.Get(CoreErrorResourceKeys.DownloadedCoreWrongArchitecture);
    internal static string MediaEjectFailed() => ExceptionText.Get(CoreErrorResourceKeys.MediaEjectFailed);
    internal static string RequestedDiskSelectionFailed() => ExceptionText.Get(CoreErrorResourceKeys.RequestedDiskSelectionFailed);
    internal static string RequestedMediaInsertFailed() => ExceptionText.Get(CoreErrorResourceKeys.RequestedMediaInsertFailed);
    internal static string MediaSlotCreationFailed() => ExceptionText.Get(CoreErrorResourceKeys.MediaSlotCreationFailed);
    internal static string MediaRefused() => ExceptionText.Get(CoreErrorResourceKeys.MediaRefused);
    internal static string MediaSelectionFailed() => ExceptionText.Get(CoreErrorResourceKeys.MediaSelectionFailed);
    internal static string MediaInsertFailed() => ExceptionText.Get(CoreErrorResourceKeys.MediaInsertFailed);
    internal static string DiskControlUnavailable() => ExceptionText.Get(CoreErrorResourceKeys.DiskControlUnavailable);
    internal static string DiskControlIncomplete() => ExceptionText.Get(CoreErrorResourceKeys.DiskControlIncomplete);
    internal static string UnknownCoreOption() => ExceptionText.Get(CoreErrorResourceKeys.UnknownCoreOption);
    internal static string UnsupportedPixelFormat(int value) => ExceptionText.Get(CoreErrorResourceKeys.UnsupportedPixelFormat, value);
    internal static string InvalidOptionValue(string value, string key) => ExceptionText.Get(CoreErrorResourceKeys.InvalidOptionValue, value, key);
    internal static string UnsupportedApiVersion(uint version) => ExceptionText.Get(CoreErrorResourceKeys.UnsupportedApiVersion, version);
    internal static string LibraryIdentityMismatch(string? name) => ExceptionText.Get(CoreErrorResourceKeys.LibraryIdentityMismatch, name ?? string.Empty);
    internal static string UnsupportedContentExtension(string extension) => ExceptionText.Get(CoreErrorResourceKeys.UnsupportedContentExtension, extension);
    internal static string InvalidStateSize(nuint size) => ExceptionText.Get(CoreErrorResourceKeys.InvalidStateSize, size);

    internal static string DestinationTooShort() => ExceptionText.Get(CoreErrorResourceKeys.DestinationTooShort);
    internal static string OverlappingBuffers() => ExceptionText.Get(CoreErrorResourceKeys.OverlappingBuffers);
    internal static string BootFileIncomplete() => ExceptionText.Get(CoreErrorResourceKeys.BootFileIncomplete);
    internal static string BootDiscMissing() => ExceptionText.Get(CoreErrorResourceKeys.BootDiscMissing);
    internal static string BootRootMissing() => ExceptionText.Get(CoreErrorResourceKeys.BootRootMissing);
    internal static string BootFileMissing(string name) => ExceptionText.Get(CoreErrorResourceKeys.BootFileMissing, name);
    internal static string BootFileTooLarge(uint size) => ExceptionText.Get(CoreErrorResourceKeys.BootFileTooLarge, size);
    internal static string BootFlashSettingsMissing() => ExceptionText.Get(CoreErrorResourceKeys.BootFlashSettingsMissing);
    internal static string WorkerState() => ExceptionText.Get(CoreErrorResourceKeys.WorkerState);
    internal static string StartState(int state) => ExceptionText.Get(CoreErrorResourceKeys.StartState, state);
    internal static string UnsupportedGdRomOperation(string operation) => ExceptionText.Get(CoreErrorResourceKeys.UnsupportedGdRomOperation, operation);
    internal static string FlashSettingsSaveFailed(string block) => ExceptionText.Get(CoreErrorResourceKeys.FlashSettingsSaveFailed, block);
    internal static string FlashSaveMissing() => ExceptionText.Get(CoreErrorResourceKeys.FlashSaveMissing);
    internal static string VmuFileMissing(string path) => ExceptionText.Get(CoreErrorResourceKeys.VmuFileMissing, path);
    internal static string VmuReadFailed(string path) => ExceptionText.Get(CoreErrorResourceKeys.VmuReadFailed, path);
    internal static string VmuCreateFailed(string path) => ExceptionText.Get(CoreErrorResourceKeys.VmuCreateFailed, path);
    internal static string RebootToBios() => ExceptionText.Get(CoreErrorResourceKeys.RebootToBios);
}


