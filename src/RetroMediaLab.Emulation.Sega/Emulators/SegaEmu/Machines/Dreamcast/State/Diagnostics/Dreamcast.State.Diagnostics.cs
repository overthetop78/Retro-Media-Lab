using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastStateDiagnostics
{
    internal static string IncompatibleRamSize => ExceptionText.Get(CoreErrorResourceKeys.DreamcastStateIncompatibleRamSize);
    internal static string InvalidPosition => ExceptionText.Get(CoreErrorResourceKeys.DreamcastStateInvalidPosition);
    internal static string InvalidVideoConfiguration => ExceptionText.Get(CoreErrorResourceKeys.DreamcastStateInvalidVideoConfiguration);
    internal static string ReadOverflow(long offset, long limit, long size) =>
        ExceptionText.Get(CoreErrorResourceKeys.DreamcastStateReadOverflow, offset, limit, size);
    internal static string WriteOverflow(long offset, long limit, long size) =>
        ExceptionText.Get(CoreErrorResourceKeys.DreamcastStateWriteOverflow, offset, limit, size);
    internal static string SavedBytes(long size) => ExceptionText.Get(CoreErrorResourceKeys.DreamcastStateSavedBytes, size);
    internal static string LoadedBytes(long size) => ExceptionText.Get(CoreErrorResourceKeys.DreamcastStateLoadedBytes, size);
}
