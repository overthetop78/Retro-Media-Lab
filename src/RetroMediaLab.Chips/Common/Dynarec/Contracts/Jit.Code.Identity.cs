namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct FrontendContract(
        Guid Id, ulong Revision, ulong StateLayout, ulong HelperLayout);

    internal readonly record struct CodeOptions(
        bool Optimize, bool FastMemory, bool DirectLinking,
        bool ForwardGuestState = true);

    internal sealed class CodeIdentity : IEquatable<CodeIdentity>
    {
        private readonly IrBlock _block;
        private readonly MemoryLayout[] _memoryLayouts;
        private readonly int _hash;
        internal FrontendContract Frontend { get; }
        internal Native.Target Target { get; }
        internal CodeOptions Options { get; }
        internal Key Key => _block.Key;
        internal uint BaseCycles => _block.Terminal.Cycles;
        internal int RequiredHomeBytes => checked(_block.Types.Length * AllocationConstants.SlotBytes);
        internal int RequiredArguments => Math.Max(RegisterPools.MemoryHelperArguments,
            _block.Calls.Length == 0 ? 0 : _block.Calls.Max(call => call.Arguments.Length));
        internal Access GetAccess(int index) => _block.Accesses[index];
        internal Dependency[] CopyDependencies() => (Dependency[])_block.Dependencies.Clone();
        internal ReadOnlySpan<MemoryLayout> MemoryLayouts => _memoryLayouts;

        internal CodeIdentity(FrontendContract frontend, Native.Target target,
            CodeOptions options, ReadOnlySpan<MemoryLayout> memoryLayouts, IrBlock block)
        {
            Frontend = frontend;
            Target = target;
            Options = options;
            _memoryLayouts = memoryLayouts.ToArray();
            _block = Clone(block);
            Verify(_block);
            foreach (MemoryLayout layout in _memoryLayouts) layout.Validate();
            if (_memoryLayouts.Select(layout => layout.Space).Distinct().Count() != _memoryLayouts.Length)
                throw new ArgumentException(IrErrors.Access);
            foreach (Access access in _block.Accesses)
            {
                if (!Array.Exists(_memoryLayouts, layout => layout.Space == access.Space))
                    throw new ArgumentException(IrErrors.Access);
            }
            var hash = new HashCode();
            hash.Add(Frontend);
            hash.Add(Target);
            hash.Add(Options);
            hash.Add(_block.Key);
            hash.Add(_block.StateBytes);
            hash.Add(_block.FloatingStatusObservable);
            hash.Add(_block.Terminal);
            foreach (MemoryLayout layout in _memoryLayouts) hash.Add(layout);
            foreach (Instruction node in _block.Instructions) hash.Add(node);
            foreach (IrType type in _block.Types) hash.Add(type);
            foreach (Access access in _block.Accesses) hash.Add(access);
            foreach (Dependency dependency in _block.Dependencies) hash.Add(dependency);
            foreach (byte value in _block.GuestSnapshot) hash.Add(value);
            foreach (CallSite call in _block.Calls)
            {
                hash.Add(call.Helper);
                hash.Add(call.Arguments.Length);
                foreach (Value argument in call.Arguments) hash.Add(argument);
            }
            _hash = hash.ToHashCode();
        }

        internal IrBlock CreateCompilationBlock() => Clone(_block);

        public bool Equals(CodeIdentity? other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other is null || _hash != other._hash || Frontend != other.Frontend ||
                Target != other.Target || Options != other.Options ||
                _block.Key != other._block.Key || _block.StateBytes != other._block.StateBytes ||
                _block.FloatingStatusObservable != other._block.FloatingStatusObservable ||
                _block.Terminal != other._block.Terminal ||
                !_memoryLayouts.SequenceEqual(other._memoryLayouts) ||
                !_block.Instructions.SequenceEqual(other._block.Instructions) ||
                !_block.Types.SequenceEqual(other._block.Types) ||
                !_block.Accesses.SequenceEqual(other._block.Accesses) ||
                !_block.Dependencies.SequenceEqual(other._block.Dependencies) ||
                !_block.GuestSnapshot.SequenceEqual(other._block.GuestSnapshot) ||
                _block.Calls.Length != other._block.Calls.Length)
                return false;
            for (int index = 0; index < _block.Calls.Length; index++)
            {
                CallSite left = _block.Calls[index];
                CallSite right = other._block.Calls[index];
                if (left.Helper != right.Helper || !left.Arguments.SequenceEqual(right.Arguments))
                    return false;
            }
            return true;
        }

        public override bool Equals(object? other) => other is CodeIdentity identity && Equals(identity);
        public override int GetHashCode() => _hash;

        private static IrBlock Clone(IrBlock block)
            => new(block.Key, block.StateBytes, block.Instructions, block.Types,
                block.Accesses, block.Calls, block.Dependencies,
                block.GuestSnapshot, block.Terminal, block.FloatingStatusObservable);
    }
}
