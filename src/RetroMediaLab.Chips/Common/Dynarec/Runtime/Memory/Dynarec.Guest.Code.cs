using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static unsafe partial class Dynarec
{
    internal sealed partial class GuestMemory
    {
        internal bool TryReadCode(ulong space, ulong address, out byte value, out CodeDependency dependency)
        {
            EnsureOwner();
            value = 0;
            dependency = default;
            // Another core can be paused in an owner-thread helper here.
            // Reading code does not retire or replace a mapping.
            if (!TryPage(space, address, out Page? page, out int offset) ||
                (page.Native->Permissions & PageAccess.Device) != 0) return false;
            foreach (Backing backing in _backings.Values)
                if (Overlap(page.Owner.Native->Host, page.Owner.Native->Length,
                    backing.Native->Host, backing.Native->Length))
                    backing.Native->Flags |= BackingFlags.ObservedCode;
            NativeBacking* native = page.Owner.Native;
            value = ((byte*)native->Host)[offset];
            dependency = new(space, address, 1, page.Native->MappingVersion, native->ContentVersion);
            return true;
        }

        internal bool IsCurrent(CodeDependency dependency)
        {
            EnsureOwner();
            if (!TryPage(dependency.Space, dependency.Address, out Page? page, out int offset)) return false;
            return dependency.Length != 0 && dependency.Length <= (ulong)(page.Owner.Native->Length - offset) &&
                dependency.Generation == page.Native->MappingVersion &&
                dependency.ContentGeneration == page.Owner.Native->ContentVersion;
        }

        // Called after a write to an observed backing, including writes by DMA.
        internal void NotifyWrite(ulong space, ulong address, int bytes)
        {
            EnsureOwner();
#if RML_DYNAREC_COUNTERS
            WriteNotifications++;
#endif
            if (bytes < 0 || (bytes != 0 && address > ulong.MaxValue - (ulong)(bytes - 1)))
                throw Errors.Create(ErrorCode.Code);
            while (bytes != 0)
            {
                if (!TryPage(space, address, out Page? page, out int offset))
                    throw Errors.Create(ErrorCode.State);
                int count = Math.Min(bytes, page.Owner.Native->Length - offset);
                nint start = (nint)((byte*)page.Owner.Native->Host + offset);
                foreach (Backing backing in _backings.Values)
                    if ((backing.Native->Flags & BackingFlags.ObservedCode) != 0 &&
                        Overlap(start, count, backing.Native->Host, backing.Native->Length))
                    {
                        backing.Native->ContentVersion = NextVersion();
                        foreach (Page alias in _pages.Values)
                            if (ReferenceEquals(alias.Owner, backing))
                            {
                                nuint begin = (nuint)start > (nuint)backing.Native->Host
                                    ? (nuint)start : (nuint)backing.Native->Host;
                                nuint writeEnd = checked((nuint)start + (nuint)count);
                                nuint backingEnd = checked((nuint)backing.Native->Host + (nuint)backing.Native->Length);
                                nuint end = writeEnd < backingEnd ? writeEnd : backingEnd;
                                ulong backingOffset = (ulong)(begin - (nuint)backing.Native->Host);
                                NotifyChanged(_layout.Space(alias.Space).Id,
                                    checked(alias.Address + backingOffset), (ulong)(end - begin));
                            }
                    }
                bytes -= count;
                if (bytes != 0) address += (ulong)count;
            }
        }

        private bool TryPage(ulong space, ulong address,
            [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Page? page, out int offset)
        {
            page = null;
            offset = 0;
            if (!_layout.TrySpaceIndex(space, out int index)) return false;
            MemorySpaceSpec spec = _layout.Space(index);
            if (spec.AddressBits < Limits.AddressBits && (address >> spec.AddressBits) != 0) return false;
            offset = (int)(address & spec.PageMask);
            return _pages.TryGetValue((index, address & ~spec.PageMask), out page) &&
                offset < page.Owner.Native->Length && (page.Native->Permissions & PageAccess.Read) != 0;
        }
    }
}
