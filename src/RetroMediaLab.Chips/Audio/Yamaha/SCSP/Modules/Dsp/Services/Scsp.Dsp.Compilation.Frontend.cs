using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.SCSP;

public sealed partial class Scsp
{
    internal sealed partial class Dsp
    {
        private sealed unsafe partial class PortableFrontend : Dynarec.IRegionFrontend, IDisposable
        {
            internal static readonly Dynarec.TranslationIdentity FrontendIdentity = new(new Guid(PortableFrontendId), PortableFrontendRevision, PortableStateRevision, PortableServiceRevision);
            internal PortableFrontend(Dsp owner, nint context)
            {
                _owner = owner;
                try
                {
                    _context.Bind(context);
                    _serviceContext = new(this);
                    DspState state = owner._dsp;
                    Pin(PortableSpace.Temp, state.Temp, false, true);
                    Pin(PortableSpace.Mems, state.Mems, false, true);
                    Pin(PortableSpace.Mixs, state.Mixs, false, false);
                    Pin(PortableSpace.Exts, state.Exts, true, false);
                    Pin(PortableSpace.Coef, state.Coef, true, false);
                    Pin(PortableSpace.Madrs, state.Madrs, true, false);
                    Pin(PortableSpace.Effects, state.Efreg, true, true);
                    _views.Add(PortableSpace.Ram, new(owner._soundRam, true, true));
                    _execution = new();
                    Dynarec.MemorySpaceSpec[] spaces = Enum.GetValues<PortableSpace>()
                        .Select(space => new Dynarec.MemorySpaceSpec((ulong)space,
                            space == PortableSpace.Ram ? PortableAddressBits : PortablePageShift, PortablePageShift))
                        .ToArray();
                    _memory = new(_execution, spaces);
                    foreach (var pair in _views)
                    {
                        View view = pair.Value;
                        for (int offset = 0; offset < view.Memory.Length; offset += 1 << PortablePageShift)
                        {
                            Memory<byte> page = view.Memory.Slice(offset, Math.Min(1 << PortablePageShift, view.Memory.Length - offset));
                            if (view.Writable) _memory.MapRam((ulong)pair.Key, (ulong)offset, page);
                            else _memory.MapRom((ulong)pair.Key, (ulong)offset, page);
                        }
                    }
                    _services = CreateServices();
                    _runtime = new(_execution, _memory, _services, this, Dynarec.CreateBackend(),
                        new(PortablePageShift, 0), PortableArenaBytes, false, false);
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            private void Pin(PortableSpace space, Array array, bool word, bool writable)
            {
                var pin = new PinnedView(array);
                bool adopted = false;
                try
                {
                    _pins.Add(pin);
                    adopted = true;
                    _views.Add(space, new(pin.Memory, word, writable));
                }
                finally { if (!adopted) ((IDisposable)pin).Dispose(); }
            }
            private void EnsureIdle()
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_running) throw new InvalidOperationException();
                if (_thread != Environment.CurrentManagedThreadId)
                    throw new InvalidOperationException();
            }
            internal void Invalidate()
            {
                EnsureIdle();
                _programGeneration = checked(_programGeneration + 1);
                _runtime!.Invalidate((ulong)PortableSpace.Program, 0, ProgramStepCount * sizeof(ulong));
            }
            internal void RequestStop() => _runtime?.Signal(Dynarec.Pending.Stop);
            public Dynarec.TranslationIdentity Identity => FrontendIdentity;
            public int StateBytes => Marshal.SizeOf<PortableContext>();
            public Dynarec.IrRegion Translate(Dynarec.TranslationLocation location, Dynarec.GuestMemory memory)
            {
                if (location != new Dynarec.TranslationLocation(0, 0, 0, 0))
                    throw new InvalidOperationException();
                return new PortableEmitter(_programGeneration).Compile(_owner._decodedProgram,
                    MemoryMarshal.AsBytes(_owner._dsp.Mpro.AsSpan()));
            }
            public bool IsCurrent(Dynarec.CodeDependency dependency)
                => dependency.Space == (ulong)PortableSpace.Program && dependency.Address == 0 &&
                    dependency.Length == ProgramStepCount * sizeof(ulong) && dependency.Generation == _programGeneration;

            internal void Execute(nint context)
            {
                EnsureIdle();
                if (context == 0) throw new InvalidOperationException();
                _context.Bind(context);
                _running = true;
                try
                {
                    Dynarec.NativeExecutionResult result = _runtime!.Run(_context, StateBytes,
                        _serviceContext, new(0, 0, 0, 0), ProgramStepCount, ProgramStepCount,
                        Dynarec.FloatingEnvironment.Default);
                    if (_owner._disposeRequested) return;
                    if (result.Reason != Dynarec.ExitReason.Stop || result.Location.Pc != ProgramStepCount ||
                        result.Executed != ProgramStepCount || result.Remaining != 0)
                        throw new InvalidOperationException();
                }
                finally { _context.Bind(0); _running = false; GC.KeepAlive(this); }
            }

            internal bool IsDisposed => _disposed;

            public void Dispose()
            {
                if (_disposed) return;
                if (_running) throw new InvalidOperationException();
                if (_runtime is not null) EnsureIdle();
                Exception? failure = null;
                try
                {
                    Release(_runtime); _runtime = null;
                    Release(_memory); _memory = null;
                    Release(_services); _services = null;
                    Release(_execution); _execution = null;
                    foreach (PinnedView pin in _pins) Release(pin);
                    _pins.Clear(); _views.Clear();
                    Release(_serviceContext); _serviceContext = null;
                    Release(_context);
                }
                finally { _disposed = true; }
                if (failure is not null) throw failure;
                void Release(IDisposable? item)
                {
                    try { item?.Dispose(); }
                    catch (Exception error) { failure ??= error; }
                }
            }


        }
    }
}
