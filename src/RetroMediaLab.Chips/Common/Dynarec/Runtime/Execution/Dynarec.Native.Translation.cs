namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class NativeRuntime
    {
        internal bool HasEntry(TranslationLocation location)
        {
            EnsureOwner();
            return _domains.TryGetValue(TranslationDomainKey.From(location), out BindingDomain? domain)
                && domain.TryGet(location.Pc, out _);
        }

        private BindingDomain Domain(TranslationLocation location)
        {
            TranslationDomainKey key = TranslationDomainKey.From(location);
            if (_domains.TryGetValue(key, out BindingDomain? domain)) return domain;
            domain = new BindingDomain(_execution, _memory, _frontend.IsCurrent,
                _dispatch, key, _layout.Key, _missing!.Code.Address);
            try { _domains.Add(key, domain); }
            catch { domain.Dispose(); throw; }
            return domain;
        }

        private void Install(BindingDomain domain, TranslationLocation location)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            IrRegion region = _frontend.Translate(location, _memory);
            if (region.Identity != _identity || region.StateBytes != _stateBytes || region.Location != location)
                throw Errors.Create(ErrorCode.Graph);
            CodeFingerprint key = Fingerprint(region, _layout, _memory.Layout, _services, _dispatch);
            SharedCodeCache.CodeLease? lease = _codeCache.Acquire(key, () =>
            {
                CompiledRegionImage compiled = _backend.Compile(region, _layout, _memory.Layout,
                    _services, _dispatch, _entryFrame);
                return PublishWithCapacityRecovery(compiled);
            });
            try { domain.Install(location, lease, region.Dependencies); lease = null; }
            finally { lease?.Dispose(); }
        }

        private PublishedImage PublishWithCapacityRecovery(CompiledRegionImage compiled)
        {
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            CodeArena.ArenaOwner arena = _arena ?? throw Errors.Create(ErrorCode.Session);
            while (true)
            {
                try
                {
                    return _backend.Publish(arena, compiled.Image, compiled.SpillBytes, _services);
                }
                catch (DynarecException error) when (error.Code == ErrorCode.Capacity)
                {
                    if (!TryRetireForCapacity()) throw;
                }
            }
        }

        private bool TryRetireForCapacity()
        {
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            BindingDomain? oldest = null;
            long sequence = long.MaxValue;
            foreach (BindingDomain domain in _domains.Values)
            {
                long candidate = domain.OldestSequence;
                if (candidate < sequence) { sequence = candidate; oldest = domain; }
            }
            return oldest?.TryRetireForCapacity() ?? false;
        }
    }
}
