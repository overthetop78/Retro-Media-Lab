using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2GenericJitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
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

    private J.Key GetPortableKey()
    {
        _portableMode = _portablePoint | ((ulong)_portableOpcode << N.PointBits);
        _portableVariant = (AccelerateIdleLoops && !ObserveInstructions ? N.IdleAccelerationProfile : 0)
            | (_useNativeMappedReads ? N.MappedReadProfile : 0)
            | (_useNativeCachedReads ? N.CachedReadProfile : 0);
        return new(_portableFetchAddress, _portableMode, _portableVariant);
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
        internal int this[N.Word field] => _offsets[(int)field];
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
            if (Unsafe.SizeOf<Status>() != sizeof(uint)) throw new InvalidOperationException(N.StateError);
            var relative = new long[(int)N.Word.Count];
            var widths = new int[relative.Length];
            Add(N.Word.ProgramCounter, ref cpu.PC);
            Add(N.Word.PendingCounter, ref cpu.PPC);
            Add(N.Word.GlobalBase, ref cpu.GBR);
            Add(N.Word.VectorBase, ref cpu.VBR);
            Add(N.Word.Procedure, ref cpu.PR);
            Add(N.Word.InterruptDelay, ref cpu.ID);
            Add(N.Word.ExceptionTrap, ref cpu.ET);
            Add(N.Word.PollingEpoch, ref cpu._pollingEpoch);
            Add(N.Word.Branch, ref Unsafe.As<int, uint>(ref cpu._branch));
            Add(N.Word.Status, ref Unsafe.As<Status, uint>(ref cpu.SR));
            AddWide(N.Word.Accumulator, ref Unsafe.As<long, ulong>(ref cpu.MAC));
            Add(N.Word.Point, ref cpu._portablePoint);
            Add(N.Word.Opcode, ref cpu._portableOpcode);
            Add(N.Word.FetchAddress, ref cpu._portableFetchAddress);
            Add(N.Word.ReadValue, ref cpu._portableReadValue);
            Add(N.Word.ReadSucceeded, ref cpu._portableReadSucceeded);
            Add(N.Word.ReadAllowed, ref cpu._portableReadAllowed);
            Add(N.Word.RuntimeMemoryFlags, ref cpu._portableMemoryFlags);
            AddWide(N.Word.Cycles, ref cpu._cycles);
            AddWide(N.Word.BusDeadline, ref cpu._busDeadline);
            AddWide(N.Word.Mode, ref cpu._portableMode);
            AddWide(N.Word.Variant, ref cpu._portableVariant);
            long minimum = relative.Min();
            long maximum = minimum;
            var offsets = new int[relative.Length];
            ulong revision = N.LayoutHashOffset;
            for (int index = 0; index < relative.Length; index++)
            {
                if (widths[index] == 0) throw new InvalidOperationException(N.StateError);
                maximum = Math.Max(maximum, checked(relative[index] + widths[index]));
                for (int earlier = 0; earlier < index; earlier++)
                    if (relative[index] < relative[earlier] + widths[earlier] &&
                        relative[earlier] < relative[index] + widths[index])
                        throw new InvalidOperationException(N.StateError);
                offsets[index] = checked((int)(relative[index] - minimum));
                revision = unchecked((revision ^ (uint)offsets[index]) * N.LayoutHashPrime);
                revision = unchecked((revision ^ (uint)widths[index]) * N.LayoutHashPrime);
            }
            int bytes = checked((int)(maximum - minimum));
            revision = unchecked((revision ^ (uint)bytes) * N.LayoutHashPrime);
            return new PortableStateLayout(offsets, checked((int)minimum), bytes, revision);

            void Add(N.Word field, ref uint value)
            {
                relative[(int)field] = (long)Unsafe.ByteOffset(ref cpu.PC, ref value);
                widths[(int)field] = sizeof(uint);
            }
            void AddWide(N.Word field, ref ulong value)
            {
                Add(field, ref Unsafe.As<ulong, uint>(ref value));
                widths[(int)field] = sizeof(ulong);
            }
        }
    }
}
