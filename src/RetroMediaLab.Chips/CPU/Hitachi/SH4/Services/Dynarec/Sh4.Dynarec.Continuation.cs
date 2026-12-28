using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private sealed record ResumeSource(Dynarec.TranslationLocation Root, Sh4RuntimeBlockInfo Block,
        byte[] Snapshot, Dynarec.CodeDependency[] Dependencies, byte[] Code);

    private readonly Dictionary<ulong, ResumeSource> _resumeSources = [];
    private readonly List<ulong> _retiredResumeSources = [];
    private bool _resumeSourcesDirty;
    private Dynarec.TranslationLocation? _continuationKey;

    internal static ulong ResumeFingerprint(Dynarec.TranslationLocation key, ReadOnlySpan<byte> snapshot)
    {
        ulong hash = Sh4CompilationConstants.RecipeHashBasis;
        Add(key.Pc); Add(key.Mode); Add(key.Variant);
        foreach (byte value in snapshot)
            hash = unchecked((hash ^ value) * Sh4CompilationConstants.RecipeHashPrime);
        return hash;
        void Add(ulong value)
        {
            for (int shift = 0; shift < sizeof(ulong) * 8; shift += 8)
                hash = unchecked((hash ^ (byte)(value >> shift)) * Sh4CompilationConstants.RecipeHashPrime);
        }
    }

    internal void RememberResumeSource(ulong fingerprint, Dynarec.TranslationLocation root,
        Sh4RuntimeBlockInfo block, byte[] snapshot, Dynarec.CodeDependency[] dependencies, byte[] code)
    {
        EnsureOwner();
        if (_resumeSources.TryGetValue(fingerprint, out ResumeSource? previous) &&
            (previous.Root != root || !previous.Snapshot.AsSpan().SequenceEqual(snapshot)))
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        _resumeSources[fingerprint] = new(root, block, snapshot, dependencies, code);
        _resumeSourcesDirty = true;
    }

    private Dynarec.IrRegion TranslateContinuation(Dynarec.TranslationLocation location)
    {
        if (!_resumeSources.TryGetValue(location.MemoryView, out ResumeSource? source))
            throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        if (source.Root.Pc != location.Pc || source.Root.Mode != location.Mode ||
            source.Root.Variant != location.Variant)
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                Sh4CompilationConstants.KeyStateError, location.Pc, source.Root.Mode, source.Root.Variant,
                location.Mode, location.Variant));
        return new Sh4PortableEmitter(location, source.Block, location.MemoryView, source.Root)
            .Compile(source.Snapshot, source.Dependencies, source.Block.Address, source.Code);
    }

    private void ReleaseRetiredResumeSources()
    {
        if (!_resumeSourcesDirty) return;
        _resumeSourcesDirty = false;
        _retiredResumeSources.Clear();
        foreach (var source in _resumeSources)
        {
            if (_continuationKey?.MemoryView == source.Key)
            {
                _resumeSourcesDirty = true;
                continue;
            }
            bool current = _compiled.ContainsKey(source.Value.Root);
            if (current)
                foreach (var dependency in source.Value.Dependencies)
                    if (!IsCurrent(dependency)) { current = false; break; }
            if (!current) _retiredResumeSources.Add(source.Key);
        }
        foreach (ulong fingerprint in _retiredResumeSources)
            _resumeSources.Remove(fingerprint);
        _retiredResumeSources.Clear();
    }
}
