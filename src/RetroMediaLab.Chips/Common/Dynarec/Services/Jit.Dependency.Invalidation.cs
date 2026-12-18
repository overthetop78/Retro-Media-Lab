namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed partial class DependencyIndex
    {
        internal bool BeforeWrite(Dependency range, Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (range.Length == 0)
                return false;
            range.Validate();
            if (_invalidating)
                throw new InvalidOperationException(IrErrors.Link);

            _invalidating = true;
            _affected.Clear();
            try
            {
                var first = new CodePage(range.Space, range.Address >> _pageShift);
                var last = new CodePage(range.Space,
                    checked(range.Address + (range.Length - 1)) >> _pageShift);
                int index = LowerBound(first);
                while (index < _pages.Count)
                {
                    CodePage page = _pages.Keys[index];
                    if (page.CompareTo(last) > 0)
                        break;
                    PageRecord record = _pages.Values[index];
                    if (record.Version == ulong.MaxValue)
                    {
                        record = new PageRecord(record.Blocks);
                        _pages[page] = record;
                    }
                    else
                        record.Version++;

                    foreach (BlockBinding binding in record.Blocks)
                    {
                        foreach (Dependency dependency in binding.Dependencies)
                        {
                            if (dependency.Overlaps(range))
                            {
                                _affected.Add(binding);
                                break;
                            }
                        }
                    }

                    if (record.Blocks.Count == 0 && record.Watchers == 0)
                        Trim(page, record);
                    else
                        index++;
                }

                bool changed = _affected.Count != 0;
                foreach (BlockBinding binding in _affected)
                {
                    binding.Retire();
                    Untrack(binding);
                    onRetired(binding);
                }
                return changed;
            }
            finally
            {
                _affected.Clear();
                _invalidating = false;
            }
        }

        private int LowerBound(CodePage page)
        {
            int low = 0;
            int high = _pages.Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (_pages.Keys[middle].CompareTo(page) < 0)
                    low = middle + 1;
                else
                    high = middle;
            }
            return low;
        }
    }
}
