namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class NativeRuntime
    {
        partial void CountInvalidation();
        partial void CountCapacityRetirement();
        partial void CountArenaRetirement();
        partial void CountRun();
        partial void CountInstallation();
        partial void CountCompilation();
        partial void CountLookup();
        partial void CountNativeExit(TranslationLocation from, in NativeExecutionResult result, ulong executed);

#if RML_DYNAREC_COUNTERS
        private readonly ulong[] _nativeExits = new ulong[Enum.GetValues<ExitReason>().Length];
        private ulong _runCalls, _installations, _executedUnits, _lookups;
        private ulong _invalidations, _capacityRetirements, _arenaRetirements;
        partial void CountInvalidation() => _invalidations++;
        partial void CountCapacityRetirement() => _capacityRetirements++;
        partial void CountArenaRetirement() => _arenaRetirements++;

        private ulong _compilations, _missInstalls, _missHits, _emptyMisses, _sameDomain, _continuations;
        private bool _afterMiss;
        internal Action<TranslationLocation, TranslationLocation>? ObserveMissing { get; set; }
        internal Action<Dictionary<string, ulong>>? AppendCounters { get; set; }

        partial void CountRun()
        {
            _runCalls++;
            _afterMiss = false;
        }

        partial void CountCompilation() => _compilations++;

        partial void CountInstallation()
        {
            _installations++;
            if (_afterMiss) _missInstalls++;
            _afterMiss = false;
        }

        partial void CountLookup()
        {
            _lookups++;
            if (_afterMiss) _missHits++;
            _afterMiss = false;
        }

        partial void CountNativeExit(TranslationLocation from, in NativeExecutionResult result, ulong executed)
        {
            _nativeExits[(int)result.Reason]++;
            _executedUnits += executed;
            if (result.Reason != ExitReason.CodeMissing) return;
            _afterMiss = result.Pending == Pending.None;
            if (executed == 0) _emptyMisses++;
            if (result.Location.Continuation != 0) _continuations++;
            if (TranslationDomainKey.From(result.Location) == TranslationDomainKey.From(from)) _sameDomain++;
            ObserveMissing?.Invoke(from, result.Location);
        }
#endif

        // The benchmark reads a snapshot between slices, with all owners idle.
        internal IReadOnlyDictionary<string, ulong>? SnapshotCounters()
        {
#if RML_DYNAREC_COUNTERS
            ulong tables = 0, tableBytes = 0, entries = 0, empty = 0, single = 0, largest = 0;
            var images = new HashSet<PublishedImage>();
            foreach (BindingDomain domain in _domains.Values)
            {
                ulong count = (ulong)domain.EntryCount;
                if (count == 0) empty++;
                if (count == 1) single++;
                largest = Math.Max(largest, count);
                entries += count;
                tables += (ulong)domain.TableCount;
                tableBytes += domain.TableBytes;
                domain.CollectImages(images);
            }
            ulong codeBytes = 0;
            foreach (PublishedImage image in images) codeBytes += (ulong)image.CodeBytes;
            var counters = new Dictionary<string, ulong>
            {
                ["RunCalls"] = _runCalls,
                ["Installations"] = _installations,
                ["ActiveBindings"] = (ulong)_retirementOrder.Count,
                ["CapacityRetirements"] = _capacityRetirements,
                ["ArenaRetirements"] = _arenaRetirements,
                ["Invalidations"] = _invalidations,
                ["MemoryWrites"] = _memory.WriteNotifications,
                ["MemoryChanges"] = _memory.ChangeNotifications,
                ["MemoryNotifications"] = _memory.ObserverNotifications,
                ["Domains"] = (ulong)_domains.Count,
                ["ActiveDomains"] = (ulong)_domains.Count - empty,
                ["EmptyDomains"] = empty,
                ["SingleEntryDomains"] = single,
                ["LargestDomain"] = largest,
                ["Entries"] = entries,
                ["Tables"] = tables,
                ["TableBytes"] = tableBytes,
                ["CodeBytes"] = codeBytes,
                ["LookupHits"] = _lookups - _installations,
                ["Compilations"] = _compilations,
                ["MissingToInstall"] = _missInstalls,
                ["MissingToExisting"] = _missHits,
                ["MissingWithoutExecution"] = _emptyMisses,
                ["MissingSameDomain"] = _sameDomain,
                ["MissingToContinuation"] = _continuations,
                ["ExecutedUnits"] = _executedUnits
            };
            foreach (var reason in Enum.GetValues<ExitReason>())
                counters[reason.ToString()] = _nativeExits[(int)reason];
            AppendCounters?.Invoke(counters);
            return counters;
#else
            return null;
#endif
        }
    }
}
