using RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Enums;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80BusJitConstants;
using F = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Constants.Z80Flags;
using A = RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services.Z80BusIrArithmetic;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Z80.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private readonly J.Builder _b;
        private readonly J.Key _key;
        private readonly byte _opcode;
        private readonly CpuZ80Index _index;
        private readonly CpuZ80Operation _operation;
        private readonly CpuZ80Flow _flow;
        private readonly byte _registerCode, _pairCode;
        private readonly Z80InterruptMode _interruptMode;
        private readonly bool _interruptSequence;

        internal BusInstructionEmitter(J.Key key)
        {
            _key = key;
            _b = new J.Builder(key, N.StateBytes);
            _opcode = (byte)(key.Mode >> N.OpcodeShift);
            _index = (CpuZ80Index)(byte)(key.Mode >> N.IndexShift);
            _operation = (CpuZ80Operation)(byte)(key.Mode >> N.OperationShift);
            _flow = (CpuZ80Flow)(byte)(key.Mode >> N.FlowShift);
            _registerCode = (byte)(key.Mode >> N.RegisterShift);
            _pairCode = (byte)(key.Mode >> N.PairShift);
            uint interruptKey = (byte)(key.Mode >> N.InterruptShift);
            _interruptMode = (Z80InterruptMode)(interruptKey & N.InterruptModeMask);
            _interruptSequence = (interruptKey & N.InterruptSequenceFlag) != 0;
        }

        private J.Value C(uint value) => _b.Constant(value);
        private J.Value Load(N.Word word) => _b.LoadState((int)word * sizeof(uint), J.IrType.I32);
        private void Store(N.Word word, J.Value value) => _b.StoreState((int)word * sizeof(uint), value);
        private void Store(N.Word word, uint value) => Store(word, C(value));
        private J.Value Op(J.IrOp op, J.Value x, J.Value y) => _b.Binary(op, x, y, J.IrType.I32);
        private J.Value Add(J.Value x, J.Value y) => Op(J.IrOp.Add, x, y);
        private J.Value Sub(J.Value x, J.Value y) => Op(J.IrOp.Subtract, x, y);
        private J.Value And(J.Value x, uint mask) => Op(J.IrOp.And, x, C(mask));
        private J.Value Or(J.Value x, J.Value y) => Op(J.IrOp.Or, x, y);
        private J.Value Xor(J.Value x, J.Value y) => Op(J.IrOp.Xor, x, y);
        private J.Value Shl(J.Value value, uint count) => Op(J.IrOp.ShiftLeft, value, C(count));
        private J.Value Shr(J.Value value, uint count) => Op(J.IrOp.ShiftRight, value, C(count));
        private J.Value Eq(J.Value value, uint expected) => Op(J.IrOp.Equal, value, C(expected));
        private J.Value NonZero(J.Value value) => Op(J.IrOp.LessUnsigned, C(0), value);
        private J.Value Byte(J.Value value) => A.Byte(_b, value);
        private J.Value Word(J.Value value) => A.Word(_b, value);
        private J.Value SignedByte(J.Value value)
            => Op(J.IrOp.ShiftArithmetic, Shl(Byte(value), 24), C(24));
        private J.Value Accumulator => Shr(Load(N.Word.AF), N.ByteBits);
        private J.Value Flags => Byte(Load(N.Word.AF));
        private N.Word ActivePairWord => _index switch
        {
            CpuZ80Index.IX => N.Word.IX,
            CpuZ80Index.IY => N.Word.IY,
            _ => N.Word.HL
        };
        private J.Value ActivePair => Load(ActivePairWord);
        private void SetActivePair(J.Value value) => Store(ActivePairWord, Word(value));
        private void SetAccumulator(J.Value value)
            => Store(N.Word.AF, Or(Shl(Byte(value), N.ByteBits), Flags));
        private void SetFlags(J.Value value)
        {
            Store(N.Word.AF, Or(And(Load(N.Word.AF), N.WordMask ^ N.ByteMask), Byte(value)));
            Store(N.Word.FlagsModified, 1);
        }
        private void Apply(A.Result result, bool accumulator = true)
        {
            if (accumulator) SetAccumulator(result.Value);
            SetFlags(result.Flags);
        }

        private N.Word PairWord(int pair, bool stack = false) => pair switch
        {
            0 => N.Word.BC, 1 => N.Word.DE, 2 => ActivePairWord,
            3 => stack ? N.Word.AF : N.Word.SP,
            _ => throw new ArgumentOutOfRangeException(nameof(pair))
        };
        private J.Value Pair(int pair, bool stack = false) => Load(PairWord(pair, stack));
        private void SetPair(int pair, J.Value value, bool stack = false)
            => Store(PairWord(pair, stack), Word(value));
        private N.Word RegisterPair(int register, bool substituteIndex = true) => register switch
        {
            0 or 1 => N.Word.BC, 2 or 3 => N.Word.DE,
            4 or 5 => substituteIndex ? ActivePairWord : N.Word.HL,
            7 => N.Word.AF,
            _ => throw new ArgumentOutOfRangeException(nameof(register))
        };
        private J.Value Register(int register, bool substituteIndex = true)
        {
            J.Value pair = Load(RegisterPair(register, substituteIndex));
            return register == 7 || (register & 1) == 0 ? Shr(pair, N.ByteBits) : Byte(pair);
        }
        private void SetRegister(int register, J.Value value, bool substituteIndex = true)
        {
            N.Word pair = RegisterPair(register, substituteIndex);
            bool high = register == 7 || (register & 1) == 0;
            Store(pair, high
                ? Or(And(Load(pair), N.ByteMask), Shl(Byte(value), N.ByteBits))
                : Or(And(Load(pair), N.WordMask ^ N.ByteMask), Byte(value)));
        }
        private void Exchange(N.Word x, N.Word y)
        {
            J.Value beforeX = Load(x), beforeY = Load(y);
            Store(x, beforeY);
            Store(y, beforeX);
        }
        private J.Value Condition(int condition)
        {
            uint mask = (condition / 2) switch
            {
                0 => F.Zero, 1 => F.Carry, 2 => F.ParityOverflow,
                3 => F.Sign, _ => throw new ArgumentOutOfRangeException(nameof(condition))
            };
            J.Value clear = Eq(And(Flags, mask), 0);
            return (condition & 1) == 0 ? clear : Xor(clear, C(1));
        }
        private void Call(N.Helper helper, params J.Value[] arguments)
            => _b.Call((int)helper, null, arguments);
        private void Retire() => Call(N.Helper.Retire);
        private void ConditionalInternal(J.Value condition, int clocks, CpuZ80Flow flow)
            => Call(N.Helper.ConditionalInternal, condition, C(checked((uint)clocks)), C((uint)flow));
        private void ConditionalRead(J.Value condition, J.Value address, CpuZ80Flow flow)
            => Call(N.Helper.ConditionalRead, condition, Word(address), C((uint)flow));
        private void ConditionalStore(N.Word word, J.Value condition, J.Value value)
            => Store(word, _b.Choose(condition, value, Load(word)));
        private void Fetch(bool ed = false, bool cb = false, bool index = false)
            => Call(N.Helper.Fetch, C(ed ? 1u : 0u), C(cb ? 1u : 0u), C(index ? 1u : 0u));
        private void Internal(int clocks, CpuZ80Flow flow)
            => Call(N.Helper.Internal, C(checked((uint)clocks)), C((uint)flow));
        private void Cycle(Z80BusCycle kind, J.Value address, J.Value data,
            bool holdData = false, J.Value? refresh = null)
            => Call(N.Helper.Cycle, C((uint)kind), Word(address), refresh ?? C(0),
                Byte(data), C(holdData ? 1u : 0u));
        private void Read(J.Value address, CpuZ80Flow flow)
        {
            Store(N.Word.Flow, (uint)flow);
            Cycle(Z80BusCycle.MemoryRead, address, C(0));
        }
        private void Write(J.Value address, J.Value data,
            CpuZ80Flow flow = CpuZ80Flow.WriteMemory, bool holdData = false)
        {
            Store(N.Word.Flow, (uint)flow);
            Cycle(Z80BusCycle.MemoryWrite, address, data, holdData);
        }
        private void Operand(CpuZ80Flow flow)
        {
            J.Value address = Load(N.Word.PC);
            Store(N.Word.PC, Word(Add(address, C(1))));
            Read(address, flow);
        }
        private void ImmediateWord(CpuZ80Operation operation)
        {
            Store(N.Word.Operation, (uint)operation);
            Operand(CpuZ80Flow.ImmediateLow);
        }
        private void Indexed(CpuZ80Operation operation)
        {
            Store(N.Word.Operation, (uint)operation);
            Operand(CpuZ80Flow.IndexDisplacement);
        }
        private void PairOperation(CpuZ80Operation operation, int clocks)
        {
            Store(N.Word.Operation, (uint)operation);
            Store(N.Word.PairCode, (uint)((_opcode >> 4) & 3));
            Internal(clocks, CpuZ80Flow.InternalOperation);
        }
        private void Push(CpuZ80Operation operation, J.Value value)
        {
            Store(N.Word.Operation, (uint)operation);
            Store(N.Word.TemporaryWord, Word(value));
            Internal(1, CpuZ80Flow.InternalPush);
        }
        private void Pop(CpuZ80Operation operation)
        {
            Store(N.Word.Operation, (uint)operation);
            Read(Load(N.Word.SP), CpuZ80Flow.PopLow);
        }
        private void LatchNext(J.Value address) => Store(N.Word.WZ, Word(Add(address, C(1))));
        private void LatchByteStore(J.Value address)
            => Store(N.Word.WZ, Or(Shl(Accumulator, N.ByteBits), Byte(Add(address, C(1)))));
        private void Control(N.ControlAction action, bool value)
            => Call(N.Helper.Control, C((uint)action), C(value ? 1u : 0u));
        private void Interrupt(N.InterruptAction action, uint value = 0)
            => Call(N.Helper.InterruptControl, C((uint)action), C(value));
        private void Arithmetic(J.Value operand)
        {
            int kind = (_opcode >> 3) & 7;
            if (kind is >= 4 and <= 6)
                Apply(A.Logic8(_b, Accumulator, operand, kind));
            else
                Apply(A.AddSubtract8(_b, Accumulator, operand,
                    kind is 1 or 3 ? Flags : C(0), kind is 2 or 3 or 7, kind == 7), kind != 7);
        }
    }
}
