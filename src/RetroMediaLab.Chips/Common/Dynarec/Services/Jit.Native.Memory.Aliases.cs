namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        private readonly record struct MappingKey(ulong Space, ulong Address);
        private sealed class Alias(FastPage value, nint descriptor, CodePage[] pages)
        {
            internal readonly FastPage Value = value;
            internal readonly nint Descriptor = descriptor;
            internal readonly CodePage[] Pages = pages;
            internal int Observed;
            internal bool Published;
        }

        private readonly Dictionary<MappingKey, Alias> _mappings = [];
        private readonly Dictionary<CodePage, HashSet<Alias>> _physicalAliases = [];
        private bool _mappingChange;

        internal void ObservationChanged(CodePage page, bool observed)
        {
            EnsureOwner();
            if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                return;
            foreach (Alias alias in aliases)
            {
                alias.Observed = checked(alias.Observed + (observed ? 1 : -1));
                if ((uint)alias.Observed > (uint)alias.Pages.Length)
                    throw new InvalidOperationException(IrErrors.MemoryLayout);
                if (!alias.Published)
                    continue;
                FastPage* descriptor = (FastPage*)alias.Descriptor;
                PageFlags flags = alias.Value.Flags;
                if (alias.Observed != 0)
                    flags |= PageFlags.Observed;
                descriptor->Flags = flags;
            }
        }

        private CodePage[] AliasPages(FastPage value)
        {
            new Dependency(value.PhysicalSpace, value.PhysicalAddress, value.ValidBytes).Validate();
            ulong first = value.PhysicalAddress >> _codePageShift;
            ulong last = checked(value.PhysicalAddress + (value.ValidBytes - 1UL)) >> _codePageShift;
            int count = checked((int)(last - first + 1));
            var pages = new CodePage[count];
            for (int position = 0; position < pages.Length; position++)
                pages[position] = new CodePage(value.PhysicalSpace, first + (ulong)position);
            return pages;
        }

        private void RegisterAlias(Alias alias)
        {
            try
            {
                foreach (CodePage page in alias.Pages)
                {
                    if (Index.IsObserved(page.Space, page.Number << _codePageShift))
                        alias.Observed++;
                    if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                    {
                        aliases = [];
                        _physicalAliases.Add(page, aliases);
                    }
                    aliases.Add(alias);
                }
            }
            catch
            {
                UnregisterAlias(alias);
                throw;
            }
        }

        private void UnregisterAlias(Alias alias)
        {
            alias.Published = false;
            foreach (CodePage page in alias.Pages)
            {
                if (!_physicalAliases.TryGetValue(page, out HashSet<Alias>? aliases))
                    continue;
                aliases.Remove(alias);
                if (aliases.Count == 0)
                    _physicalAliases.Remove(page);
            }
        }
    }
}
