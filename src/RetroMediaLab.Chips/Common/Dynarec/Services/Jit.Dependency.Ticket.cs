namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class DependencyIndex
    {
        internal readonly record struct PageStamp(CodePage Page, PageRecord Record, ulong Version);

        internal Ticket Capture(ReadOnlySpan<Dependency> dependencies)
        {
            EnsureOwner();
            CodePage[] pages = EnumeratePages(dependencies);
            var stamps = new PageStamp[pages.Length];
            int acquired = 0;
            try
            {
                foreach (CodePage page in pages)
                {
                    PageRecord record = GetOrCreate(page);
                    record.Watchers = checked(record.Watchers + 1);
                    stamps[acquired++] = new PageStamp(page, record, record.Version);
                }
                return new Ticket(this, stamps);
            }
            catch
            {
                for (int index = 0; index < acquired; index++)
                {
                    PageStamp stamp = stamps[index];
                    stamp.Record.Watchers--;
                    Trim(stamp.Page, stamp.Record);
                }
                throw;
            }
        }

        internal sealed class Ticket : IDisposable
        {
            private DependencyIndex? _owner;
            private readonly PageStamp[] _stamps;
            private int _released;

            internal Ticket(DependencyIndex owner, PageStamp[] stamps)
            {
                _owner = owner;
                _stamps = stamps;
            }

            internal bool IsCurrent
            {
                get
                {
                    DependencyIndex? owner = _owner;
                    if (owner is null)
                        return false;
                    owner.EnsureOwner();
                    foreach (PageStamp stamp in _stamps)
                    {
                        if (!owner._pages.TryGetValue(stamp.Page, out PageRecord? record) ||
                            !ReferenceEquals(record, stamp.Record) || record.Version != stamp.Version)
                            return false;
                    }
                    return true;
                }
            }

            public void Dispose()
            {
                DependencyIndex? owner = _owner;
                if (owner is null)
                    return;
                owner.EnsureOwner();
                while (_released < _stamps.Length)
                {
                    PageStamp stamp = _stamps[_released];
                    if (stamp.Record.Watchers <= 0)
                        throw new InvalidOperationException(IrErrors.Allocation);
                    stamp.Record.Watchers--;
                    _released++;
                    owner.Trim(stamp.Page, stamp.Record);
                }
                _owner = null;
            }
        }
    }
}
