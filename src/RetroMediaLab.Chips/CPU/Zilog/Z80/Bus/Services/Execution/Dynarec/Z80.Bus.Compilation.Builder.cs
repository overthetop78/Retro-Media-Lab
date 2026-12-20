using Z80CompilationArithmetic = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationArithmetic;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Enums;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Contracts;
using Z80DecodeTable = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Z80DecodeTable;
using Z80CompilationFlags = RetroMediaLab.Chips.CPU.Zilog.Z80.Common.Services.Compilation.Z80CompilationFlags;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;
using Z80Flags = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80Flags;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        private readonly Dynarec.RegionBuilder _b;
        private readonly int _entry;
        private static readonly Dynarec.StateField[] Fields = CreateFields();
        private static Dynarec.StateField[] CreateFields()
        {
            var fields = new List<Dynarec.StateField>();
            for (int offset = 0; offset < Z80BusCompilationConstants.StateBytes; offset += sizeof(uint))
            {
                bool wide = offset == Z80BusCompilationConstants.ModeOffset || offset == Z80BusCompilationConstants.VariantOffset;
                fields.Add(new(fields.Count, offset, wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
                if (wide) offset += sizeof(uint);
            }
            return fields.ToArray();
        }
        private static int Field(int offset)
        {
            for (int field = 0; field < Fields.Length; field++)
                if (Fields[field].Offset == offset) return field;
            throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
        }
        private readonly Dynarec.TranslationLocation _key;
        private Z80CompilationFlags.Access FlagsAccess => new(_key,
            Z80BusCompilationConstants.FirstFlagsSpace, Z80BusCompilationConstants.FirstFlagsReadHelper);
        private readonly byte _opcode;
        private ref readonly Z80DecodedInstruction OpcodeFields => ref Z80DecodeTable.Decode(_opcode);
        private readonly CpuZ80Index _index;
        private readonly CpuZ80Operation _operation;
        private readonly CpuZ80Flow _flow;
        private readonly byte _registerCode, _pairCode;
        private readonly Z80InterruptMode _interruptMode;
        private readonly bool _interruptSequence;

        internal BusInstructionEmitter(Dynarec.TranslationLocation key)
        {
            _key = key;
            _b = new(new(new Guid(Z80BusCompilationConstants.FrontendId), Z80BusCompilationConstants.FrontendRevision,
                Z80BusCompilationConstants.StateRevision, Z80BusCompilationConstants.HelperRevision),
                key, Z80BusCompilationConstants.StateBytes, Fields);
            _entry = _b.CreateBlock();
            _b.SelectBlock(_entry);
            _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                immediate: Z80BusCompilationConstants.ContinuationBudget, auxiliary: _b.AddExit(key, [], false));
            _opcode = (byte)(key.Mode >> Z80BusCompilationConstants.OpcodeShift);
            _index = (CpuZ80Index)(byte)(key.Mode >> Z80BusCompilationConstants.IndexShift);
            _operation = (CpuZ80Operation)(byte)(key.Mode >> Z80BusCompilationConstants.OperationShift);
            _flow = (CpuZ80Flow)(byte)(key.Mode >> Z80BusCompilationConstants.FlowShift);
            _registerCode = (byte)(key.Mode >> Z80BusCompilationConstants.RegisterShift);
            _pairCode = (byte)(key.Mode >> Z80BusCompilationConstants.PairShift);
            uint interruptKey = (byte)(key.Mode >> Z80BusCompilationConstants.InterruptShift);
            _interruptMode = (Z80InterruptMode)(interruptKey & Z80BusCompilationConstants.InterruptModeMask);
            _interruptSequence = (interruptKey & Z80BusCompilationConstants.InterruptSequenceFlag) != 0;
        }

        private Dynarec.Value C(uint value) => _b.Constant(Dynarec.DataType.I32, value);
        private Dynarec.Value Load(Z80BusCompilationConstants.Word word)
            => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: Field((int)word * sizeof(uint)));
        private Dynarec.Value LoadWide(int offset)
            => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I64, auxiliary: Field(offset));
        private void Store(Z80BusCompilationConstants.Word word, Dynarec.Value value)
            => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None,
                auxiliary: Field((int)word * sizeof(uint)));
        private void Store(Z80BusCompilationConstants.Word word, uint value) => Store(word, C(value));
        private Dynarec.Value Op(Dynarec.IrOp op, Dynarec.Value x, Dynarec.Value y) => _b.Emit(op, Dynarec.DataType.I32, x, y);
        private Dynarec.Value Unary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
            => _b.Emit(operation, type, value);
        private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
            => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
        private Dynarec.Value Add(Dynarec.Value x, Dynarec.Value y) => Op(Dynarec.IrOp.Add, x, y);
        private Dynarec.Value Sub(Dynarec.Value x, Dynarec.Value y) => Op(Dynarec.IrOp.Subtract, x, y);
        private Dynarec.Value And(Dynarec.Value x, uint mask) => Op(Dynarec.IrOp.And, x, C(mask));
        private Dynarec.Value Or(Dynarec.Value x, Dynarec.Value y) => Op(Dynarec.IrOp.Or, x, y);
        private Dynarec.Value Xor(Dynarec.Value x, Dynarec.Value y) => Op(Dynarec.IrOp.Xor, x, y);
        private Dynarec.Value Shl(Dynarec.Value value, uint count) => Op(Dynarec.IrOp.ShiftLeft, value, C(count));
        private Dynarec.Value Shr(Dynarec.Value value, uint count) => Op(Dynarec.IrOp.ShiftRight, value, C(count));
        private Dynarec.Value Eq(Dynarec.Value value, uint expected) => Op(Dynarec.IrOp.Equal, value, C(expected));
        private Dynarec.Value NonZero(Dynarec.Value value) => Op(Dynarec.IrOp.LessUnsigned, C(0), value);
        private Dynarec.Value Byte(Dynarec.Value value) => Z80CompilationArithmetic.Byte(_b, value);
        private Dynarec.Value Word(Dynarec.Value value) => Z80CompilationArithmetic.Word(_b, value);
        private Dynarec.Value SignedByte(Dynarec.Value value)
            => Op(Dynarec.IrOp.ShiftArithmetic, Shl(Byte(value), 24), C(24));
        private Dynarec.Value Accumulator => Shr(Load(Z80BusCompilationConstants.Word.AF), Z80BusCompilationConstants.ByteBits);
        private Dynarec.Value Flags => Byte(Load(Z80BusCompilationConstants.Word.AF));
        private Z80BusCompilationConstants.Word ActivePairWord => _index switch
        {
            CpuZ80Index.IX => Z80BusCompilationConstants.Word.IX,
            CpuZ80Index.IY => Z80BusCompilationConstants.Word.IY,
            _ => Z80BusCompilationConstants.Word.HL
        };
        private Dynarec.Value ActivePair => Load(ActivePairWord);
        private void SetActivePair(Dynarec.Value value) => Store(ActivePairWord, Word(value));
        private void SetAccumulator(Dynarec.Value value)
            => Store(Z80BusCompilationConstants.Word.AF, Or(Shl(Byte(value), Z80BusCompilationConstants.ByteBits), Flags));
        private void SetFlags(Dynarec.Value value)
        {
            Store(Z80BusCompilationConstants.Word.AF, Or(And(Load(Z80BusCompilationConstants.Word.AF), Z80BusCompilationConstants.WordMask ^ Z80BusCompilationConstants.ByteMask), Byte(value)));
            Store(Z80BusCompilationConstants.Word.FlagsModified, 1);
        }
        private void Apply(Z80CompilationArithmetic.Result result, bool accumulator = true)
        {
            if (accumulator) SetAccumulator(result.Value);
            SetFlags(result.Flags);
        }

        private Z80BusCompilationConstants.Word PairWord(int pair, bool stack = false) => pair switch
        {
            0 => Z80BusCompilationConstants.Word.BC, 1 => Z80BusCompilationConstants.Word.DE, 2 => ActivePairWord,
            3 => stack ? Z80BusCompilationConstants.Word.AF : Z80BusCompilationConstants.Word.SP,
            _ => throw new ArgumentOutOfRangeException(nameof(pair))
        };
        private Dynarec.Value Pair(int pair, bool stack = false) => Load(PairWord(pair, stack));
        private void SetPair(int pair, Dynarec.Value value, bool stack = false)
            => Store(PairWord(pair, stack), Word(value));
        private Z80BusCompilationConstants.Word RegisterPair(int register, bool substituteIndex = true) => register switch
        {
            0 or 1 => Z80BusCompilationConstants.Word.BC, 2 or 3 => Z80BusCompilationConstants.Word.DE,
            4 or 5 => substituteIndex ? ActivePairWord : Z80BusCompilationConstants.Word.HL,
            7 => Z80BusCompilationConstants.Word.AF,
            _ => throw new ArgumentOutOfRangeException(nameof(register))
        };
        private Dynarec.Value Register(int register, bool substituteIndex = true)
        {
            Dynarec.Value pair = Load(RegisterPair(register, substituteIndex));
            return register == 7 || (register & 1) == 0 ? Shr(pair, Z80BusCompilationConstants.ByteBits) : Byte(pair);
        }
        private void SetRegister(int register, Dynarec.Value value, bool substituteIndex = true)
        {
            Z80BusCompilationConstants.Word pair = RegisterPair(register, substituteIndex);
            bool high = register == 7 || (register & 1) == 0;
            Store(pair, high
                ? Or(And(Load(pair), Z80BusCompilationConstants.ByteMask), Shl(Byte(value), Z80BusCompilationConstants.ByteBits))
                : Or(And(Load(pair), Z80BusCompilationConstants.WordMask ^ Z80BusCompilationConstants.ByteMask), Byte(value)));
        }
        private void Exchange(Z80BusCompilationConstants.Word x, Z80BusCompilationConstants.Word y)
        {
            Dynarec.Value beforeX = Load(x), beforeY = Load(y);
            Store(x, beforeY);
            Store(y, beforeX);
        }
        private Dynarec.Value Condition(int condition)
            => Z80CompilationArithmetic.Condition(_b, Flags, condition);
        private void Call(Z80BusCompilationConstants.Helper helper, params Dynarec.Value[] arguments)
        {
            _b.Call((int)helper, arguments, null, _b.AddExit(_key, [], false), out int site);
            _b.SetCallSuccessExit(site, _b.AddExit(_key, [], true));
        }
        private void Retire() => Call(Z80BusCompilationConstants.Helper.Retire);
        private void ConditionalInternal(Dynarec.Value condition, int clocks, CpuZ80Flow flow)
            => Call(Z80BusCompilationConstants.Helper.ConditionalInternal, condition, C(checked((uint)clocks)), C((uint)flow));
        private void ConditionalRead(Dynarec.Value condition, Dynarec.Value address, CpuZ80Flow flow)
            => Call(Z80BusCompilationConstants.Helper.ConditionalRead, condition, Word(address), C((uint)flow));
        private void ConditionalStore(Z80BusCompilationConstants.Word word, Dynarec.Value condition, Dynarec.Value value)
            => Store(word, Choose(condition, value, Load(word)));
        private void Fetch(bool ed = false, bool cb = false, bool index = false)
            => Call(Z80BusCompilationConstants.Helper.Fetch, C(ed ? 1u : 0u), C(cb ? 1u : 0u), C(index ? 1u : 0u));
        private void Internal(int clocks, CpuZ80Flow flow)
            => Call(Z80BusCompilationConstants.Helper.Internal, C(checked((uint)clocks)), C((uint)flow));
        private void Cycle(Z80BusCycle kind, Dynarec.Value address, Dynarec.Value data,
            bool holdData = false, Dynarec.Value? refresh = null)
            => Call(Z80BusCompilationConstants.Helper.Cycle, C((uint)kind), Word(address), refresh ?? C(0),
                Byte(data), C(holdData ? 1u : 0u));
        private void Read(Dynarec.Value address, CpuZ80Flow flow)
        {
            Store(Z80BusCompilationConstants.Word.Flow, (uint)flow);
            Cycle(Z80BusCycle.MemoryRead, address, C(0));
        }
        private void Write(Dynarec.Value address, Dynarec.Value data,
            CpuZ80Flow flow = CpuZ80Flow.WriteMemory, bool holdData = false)
        {
            Store(Z80BusCompilationConstants.Word.Flow, (uint)flow);
            Cycle(Z80BusCycle.MemoryWrite, address, data, holdData);
        }
        private void Operand(CpuZ80Flow flow)
        {
            Dynarec.Value address = Load(Z80BusCompilationConstants.Word.PC);
            Store(Z80BusCompilationConstants.Word.PC, Word(Add(address, C(1))));
            Read(address, flow);
        }
        private void ImmediateWord(CpuZ80Operation operation)
        {
            Store(Z80BusCompilationConstants.Word.Operation, (uint)operation);
            Operand(CpuZ80Flow.ImmediateLow);
        }
        private void Indexed(CpuZ80Operation operation)
        {
            Store(Z80BusCompilationConstants.Word.Operation, (uint)operation);
            Operand(CpuZ80Flow.IndexDisplacement);
        }
        private void PairOperation(CpuZ80Operation operation, int clocks)
        {
            Store(Z80BusCompilationConstants.Word.Operation, (uint)operation);
            Store(Z80BusCompilationConstants.Word.PairCode, (uint)((_opcode >> 4) & 3));
            Internal(clocks, CpuZ80Flow.InternalOperation);
        }
        private void Push(CpuZ80Operation operation, Dynarec.Value value)
        {
            Store(Z80BusCompilationConstants.Word.Operation, (uint)operation);
            Store(Z80BusCompilationConstants.Word.TemporaryWord, Word(value));
            Internal(1, CpuZ80Flow.InternalPush);
        }
        private void Pop(CpuZ80Operation operation)
        {
            Store(Z80BusCompilationConstants.Word.Operation, (uint)operation);
            Read(Load(Z80BusCompilationConstants.Word.SP), CpuZ80Flow.PopLow);
        }
        private void LatchNext(Dynarec.Value address) => Store(Z80BusCompilationConstants.Word.WZ, Word(Add(address, C(1))));
        private void LatchByteStore(Dynarec.Value address)
            => Store(Z80BusCompilationConstants.Word.WZ, Or(Shl(Accumulator, Z80BusCompilationConstants.ByteBits), Byte(Add(address, C(1)))));
        private void Control(Z80BusCompilationConstants.ControlAction action, bool value)
            => Call(Z80BusCompilationConstants.Helper.Control, C((uint)action), C(value ? 1u : 0u));
        private void Interrupt(Z80BusCompilationConstants.InterruptAction action, uint value = 0)
            => Call(Z80BusCompilationConstants.Helper.InterruptControl, C((uint)action), C(value));
        private void Arithmetic(Dynarec.Value operand)
        {
            int kind = (_opcode >> 3) & 7;
            if (kind is >= 4 and <= 6)
                Apply(Z80CompilationArithmetic.Logic8(_b, FlagsAccess, Accumulator, operand, kind));
            else
                Apply(Z80CompilationArithmetic.AddSubtract8(_b, FlagsAccess, Accumulator, operand,
                    kind is 1 or 3 ? Flags : C(0), kind is 2 or 3 or 7, kind == 7), kind != 7);
        }
    }
}
