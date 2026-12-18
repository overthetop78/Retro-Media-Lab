namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal readonly record struct CodePage(ulong Space, ulong Number) : IComparable<CodePage>
    {
        public int CompareTo(CodePage other)
        {
            int space = Space.CompareTo(other.Space);
            return space != 0 ? space : Number.CompareTo(other.Number);
        }
    }

    internal sealed partial class DependencyIndex
    {
        internal void ValidateOwnershipTransfer()
        {
            if (_invalidating) throw new InvalidOperationException(IrErrors.Link);
        }
        internal void TransferOwner(int thread) => _ownerThread = thread;

        private readonly object _instance;
        private int _ownerThread;
        private readonly int _pageShift;
        private readonly Action<CodePage, bool> _observationChanged;
        private readonly SortedList<CodePage, PageRecord> _pages = [];
        private readonly Dictionary<BlockBinding, CodePage[]> _bindings = [];
        private readonly HashSet<BlockBinding> _affected = [];
        private bool _invalidating;
        internal int PageShift => _pageShift;
        internal bool BelongsTo(object instance) => ReferenceEquals(_instance, instance);

        internal sealed class PageRecord
        {
            internal readonly HashSet<BlockBinding> Blocks;
            internal ulong Version;
            internal int Watchers;
            internal PageRecord() => Blocks = [];
            internal PageRecord(HashSet<BlockBinding> blocks) => Blocks = blocks;
        }

        internal DependencyIndex(object instance, int ownerThread, int pageShift,
            Action<CodePage, bool> observationChanged)
        {
            ArgumentNullException.ThrowIfNull(instance);
            ArgumentNullException.ThrowIfNull(observationChanged);
            if ((uint)pageShift >= sizeof(ulong) * 8)
                throw new ArgumentOutOfRangeException(nameof(pageShift));
            _instance = instance;
            _ownerThread = ownerThread;
            _pageShift = pageShift;
            _observationChanged = observationChanged;
            EnsureOwner();
        }

        internal void Track(BlockBinding binding)
        {
            EnsureOwner();
            if (!binding.BelongsTo(_instance) || binding.IsRetired || _bindings.ContainsKey(binding))
                throw new InvalidOperationException(IrErrors.Link);
            _affected.EnsureCapacity(checked(_bindings.Count + 1));
            CodePage[] pages = EnumeratePages(binding.Dependencies);
            try
            {
                foreach (CodePage page in pages)
                    GetOrCreate(page).Blocks.Add(binding);
                _bindings.Add(binding, pages);
            }
            catch
            {
                foreach (CodePage page in pages)
                {
                    if (_pages.TryGetValue(page, out PageRecord? record))
                    {
                        record.Blocks.Remove(binding);
                        Trim(page, record);
                    }
                }
                throw;
            }
        }

        internal void Untrack(BlockBinding binding)
        {
            EnsureOwner();
            if (!_bindings.Remove(binding, out CodePage[]? pages))
                return;
            foreach (CodePage page in pages)
            {
                PageRecord record = _pages[page];
                record.Blocks.Remove(binding);
                Trim(page, record);
            }
        }

        internal bool IsObserved(ulong space, ulong address)
        {
            EnsureOwner();
            return _pages.ContainsKey(new CodePage(space, address >> _pageShift));
        }

        private PageRecord GetOrCreate(CodePage page)
        {
            if (_pages.TryGetValue(page, out PageRecord? existing))
                return existing;
            var record = new PageRecord();
            _pages.Add(page, record);
            try
            {
                _observationChanged(page, true);
                return record;
            }
            catch
            {
                _pages.Remove(page);
                throw;
            }
        }

        private void Trim(CodePage page, PageRecord record)
        {
            if (record.Blocks.Count == 0 && record.Watchers == 0 &&
                _pages.TryGetValue(page, out PageRecord? installed) && ReferenceEquals(record, installed))
            {
                _pages.Remove(page);
                _observationChanged(page, false);
            }
        }

        private CodePage[] EnumeratePages(ReadOnlySpan<Dependency> dependencies)
        {
            var result = new HashSet<CodePage>();
            foreach (Dependency dependency in dependencies)
            {
                dependency.Validate();
                ulong first = dependency.Address >> _pageShift;
                ulong last = checked(dependency.Address + (dependency.Length - 1)) >> _pageShift;
                for (ulong page = first; ; page++)
                {
                    result.Add(new CodePage(dependency.Space, page));
                    if (page == last) break;
                }
            }
            return result.Order().ToArray();
        }

        private void EnsureOwner()
        {
            if (Environment.CurrentManagedThreadId != _ownerThread)
                throw new InvalidOperationException(IrErrors.Link);
        }
    }
}
