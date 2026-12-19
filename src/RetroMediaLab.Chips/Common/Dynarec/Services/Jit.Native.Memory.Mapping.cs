namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Jit
{
    internal sealed unsafe partial class NativeMemoryKernel
    {
        internal void Map(ulong space, ulong address, FastPage value,
            Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess || (value.Flags & PageFlags.Observed) != 0)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            DependencyIndex index = Index;
            NativePageTable table = Table(space);
            table.ValidatePage(address, value);
            var key = new MappingKey(space, address);
            _mappings.TryGetValue(key, out Alias? old);
            CodePage[] pages = AliasPages(value);
            _mappings.EnsureCapacity(checked(_mappings.Count + 1));
            _mappingChange = true;
            Alias? alias = null;
            bool published = false;
            try
            {
                FastPage* descriptor = table.EnsurePage(address);
                alias = new Alias(value, (nint)descriptor, pages);
                RegisterAlias(alias);
                index.BeforeWrite(new Dependency(space, address, table.Layout.PageBytes), onRetired);
                if (old is not null &&
                    (old.Value.PhysicalSpace != space || old.Value.PhysicalAddress != address))
                {
                    index.BeforeWrite(new Dependency(old.Value.PhysicalSpace,
                        old.Value.PhysicalAddress, old.Value.ValidBytes), onRetired);
                }
                if (alias.Observed != 0)
                    value.Flags |= PageFlags.Observed;
                table.PublishPage(address, value);
                published = true;
                alias.Published = true;
                _mappings[key] = alias;
                if (old is not null)
                    UnregisterAlias(old);
            }
            catch
            {
                if (!published)
                {
                    if (alias is not null)
                        UnregisterAlias(alias);
                    table.PruneEmptyPath(address);
                }
                throw;
            }
            finally
            {
                _mappingChange = false;
            }
        }

        internal void Unmap(ulong space, ulong address, Action<BlockBinding> onRetired)
        {
            EnsureOwner();
            ArgumentNullException.ThrowIfNull(onRetired);
            if (_mappingChange || _directAccess)
                throw new InvalidOperationException(IrErrors.MemoryLayout);
            DependencyIndex index = Index;
            NativePageTable table = Table(space);
            if (!table.Layout.Contains(address) || (address & table.Layout.PageMask) != 0)
                throw new ArgumentOutOfRangeException(nameof(address));
            var key = new MappingKey(space, address);
            if (!_mappings.TryGetValue(key, out Alias? alias))
            {
                FastPage* existing = table.GetPage(address);
                if (existing != null && existing->Host != 0)
                    throw new InvalidOperationException(IrErrors.MemoryLayout);
                table.UnmapPage(address);
                return;
            }

            _mappingChange = true;
            try
            {
                index.BeforeWrite(new Dependency(space, address, table.Layout.PageBytes), onRetired);
                if (alias.Value.PhysicalSpace != space || alias.Value.PhysicalAddress != address)
                {
                    index.BeforeWrite(new Dependency(alias.Value.PhysicalSpace,
                        alias.Value.PhysicalAddress, alias.Value.ValidBytes), onRetired);
                }
                _mappings.Remove(key);
                UnregisterAlias(alias);
                table.UnmapPage(address);
            }
            finally
            {
                _mappingChange = false;
            }
        }
    }
}
