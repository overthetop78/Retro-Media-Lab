using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class CodeArena
    {
        internal sealed class ArenaOwner : IDisposable
        {
            private CodeArena? _arena;
            private readonly int _thread = Environment.CurrentManagedThreadId;
            private bool _executing;
            private readonly object Gate;
            internal ArenaOwner(CodeArena arena)
            {
                _arena = arena;
                Gate = arena.Gate;
            }

            internal CodeAllocation Allocate(int bytes)
            {
                EnsureOwner();
                CodeArena arena = _arena ?? throw new ObjectDisposedException(nameof(ArenaOwner));
                arena.DrainRetired();
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    return _arena.Allocate(bytes);
                }
            }

            // Enter/Leave surround the entire native dispatch session.
            // No arena operation occurs at an instruction or linked-block boundary.
            internal void Enter()
            {
                EnsureOwner();
                lock (Gate)
                {
                    ObjectDisposedException.ThrowIf(_arena is null, this);
                    if (_executing) throw Errors.Create(ErrorCode.Session);
                    _arena._active = checked(_arena._active + 1);
                    _executing = true;
                }
            }

            internal void Leave()
            {
                EnsureOwner();
                CodeArena arena;
                lock (Gate)
                {
                    if (!_executing || _arena is null)
                        throw Errors.Create(ErrorCode.Session);
                    arena = _arena;
                    _executing = false;
                    arena._active--;
                    arena.CloseIfUnused();
                }
                arena.DrainRetired();
            }

            ~ArenaOwner() { try { Release(false); } catch { } }
            public void Dispose()
            {
                Release(true);
                GC.SuppressFinalize(this);
            }
            private void Release(bool checkThread)
            {
                if (checkThread) EnsureOwner();
                CodeArena? arena;
                lock (Gate)
                {
                    if (_executing) throw Errors.Create(ErrorCode.Session);
                    arena = _arena;
                    if (arena is null) return;
                    _arena = null;
                    arena._owners--;
                    arena.CloseIfUnused();
                }
                arena.DrainRetired();
            }

            private void EnsureOwner()
            {
                if (Environment.CurrentManagedThreadId != _thread)
                    throw Errors.Create(ErrorCode.Session);
            }
        }
    }
}
