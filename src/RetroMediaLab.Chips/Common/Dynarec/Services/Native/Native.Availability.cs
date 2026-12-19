using System.ComponentModel;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Native
{
    internal readonly record struct Availability(UnavailableReason Reason, bool Retryable);

    internal static class AvailabilityErrors
    {
        internal const int WindowsAccessDenied = 5;
        internal const int WindowsNotEnoughMemory = 8;
        internal const int WindowsOutOfMemory = 14;
        internal const int WindowsCommitmentLimit = 1455;
        internal const int WindowsDynamicCodeBlocked = 1655;
        internal const int UnixPermission = 1;
        internal const int UnixNoMemory = 12;
        internal const int UnixAccessDenied = 13;
        internal const int LinuxNotImplemented = 38;
        internal const int LinuxNotSupported = 95;
        internal const int DarwinNotSupported = 45;
        internal const int DarwinBusy = 16;
    }

    internal static bool TryClassifyUnavailable(Exception exception, out Availability availability)
    {
        availability = default;
        if (exception is UnavailableException unavailable)
        {
            bool retry = unavailable.Reason is UnavailableReason.ExecutableMemory or UnavailableReason.CompilerBusy;
            availability = new Availability(unavailable.Reason, retry);
            return true;
        }
        if (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            availability = new Availability(UnavailableReason.NativeLibrary, false);
            return true;
        }
        if (exception is PlatformNotSupportedException)
        {
            availability = new Availability(UnavailableReason.UnsupportedAbi, false);
            return true;
        }
        if (exception is OutOfMemoryException)
        {
            availability = new Availability(UnavailableReason.ExecutableMemory, true);
            return true;
        }
        if (exception is Win32Exception native)
        {
            int error = native.NativeErrorCode;
            bool memory;
            bool policy;
            if (OperatingSystem.IsWindows())
            {
                memory = error is AvailabilityErrors.WindowsNotEnoughMemory or
                    AvailabilityErrors.WindowsOutOfMemory or AvailabilityErrors.WindowsCommitmentLimit;
                policy = error is AvailabilityErrors.WindowsAccessDenied or AvailabilityErrors.WindowsDynamicCodeBlocked;
            }
            else
            {
                memory = error == AvailabilityErrors.UnixNoMemory;
                policy = error is AvailabilityErrors.UnixPermission or AvailabilityErrors.UnixAccessDenied;
                policy |= OperatingSystem.IsLinux() &&
                    error is AvailabilityErrors.LinuxNotImplemented or AvailabilityErrors.LinuxNotSupported;
                policy |= OperatingSystem.IsMacOS() &&
                    error is AvailabilityErrors.DarwinNotSupported or AvailabilityErrors.DarwinBusy;
            }
            if (memory || policy)
            {
                availability = new Availability(UnavailableReason.ExecutableMemory, memory);
                return true;
            }
        }
        if (exception is AggregateException aggregate && aggregate.InnerExceptions.Count != 0)
        {
            bool retryable = true;
            Availability selected = default;
            bool first = true;
            foreach (Exception inner in aggregate.InnerExceptions)
            {
                if (!TryClassifyUnavailable(inner, out Availability classified))
                    return false;
                if (first || !classified.Retryable)
                    selected = classified;
                first = false;
                retryable &= classified.Retryable;
            }
            availability = selected with { Retryable = retryable };
            return true;
        }
        return false;
    }
}
