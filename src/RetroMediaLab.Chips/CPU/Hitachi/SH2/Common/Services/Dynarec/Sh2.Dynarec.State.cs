using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh2CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Common.Sh2CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private uint _portablePoint;
    private uint _portableOpcode;
    private uint _portableFetchAddress;
    private uint _portableReadValue;
    private uint _portableReadSucceeded;
    private uint _portableReadAllowed;
    private uint _portableMemoryFlags;
    private ulong _portableMode;
    private ulong _portableVariant;
    private nint _portableStatePointer;

    private Dynarec.TranslationLocation GetPortableKey()
    {
        _portableMode = _portablePoint | ((ulong)_portableOpcode << Sh2CompilationConstants.PointBits);
        _portableVariant = (AccelerateIdleLoops && !ObserveInstructions ? Sh2CompilationConstants.IdleAccelerationProfile : 0)
            | (_useNativeMappedReads ? Sh2CompilationConstants.MappedReadProfile : 0)
            | (_useNativeCachedReads ? Sh2CompilationConstants.CachedReadProfile : 0);
        return new(_portableFetchAddress, _portableMode, _portableVariant, 0);
    }
    private unsafe nint PortableRegisterPointer
        => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(R));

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
