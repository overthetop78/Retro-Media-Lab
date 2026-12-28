using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Sh1CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1.Sh1CompilationConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;

internal sealed partial class Sh1State
{
    internal uint JitPoint;
    internal uint JitOpcode;
    internal uint JitFetchAddress;
    internal uint JitDelayAddress;
    internal uint JitProfile;
    internal ulong JitMode;
    internal ulong JitVariant;
    internal nint JitStatePointer;

    // Fetch and delay-slot addresses belong to the current execution. Only the
    // word already fetched and the processor profile determine its native body.
    internal ulong OpcodeAddress => (ulong)JitOpcode << Sh1CompilationConstants.InstructionAlignmentShift;

    internal Dynarec.TranslationLocation GetJitKey()
    {
        JitMode = JitPoint;
        JitVariant = JitProfile;
        ulong address = JitPoint == (uint)Sh1CompilationConstants.Point.Execute ? OpcodeAddress : JitFetchAddress;
        return new(address, JitMode, JitVariant, 0);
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
        internal int this[Sh1CompilationConstants.Word field] => _offsets[(int)field];
        private NativeScalarLayout(int[] offsets, int minimum, int bytes)
        {
            _offsets = offsets;
            MinimumRelativeOffset = minimum;
            StateBytes = bytes;
        }
        internal static NativeScalarLayout For(Sh1State state)
        {
            ArgumentNullException.ThrowIfNull(state);
            lock (CacheGate) return _cached ??= Create(state);
        }
        private static NativeScalarLayout Create(Sh1State state)
        {
            var relative = new long[(int)Sh1CompilationConstants.Word.Count];
            var widths = new int[relative.Length];
            Add(Sh1CompilationConstants.Word.Status, ref state.SR.All);
            Add(Sh1CompilationConstants.Word.GlobalBase, ref state.GBR);
            Add(Sh1CompilationConstants.Word.VectorBase, ref state.VBR);
            Add(Sh1CompilationConstants.Word.MultiplyHigh, ref state.MACH);
            Add(Sh1CompilationConstants.Word.MultiplyLow, ref state.MACL);
            Add(Sh1CompilationConstants.Word.Procedure, ref state.PR);
            Add(Sh1CompilationConstants.Word.ProgramCounter, ref state.PC);
            Add(Sh1CompilationConstants.Word.Delay, ref state.Delay);
            Add(Sh1CompilationConstants.Word.Cycles, ref state.Cycles);
            Add(Sh1CompilationConstants.Word.Point, ref state.JitPoint);
            Add(Sh1CompilationConstants.Word.Opcode, ref state.JitOpcode);
            Add(Sh1CompilationConstants.Word.FetchAddress, ref state.JitFetchAddress);
            Add(Sh1CompilationConstants.Word.DelayAddress, ref state.JitDelayAddress);
            Add(Sh1CompilationConstants.Word.Profile, ref state.JitProfile);
            AddWide(Sh1CompilationConstants.Word.Mode, ref state.JitMode);
            AddWide(Sh1CompilationConstants.Word.Variant, ref state.JitVariant);
            long minimum = relative.Min();
            long maximum = minimum;
            for (int index = 0; index < relative.Length; index++)
            {
                if (widths[index] == 0) throw new InvalidOperationException(Sh1CompilationConstants.StateError);
                maximum = Math.Max(maximum, checked(relative[index] + widths[index]));
                for (int earlier = 0; earlier < index; earlier++)
                    if (relative[index] < relative[earlier] + widths[earlier] &&
                        relative[earlier] < relative[index] + widths[index])
                        throw new InvalidOperationException(Sh1CompilationConstants.StateError);
            }
            var offsets = new int[relative.Length];
            for (int index = 0; index < offsets.Length; index++)
                offsets[index] = checked((int)(relative[index] - minimum));
            return new NativeScalarLayout(offsets, checked((int)minimum), checked((int)(maximum - minimum)));

            void Add(Sh1CompilationConstants.Word field, ref uint value)
            {
                relative[(int)field] = (long)Unsafe.ByteOffset(ref state.GBR, ref value);
                widths[(int)field] = sizeof(uint);
            }
            void AddWide(Sh1CompilationConstants.Word field, ref ulong value)
            {
                Add(field, ref Unsafe.As<ulong, uint>(ref value));
                widths[(int)field] = sizeof(ulong);
            }
        }
    }
}
