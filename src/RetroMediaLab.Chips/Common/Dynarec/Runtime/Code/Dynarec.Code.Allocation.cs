using System;
using System.Collections.Generic;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class CodeArena
    {
        internal sealed class CodeAllocation
        {
            internal CodeArena? _arena;
            private readonly object Gate;
            private bool _published;
            private bool _resourcesSealed;
            internal bool _retired;
            private List<IDisposable>? _resources;
            internal int Offset { get; }
            internal int Bytes { get; }
            internal int ReservedBytes { get; }
            internal CodeAllocation(CodeArena arena, int offset, int bytes, int reserved)
            {
                _arena = arena;
                Gate = arena.Gate;
                Offset = offset;
                Bytes = bytes;
                ReservedBytes = reserved;
            }

            internal nint Address
            {
                get
                {
                    lock (Gate)
                    {
                        ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                        return checked(_arena._memory.Address + Offset);
                    }
                }
            }

            // Ownership transfers only after this call returns successfully.
            // Service-library leases and unwind registrations follow code lifetime.
            internal void AttachResource(IDisposable resource)
            {
                ArgumentNullException.ThrowIfNull(resource);
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_resourcesSealed || _retired) throw Errors.Create(ErrorCode.Code);
                    (_resources ??= []).Add(resource);
                }
            }

            internal void ReserveResources(int count)
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                    if (count < 0 || _resourcesSealed) throw Errors.Create(ErrorCode.Code);
                    (_resources ??= new List<IDisposable>(count)).EnsureCapacity(count);
                }
            }

            internal void SealResources()
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                    if (!_published) throw Errors.Create(ErrorCode.Code);
                    _resourcesSealed = true;
                }
            }

            internal nint EntryAddress
            {
                get
                {
                    lock (Gate)
                    {
                        ObjectDisposedException.ThrowIf(_arena is null || _retired, this);
                        if (!_resourcesSealed) throw Errors.Create(ErrorCode.Code);
                        return checked(_arena._memory.Address + Offset);
                    }
                }
            }

            internal bool TryReleaseResources(out Exception? error)
            {
                error = null;
                List<IDisposable>? resources = _resources;
                if (resources is null) return true;
                for (int i = resources.Count - 1; i >= 0; i--)
                    try { resources[i].Dispose(); resources[i] = null!; }
                    catch (Exception current) { error ??= current; }
                int retained = 0;
                for (int i = 0; i < resources.Count; i++)
                    if (resources[i] is { } resource) resources[retained++] = resource;
                if (retained != resources.Count) resources.RemoveRange(retained, resources.Count - retained);
                if (retained == 0) _resources = null;
                return retained == 0;
            }

            internal void Publish(ReadOnlySpan<byte> code)
            {
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_published || _retired || code.Length != Bytes)
                        throw Errors.Create(ErrorCode.Code);
                    _arena._memory.Write(Offset, code);
                    _published = true;
                }
            }

            // The caller must remove dispatch entries and incoming links first.
            // This action executes before any address can become reusable.
            // Every binding must already be unpublished before the last code lease is released.
            internal void Retire()
            {
                CodeArena? arena;
                lock (Gate)
                {
                    arena = _arena;
                    if (arena is null || _retired) return;
                    // Queue/range capacity was reserved by the cold Allocate() path.
                    arena.ReleaseRange(this);
                }
                arena.DrainRetired();
            }

        }
    }
}
