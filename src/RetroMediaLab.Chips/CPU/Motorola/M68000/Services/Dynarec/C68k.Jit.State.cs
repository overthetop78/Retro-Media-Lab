using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private uint _jitExecutionPc;
    private int _jitExecutionCycles;
    private uint _jitOpcode;
    private uint _jitExit;
    private uint _jitPoint;
    private uint _jitFetchBias;
    private ulong _jitMode;
    private ulong _jitVariant;
    private nint _jitStatePointer;

    private J.Key GetJitKey()
    {
        _jitFetchBias = _basePc.Bias;
        _jitMode = _jitPoint | ((ulong)_jitOpcode << N.PointBits);
        _jitVariant = 0;
        return new(unchecked(_jitExecutionPc - _jitFetchBias), _jitMode, _jitVariant);
    }

    private unsafe nint JitDataPointer
        => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_data));
    private unsafe nint JitAddressPointer
        => (nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(_address));

    private sealed class NativeScalarLayout
    {
        private static readonly object CacheGate = new();
        private static NativeScalarLayout? _cached;
        private readonly int[] _offsets;
        internal int MinimumRelativeOffset { get; }
        internal int StateBytes { get; }
        internal int this[N.Word word] => _offsets[(int)word];

        private NativeScalarLayout(int[] offsets, int minimum, int bytes)
        {
            _offsets = offsets;
            MinimumRelativeOffset = minimum;
            StateBytes = bytes;
        }

        internal static NativeScalarLayout For(C68k cpu)
        {
            ArgumentNullException.ThrowIfNull(cpu);
            lock (CacheGate) return _cached ??= Create(cpu);
        }

        private static NativeScalarLayout Create(C68k cpu)
        {
            var relative = new long[(int)N.Word.Count];
            var widths = new int[relative.Length];
            Add(N.Word.Carry, ref cpu._carry);
            Add(N.Word.Overflow, ref cpu._overflow);
            Add(N.Word.NotZero, ref cpu._notZero);
            Add(N.Word.Negative, ref cpu._negative);
            Add(N.Word.Extend, ref cpu._extend);
            Add(N.Word.InterruptMask, ref cpu._interruptMask);
            Add(N.Word.Supervisor, ref cpu._supervisor);
            Add(N.Word.UserStack, ref cpu._usp);
            Add(N.Word.ProgramCounter, ref cpu._pc);
            Add(N.Word.Status, ref cpu._status);
            AddSigned(N.Word.IrqLine, ref cpu._irqLine);
            AddSigned(N.Word.CycleToDo, ref cpu._cycleToDo);
            AddSigned(N.Word.CycleIo, ref cpu._cycleIo);
            AddSigned(N.Word.CycleSup, ref cpu._cycleSup);
            Add(N.Word.Dirty, ref cpu._dirty1);
            Add(N.Word.ExecutionPc, ref cpu._jitExecutionPc);
            AddSigned(N.Word.ExecutionCycles, ref cpu._jitExecutionCycles);
            Add(N.Word.Opcode, ref cpu._jitOpcode);
            Add(N.Word.Exit, ref cpu._jitExit);
            Add(N.Word.Point, ref cpu._jitPoint);
            Add(N.Word.FetchBias, ref cpu._jitFetchBias);
            AddWide(N.Word.Mode, ref cpu._jitMode);
            AddWide(N.Word.Variant, ref cpu._jitVariant);

            long minimum = relative.Min();
            long maximum = minimum;
            for (int index = 0; index < relative.Length; index++)
            {
                if (widths[index] == 0) throw new InvalidOperationException(N.StateError);
                maximum = Math.Max(maximum, checked(relative[index] + widths[index]));
                for (int earlier = 0; earlier < index; earlier++)
                    if (relative[index] < relative[earlier] + widths[earlier] &&
                        relative[earlier] < relative[index] + widths[index])
                        throw new InvalidOperationException(N.StateError);
            }
            var offsets = new int[relative.Length];
            for (int index = 0; index < offsets.Length; index++)
                offsets[index] = checked((int)(relative[index] - minimum));
            return new NativeScalarLayout(offsets, checked((int)minimum), checked((int)(maximum - minimum)));

            void Add(N.Word word, ref uint value)
            {
                relative[(int)word] = (long)Unsafe.ByteOffset(ref cpu._carry, ref value);
                widths[(int)word] = sizeof(uint);
            }
            void AddSigned(N.Word word, ref int value)
                => Add(word, ref Unsafe.As<int, uint>(ref value));
            void AddWide(N.Word word, ref ulong value)
            {
                Add(word, ref Unsafe.As<ulong, uint>(ref value));
                widths[(int)word] = sizeof(ulong);
            }
        }
    }
}
