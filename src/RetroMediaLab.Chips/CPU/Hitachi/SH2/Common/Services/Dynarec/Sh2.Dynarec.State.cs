using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Runtime.CompilerServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private uint _portablePoint;
    private uint _portableOpcode;
    private ulong _portableWords;
    private int _portableLength;
    private uint _portableFetchAddress;
    private uint _portableReadValue;
    private uint _portableReadSucceeded;
    private uint _portableReadAllowed;
    private uint _portableMemoryFlags;
    private uint _chainEnabled;
    private ulong _portableMode;
    private ulong _portableVariant;
    private nint _portableStatePointer;

    // Single words use their value. Sequences receive dense, immutable IDs in
    // this frontend. The actual instruction address remains in the guest state.
    private ulong OpcodeAddress => (ulong)_portableOpcode << Sh2CompilationConstants.InstructionAlignmentShift;

    private Dynarec.TranslationLocation GetPortableKey()
    {
        _portableMode = _portablePoint;
        bool observed = ObserveInstructions;
        _portableVariant = (AccelerateIdleLoops && !observed ? Sh2CompilationConstants.IdleAccelerationProfile : 0)
            | (_useNativeMappedReads && !observed && !_nativeReadMap.WordRegions.IsEmpty ? Sh2CompilationConstants.WordReadProfile : 0)
            | (!observed && (_portableMemoryFlags & (uint)Sh2CompilationConstants.MemoryFlags.WordWrites) != 0
                ? Sh2CompilationConstants.WordWriteProfile : 0)
            | (_useNativeMappedReads && !observed && !_nativeReadMap.Pages.IsEmpty ? Sh2CompilationConstants.MappedReadProfile : 0)
            | (_chainEnabled != 0 && !observed ? Sh2CompilationConstants.ChainedReadProfile : 0)
            | (_deferClockUpdates ? Sh2CompilationConstants.DeferredClockProfile : 0)
            | (_useNativeCachedReads ? Sh2CompilationConstants.CachedReadProfile : 0);
        ulong address = _portablePoint == (uint)Sh2CompilationConstants.Point.Execute
            ? OpcodeAddress : _portableFetchAddress;
        return new(address, _portableMode, _portableVariant, 0);
    }
    private sealed class PortableStateLayout
    {
        private static readonly object CacheGate = new();
        private static readonly Dictionary<Type, PortableStateLayout> Cache = [];
        private readonly int[] _offsets;
        internal int MinimumRelativeOffset { get; }
        internal int StateBytes { get; }
        internal ulong Revision { get; }
        internal int this[Sh2CompilationConstants.Word field] => _offsets[(int)field];
        private PortableStateLayout(int[] offsets, int minimum, int bytes, ulong revision)
        {
            _offsets = offsets;
            MinimumRelativeOffset = minimum;
            StateBytes = bytes;
            Revision = revision;
        }
        internal static PortableStateLayout For(Sh2<TBus> cpu)
        {
            ArgumentNullException.ThrowIfNull(cpu);
            lock (CacheGate)
            {
                Type type = cpu.GetType();
                if (Cache.TryGetValue(type, out var layout)) return layout;
                layout = Create(cpu);
                Cache.Add(type, layout);
                return layout;
            }
        }
        private static PortableStateLayout Create(Sh2<TBus> cpu)
        {
            if (Unsafe.SizeOf<Status>() != sizeof(uint)) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            var relative = new long[(int)Sh2CompilationConstants.Word.Count];
            var widths = new int[relative.Length];
            Add(Sh2CompilationConstants.Word.ProgramCounter, ref cpu.PC);
            Add(Sh2CompilationConstants.Word.PendingCounter, ref cpu.PPC);
            Add(Sh2CompilationConstants.Word.GlobalBase, ref cpu.GBR);
            Add(Sh2CompilationConstants.Word.VectorBase, ref cpu.VBR);
            Add(Sh2CompilationConstants.Word.Procedure, ref cpu.PR);
            Add(Sh2CompilationConstants.Word.InterruptDelay, ref cpu.ID);
            Add(Sh2CompilationConstants.Word.ExceptionTrap, ref cpu.ET);
            Add(Sh2CompilationConstants.Word.PollingEpoch, ref cpu._pollingEpoch);
            Add(Sh2CompilationConstants.Word.Branch, ref Unsafe.As<int, uint>(ref cpu._branch));
            Add(Sh2CompilationConstants.Word.Status, ref Unsafe.As<Status, uint>(ref cpu.SR));
            AddWide(Sh2CompilationConstants.Word.Accumulator, ref Unsafe.As<long, ulong>(ref cpu.MAC));
            Add(Sh2CompilationConstants.Word.Point, ref cpu._portablePoint);
            Add(Sh2CompilationConstants.Word.Opcode, ref cpu._portableOpcode);
            Add(Sh2CompilationConstants.Word.FetchAddress, ref cpu._portableFetchAddress);
            Add(Sh2CompilationConstants.Word.ReadValue, ref cpu._portableReadValue);
            Add(Sh2CompilationConstants.Word.ReadSucceeded, ref cpu._portableReadSucceeded);
            Add(Sh2CompilationConstants.Word.ReadAllowed, ref cpu._portableReadAllowed);
            Add(Sh2CompilationConstants.Word.RuntimeMemoryFlags, ref cpu._portableMemoryFlags);
            AddWide(Sh2CompilationConstants.Word.Cycles, ref cpu._cycles);
            AddWide(Sh2CompilationConstants.Word.BusDeadline, ref cpu._busDeadline);
            AddWide(Sh2CompilationConstants.Word.Mode, ref cpu._portableMode);
            AddWide(Sh2CompilationConstants.Word.Variant, ref cpu._portableVariant);
            AddWide(Sh2CompilationConstants.Word.ExecutionEnd, ref cpu._executionEnd);
            AddWide(Sh2CompilationConstants.Word.Words, ref cpu._portableWords);
            Add(Sh2CompilationConstants.Word.Length, ref Unsafe.As<int, uint>(ref cpu._portableLength));
            Add(Sh2CompilationConstants.Word.PendingClocks, ref Unsafe.As<int, uint>(ref cpu._pendingBusClocks));
            Add(Sh2CompilationConstants.Word.ExecutionRequests, ref Unsafe.As<int, uint>(ref cpu._executionRequests));
            Add(Sh2CompilationConstants.Word.IrqLevel, ref Unsafe.As<int, uint>(ref cpu._irqLevel));
            Add(Sh2CompilationConstants.Word.ChainEnabled, ref cpu._chainEnabled);
            for (int i = 0; i < Sh2CompilationConstants.RegisterCount; i++)
                Add(Sh2CompilationConstants.Word.Register0 + i, ref cpu._registers[i]);
            long minimum = relative.Min();
            long maximum = minimum;
            var offsets = new int[relative.Length];
            ulong revision = Sh2CompilationConstants.LayoutHashOffset;
            for (int index = 0; index < relative.Length; index++)
            {
                if (widths[index] == 0) throw new InvalidOperationException(Sh2CompilationConstants.StateError);
                maximum = Math.Max(maximum, checked(relative[index] + widths[index]));
                for (int earlier = 0; earlier < index; earlier++)
                    if (relative[index] < relative[earlier] + widths[earlier] &&
                        relative[earlier] < relative[index] + widths[index])
                        throw new InvalidOperationException(Sh2CompilationConstants.StateError);
                offsets[index] = checked((int)(relative[index] - minimum));
                revision = unchecked((revision ^ (uint)offsets[index]) * Sh2CompilationConstants.LayoutHashPrime);
                revision = unchecked((revision ^ (uint)widths[index]) * Sh2CompilationConstants.LayoutHashPrime);
            }
            int bytes = checked((int)(maximum - minimum));
            revision = unchecked((revision ^ (uint)bytes) * Sh2CompilationConstants.LayoutHashPrime);
            return new PortableStateLayout(offsets, checked((int)minimum), bytes, revision);

            void Add(Sh2CompilationConstants.Word field, ref uint value)
            {
                relative[(int)field] = (long)Unsafe.ByteOffset(ref cpu.PC, ref value);
                widths[(int)field] = sizeof(uint);
            }
            void AddWide(Sh2CompilationConstants.Word field, ref ulong value)
            {
                Add(field, ref Unsafe.As<ulong, uint>(ref value));
                widths[(int)field] = sizeof(ulong);
            }
        }
    }
}
