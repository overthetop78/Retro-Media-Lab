using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public sealed partial class Sh2State
{
    internal uint JitPoint;
    internal uint JitOpcode;
    internal uint JitFetchAddress;
    internal uint JitDelayAddress;
    internal uint JitProfile;
    internal ulong JitMode;
    internal ulong JitVariant;
    internal nint JitStatePointer;

    internal DynarecApi.Key GetJitKey()
    {
        JitMode = JitPoint | ((ulong)JitOpcode << Sh2JitConstants.PointBits);
        JitVariant = JitProfile;
        return new(JitFetchAddress, JitMode, JitVariant);
    }
    internal unsafe nint JitRegisterPointer
        => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(R));

    internal sealed class NativeScalarLayout
    {
        private static readonly object CacheGate = new();
        private static NativeScalarLayout? _cached;
        private readonly int[] _offsets;
        internal int MinimumRelativeOffset { get; }
        internal int StateBytes { get; }
        internal int this[Sh2JitConstants.Word field] => _offsets[(int)field];
        private NativeScalarLayout(int[] offsets, int minimum, int bytes)
        {
            _offsets = offsets;
            MinimumRelativeOffset = minimum;
            StateBytes = bytes;
        }
        internal static NativeScalarLayout For(Sh2State state)
        {
            ArgumentNullException.ThrowIfNull(state);
            lock (CacheGate) return _cached ??= Create(state);
        }
        private static NativeScalarLayout Create(Sh2State state)
        {
            var relative = new long[(int)Sh2JitConstants.Word.Count];
            var widths = new int[relative.Length];
            Add(Sh2JitConstants.Word.Status, ref state.SR.All);
            Add(Sh2JitConstants.Word.GlobalBase, ref state.GBR);
            Add(Sh2JitConstants.Word.VectorBase, ref state.VBR);
            Add(Sh2JitConstants.Word.MultiplyHigh, ref state.MACH);
            Add(Sh2JitConstants.Word.MultiplyLow, ref state.MACL);
            Add(Sh2JitConstants.Word.Procedure, ref state.PR);
            Add(Sh2JitConstants.Word.ProgramCounter, ref state.PC);
            Add(Sh2JitConstants.Word.Delay, ref state.Delay);
            Add(Sh2JitConstants.Word.Cycles, ref state.Cycles);
            Add(Sh2JitConstants.Word.Point, ref state.JitPoint);
            Add(Sh2JitConstants.Word.Opcode, ref state.JitOpcode);
            Add(Sh2JitConstants.Word.FetchAddress, ref state.JitFetchAddress);
            Add(Sh2JitConstants.Word.DelayAddress, ref state.JitDelayAddress);
            Add(Sh2JitConstants.Word.Profile, ref state.JitProfile);
            AddWide(Sh2JitConstants.Word.Mode, ref state.JitMode);
            AddWide(Sh2JitConstants.Word.Variant, ref state.JitVariant);
            long minimum = relative.Min();
            long maximum = minimum;
            for (int index = 0; index < relative.Length; index++)
            {
                if (widths[index] == 0) throw new InvalidOperationException(Sh2JitConstants.StateError);
                maximum = Math.Max(maximum, checked(relative[index] + widths[index]));
                for (int earlier = 0; earlier < index; earlier++)
                    if (relative[index] < relative[earlier] + widths[earlier] &&
                        relative[earlier] < relative[index] + widths[index])
                        throw new InvalidOperationException(Sh2JitConstants.StateError);
            }
            var offsets = new int[relative.Length];
            for (int index = 0; index < offsets.Length; index++)
                offsets[index] = checked((int)(relative[index] - minimum));
            return new NativeScalarLayout(offsets, checked((int)minimum), checked((int)(maximum - minimum)));

            void Add(Sh2JitConstants.Word field, ref uint value)
            {
                relative[(int)field] = (long)Unsafe.ByteOffset(ref state.GBR, ref value);
                widths[(int)field] = sizeof(uint);
            }
            void AddWide(Sh2JitConstants.Word field, ref ulong value)
            {
                Add(field, ref Unsafe.As<ulong, uint>(ref value));
                widths[(int)field] = sizeof(ulong);
            }
        }
    }
}
