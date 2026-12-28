namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class NativeRuntime
    {
        internal int DomainCount => _domains.Count;

        private void ReleaseDomain(BindingDomain domain)
        {
            // Removing the current key preserves Dictionary enumeration on .NET.
            if (ReferenceEquals(_lastDomain, domain)) _lastDomain = null;
            _domains.Remove(domain.Key);
            domain.Dispose();
        }

        private void CollectEmptyDomains()
        {
            foreach (BindingDomain domain in _domains.Values)
                if (domain.IsEmpty) ReleaseDomain(domain);
            _emptyDomainsPending = false;
        }

        internal bool HasEntry(TranslationLocation location)
        {
            EnsureOwner();
            return _domains.TryGetValue(TranslationDomainKey.From(location), out BindingDomain? domain)
                && domain.TryGet(location.Pc, out _);
        }

        private BindingDomain Domain(TranslationDomainKey key)
        {
            if (_domains.TryGetValue(key, out BindingDomain? domain)) return domain;
            domain = new BindingDomain(_execution, _memory, _frontend.IsCurrent,
                _dispatch, key, _layout.Key, _missing!.Code.Address, _retirementOrder);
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
            if (_retirementOrder.Count >= _maximumBindings && TryRetireForCapacity(domain)) CountCapacityRetirement();
            SharedCodeCache.CodeLease? lease = _codeCache.Acquire(key, () =>
            {
                CountCompilation();
                CompiledRegionImage compiled = _backend.Compile(region, _layout, _memory.Layout,
                    _services, domain.CompilationDispatch, _entryFrame);
                return PublishWithCapacityRecovery(compiled, domain);
            });
            try { domain.Install(location, lease, region.Dependencies); lease = null; }
            finally { lease?.Dispose(); }
        }

        private PublishedImage PublishWithCapacityRecovery(CompiledRegionImage compiled, BindingDomain domain)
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
                    if (!TryRetireForCapacity(domain)) throw;
                    CountArenaRetirement();
                }
            }
        }

        private bool TryRetireForCapacity(BindingDomain domain)
        {
            EnsureOwner();
            if (_execution.IsExecuting) throw Errors.Create(ErrorCode.Session);
            if (_retirementOrder.First is not { } oldest) return false;
            BindingDomain owner = oldest.Value.Owner;
            owner.Retire(oldest.Value.Pc);
            if (owner != domain && owner.IsEmpty) ReleaseDomain(owner);
            return true;
        }
    }
}
