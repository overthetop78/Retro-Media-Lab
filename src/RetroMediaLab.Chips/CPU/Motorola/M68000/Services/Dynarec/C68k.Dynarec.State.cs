using System.Runtime.CompilerServices;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private uint _jitExecutionPc;
    private int _jitExecutionCycles;
    private uint _jitOpcode;
    private uint _jitExit;
    private uint _jitPoint;
    private uint _jitFetchBias;
    private uint _jitFetchReady;
    private uint _jitFetchValue;
    private ulong _jitMode;
    private ulong _jitVariant;
    private nint _jitStatePointer;
    private uint _jitReadStart;
    private uint _jitReadLength;
    private uint _jitReadMask;
    private uint _jitReadByteXor;

    // Next already consumed the opcode. Extension words and PC-relative operations
    // use the current fetch buffer, bank bias and PC, never the dispatch index.
    private ulong OpcodeAddress => (ulong)_jitOpcode << C68kConstants.InstructionAlignmentShift;

    private Dynarec.TranslationLocation GetJitKey()
    {
        _jitFetchBias = _basePc.Bias;
        _jitMode = _jitPoint;
        _jitVariant = ReadWindowProvider is null ? 0UL : 1UL;
        ulong address = _jitPoint == (uint)C68kConstants.Point.Execute
            ? OpcodeAddress : unchecked(_jitExecutionPc - _jitFetchBias);
        return new(address, _jitMode, _jitVariant, 0);
    }

    private sealed class NativeScalarLayout
    {
        private static readonly object CacheGate = new();
        private static NativeScalarLayout? _cached;
        private readonly int[] _offsets;
        internal int MinimumRelativeOffset { get; }
        internal int StateBytes { get; }
        internal int this[C68kConstants.Word word] => _offsets[(int)word];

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
            var relative = new long[(int)C68kConstants.Word.Count];
            var widths = new int[relative.Length];
            Add(C68kConstants.Word.Carry, ref cpu._carry);
            Add(C68kConstants.Word.Overflow, ref cpu._overflow);
            Add(C68kConstants.Word.NotZero, ref cpu._notZero);
            Add(C68kConstants.Word.Negative, ref cpu._negative);
            Add(C68kConstants.Word.Extend, ref cpu._extend);
            Add(C68kConstants.Word.InterruptMask, ref cpu._interruptMask);
            Add(C68kConstants.Word.Supervisor, ref cpu._supervisor);
            Add(C68kConstants.Word.UserStack, ref cpu._usp);
            Add(C68kConstants.Word.ProgramCounter, ref cpu._pc);
            Add(C68kConstants.Word.Status, ref cpu._status);
            AddSigned(C68kConstants.Word.IrqLine, ref cpu._irqLine);
            AddSigned(C68kConstants.Word.CycleToDo, ref cpu._cycleToDo);
            AddSigned(C68kConstants.Word.CycleIo, ref cpu._cycleIo);
            AddSigned(C68kConstants.Word.CycleSup, ref cpu._cycleSup);
            Add(C68kConstants.Word.Dirty, ref cpu._dirty1);
            Add(C68kConstants.Word.ExecutionPc, ref cpu._jitExecutionPc);
            AddSigned(C68kConstants.Word.ExecutionCycles, ref cpu._jitExecutionCycles);
            Add(C68kConstants.Word.Opcode, ref cpu._jitOpcode);
            Add(C68kConstants.Word.Exit, ref cpu._jitExit);
            Add(C68kConstants.Word.Point, ref cpu._jitPoint);
            Add(C68kConstants.Word.FetchBias, ref cpu._jitFetchBias);
            Add(C68kConstants.Word.FetchReady, ref cpu._jitFetchReady);
            Add(C68kConstants.Word.FetchValue, ref cpu._jitFetchValue);
            AddWide(C68kConstants.Word.Mode, ref cpu._jitMode);
            AddWide(C68kConstants.Word.Variant, ref cpu._jitVariant);
            Add(C68kConstants.Word.ReadStart, ref cpu._jitReadStart);
            Add(C68kConstants.Word.ReadLength, ref cpu._jitReadLength);
            Add(C68kConstants.Word.ReadMask, ref cpu._jitReadMask);
            Add(C68kConstants.Word.ReadByteXor, ref cpu._jitReadByteXor);

            long minimum = relative.Min();
            long maximum = minimum;
            for (int index = 0; index < relative.Length; index++)
            {
                if (widths[index] == 0) throw new InvalidOperationException(C68kConstants.StateError);
                maximum = Math.Max(maximum, checked(relative[index] + widths[index]));
                for (int earlier = 0; earlier < index; earlier++)
                    if (relative[index] < relative[earlier] + widths[earlier] &&
                        relative[earlier] < relative[index] + widths[index])
                        throw new InvalidOperationException(C68kConstants.StateError);
            }
            var offsets = new int[relative.Length];
            for (int index = 0; index < offsets.Length; index++)
                offsets[index] = checked((int)(relative[index] - minimum));
            return new NativeScalarLayout(offsets, checked((int)minimum), checked((int)(maximum - minimum)));

            void Add(C68kConstants.Word word, ref uint value)
            {
                relative[(int)word] = (long)Unsafe.ByteOffset(ref cpu._carry, ref value);
                widths[(int)word] = sizeof(uint);
            }
            void AddSigned(C68kConstants.Word word, ref int value)
                => Add(word, ref Unsafe.As<int, uint>(ref value));
            void AddWide(C68kConstants.Word word, ref ulong value)
            {
                Add(word, ref Unsafe.As<ulong, uint>(ref value));
                widths[(int)word] = sizeof(ulong);
            }
        }
    }
}
