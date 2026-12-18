using System.Diagnostics;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct ExecutionDiagnostics(
        long Entries, long Installations, long Retirements, int Cached,
        long TotalTicks, long CompilationTicks, long ExecutionTicks,
        int UniqueBuildAddresses);

    internal sealed unsafe partial class ExecutionEngine
    {
        private long _diagnosticEntries;
        private Timing? _timing;
        private ulong _timingEpoch;

        private sealed class Timing
        {
            internal long Total, Compilation, Execution;
            internal readonly HashSet<ulong> Addresses = [];
        }

        internal void EnableTiming(bool enabled)
        {
            EnsureOwner();
            if (_running) throw new InvalidOperationException(IrErrors.FrameBusy);
            _timingEpoch = checked(_timingEpoch + 1);
            _compilations.ProfilingEpoch = _timingEpoch;
            _timing = enabled ? new Timing() : null;
            _compilations.MeasureAcquisition = enabled;
        }

        internal ExecutionDiagnostics GetDiagnostics()
        {
            EnsureOwner();
            return GetSnapshotDiagnostics();
        }

        // The frontend owner serializes this read with Run/Dispose.
        internal ExecutionDiagnostics GetSnapshotDiagnostics()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_running && _ownerThread != Environment.CurrentManagedThreadId)
                throw new InvalidOperationException(IrErrors.FrameBusy);
            return new(_diagnosticEntries, _bindings.Installations,
                _bindings.Retirements, _bindings.Count,
                _timing?.Total ?? 0, _timing?.Compilation ?? 0,
                _timing?.Execution ?? 0, _timing?.Addresses.Count ?? 0);
        }

        private void ObserveInstallation(BlockBinding binding)
            => _timing?.Addresses.Add(binding.Key.Pc);
    }
}
