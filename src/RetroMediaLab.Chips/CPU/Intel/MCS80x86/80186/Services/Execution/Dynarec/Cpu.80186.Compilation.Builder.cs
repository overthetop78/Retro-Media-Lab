using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186CompilationConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly Dynarec.TranslationLocation _key;
            private readonly Dynarec.RegionBuilder _b;
            private readonly int _entry;
            private Dynarec.ExitReason _exit = Dynarec.ExitReason.None;
            private static readonly Dynarec.StateField[] Fields = CreateFields();
            private static Dynarec.StateField[] CreateFields()
            {
                var fields = new List<Dynarec.StateField>();
                for (int offset = 0; offset < Cpu80186CompilationConstants.StateBytes; offset += sizeof(uint))
                {
                    bool wide = offset == Cpu80186CompilationConstants.ModeOffset || offset == Cpu80186CompilationConstants.VariantOffset;
                    fields.Add(new(fields.Count, offset, wide ? Dynarec.DataType.I64 : Dynarec.DataType.I32));
                    if (wide) offset += sizeof(uint);
                }
                return fields.ToArray();
            }
            private static int Field(int offset)
            {
                for (int field = 0; field < Fields.Length; field++)
                    if (Fields[field].Offset == offset) return field;
                throw new InvalidOperationException(Cpu80186CompilationConstants.StateError);
            }

            internal InstructionEmitter(Dynarec.TranslationLocation key)
            {
                _key = key;
                _b = new(new(new Guid(Cpu80186CompilationConstants.FrontendId), Cpu80186CompilationConstants.FrontendRevision,
                    Cpu80186CompilationConstants.StateRevision, Cpu80186CompilationConstants.HelperRevision),
                    key, Cpu80186CompilationConstants.StateBytes, Fields);
                _entry = _b.CreateBlock();
                _b.SelectBlock(_entry);
                _b.Effect(Dynarec.IrOp.BudgetGuard, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                    immediate: Cpu80186CompilationConstants.ContinuationBudget, auxiliary: _b.AddExit(key, [], false));
            }

            private Dynarec.Value Const(uint value) => _b.Constant(Dynarec.DataType.I32, value);
            private Dynarec.Value Load(Cpu80186CompilationConstants.Word slot)
                => _b.Emit(Dynarec.IrOp.LoadState, Dynarec.DataType.I32, auxiliary: Field(Cpu80186CompilationConstants.Offset(slot)));
            private void Store(Cpu80186CompilationConstants.Word slot, Dynarec.Value value)
                => _b.Effect(Dynarec.IrOp.StoreState, value, Dynarec.Value.None, Dynarec.Value.None,
                    auxiliary: Field(Cpu80186CompilationConstants.Offset(slot)));
            private Dynarec.Value Binary(Dynarec.IrOp op, Dynarec.Value a, Dynarec.Value b)
                => _b.Emit(op, Dynarec.DataType.I32, a, b);
            private Dynarec.Value Unary(Dynarec.IrOp operation, Dynarec.Value value, Dynarec.DataType type)
                => _b.Emit(operation, type, value);
            private Dynarec.Value Choose(Dynarec.Value condition, Dynarec.Value taken, Dynarec.Value other)
                => _b.Emit(Dynarec.IrOp.Select, taken.Type, condition, taken, other);
            private Dynarec.Value Add(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Add, a, b);
            private Dynarec.Value Sub(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Subtract, a, b);
            private Dynarec.Value And(Dynarec.Value a, uint mask) => Binary(Dynarec.IrOp.And, a, Const(mask));
            private Dynarec.Value Or(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Or, a, b);
            private Dynarec.Value Xor(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Xor, a, b);
            private Dynarec.Value Equal(Dynarec.Value a, Dynarec.Value b) => Binary(Dynarec.IrOp.Equal, a, b);
            private Dynarec.Value NonZero(Dynarec.Value value) => Binary(Dynarec.IrOp.LessUnsigned, Const(0), value);
            private Dynarec.Value NotBool(Dynarec.Value value) => Xor(value, Const(1));
            private Dynarec.Value ShiftLeft(Dynarec.Value value, int bits)
                => Binary(Dynarec.IrOp.ShiftLeft, value, Const(checked((uint)bits)));
            private Dynarec.Value ShiftRight(Dynarec.Value value, int bits)
                => Binary(Dynarec.IrOp.ShiftRight, value, Const(checked((uint)bits)));
            private Dynarec.Value Byte(Dynarec.Value value) => And(value, Cpu80186CompilationConstants.ByteMask);
            private Dynarec.Value Word(Dynarec.Value value) => And(value, Cpu80186CompilationConstants.WordMask);
            private Dynarec.Value SignedByte(Dynarec.Value value)
                => Binary(Dynarec.IrOp.ShiftArithmetic, ShiftLeft(Byte(value), Cpu80186CompilationConstants.StateBits - Cpu80186CompilationConstants.ByteBits),
                    Const(Cpu80186CompilationConstants.StateBits - Cpu80186CompilationConstants.ByteBits));
            private Dynarec.Value SignedWord(Dynarec.Value value)
                => Binary(Dynarec.IrOp.ShiftArithmetic, ShiftLeft(Word(value), Cpu80186CompilationConstants.StateBits - Cpu80186CompilationConstants.WordBits),
                    Const(Cpu80186CompilationConstants.StateBits - Cpu80186CompilationConstants.WordBits));
            private Dynarec.Value CallService(int helper, Dynarec.DataType? type, ReadOnlySpan<Dynarec.Value> arguments)
            {
                Dynarec.Value value = _b.Call(helper, arguments, type, _b.AddExit(_key, [], false), out int site);
                _b.SetCallSuccessExit(site, _b.AddExit(_key, [], true));
                return value;
            }
            private void Call(int helper, ReadOnlySpan<Dynarec.Value> arguments) => CallService(helper, null, arguments);
            private Dynarec.Value CallValue(int helper, ReadOnlySpan<Dynarec.Value> arguments)
                => CallService(helper, Dynarec.DataType.I32, arguments);
            private static Cpu80186CompilationConstants.Word RegisterSlot(int index) => (Cpu80186CompilationConstants.Word)((int)Cpu80186CompilationConstants.Word.Ax + index);
            private static Cpu80186CompilationConstants.Word SegmentSlot(int index) => (Cpu80186CompilationConstants.Word)((int)Cpu80186CompilationConstants.Word.Es + index);
            private Dynarec.Value Register(int index) => Load(RegisterSlot(index));
            private void Register(int index, Dynarec.Value value) => Store(RegisterSlot(index), Word(value));
            private Dynarec.Value Segment(int index) => Load(SegmentSlot(index));
            private void Segment(int index, Dynarec.Value value) => Store(SegmentSlot(index), Word(value));
            private Dynarec.Value ByteRegister(int index)
                => index < Cpu80186Constants.HighAccumulatorByte ? Byte(Register(index))
                    : ShiftRight(Register(index - Cpu80186Constants.HighAccumulatorByte), Cpu80186CompilationConstants.ByteBits);
            private void ByteRegister(int index, Dynarec.Value value)
            {
                if (index < Cpu80186Constants.HighAccumulatorByte)
                    Register(index, Or(And(Register(index), Cpu80186CompilationConstants.WordMask & ~Cpu80186CompilationConstants.ByteMask), Byte(value)));
                else
                {
                    int target = index - Cpu80186Constants.HighAccumulatorByte;
                    Register(target, Or(Byte(Register(target)), ShiftLeft(Byte(value), Cpu80186CompilationConstants.ByteBits)));
                }
            }
            private Dynarec.Value ReadRegister(int index, bool word) => word ? Register(index) : ByteRegister(index);
            private void WriteRegister(int index, Dynarec.Value value, bool word)
            {
                if (word) Register(index, value);
                else ByteRegister(index, value);
            }
            private Dynarec.Value Fetch() => Byte(CallValue(Cpu80186CompilationConstants.FetchHelper, []));
            private Dynarec.Value FetchWord()
            {
                Dynarec.Value low = Fetch();
                Dynarec.Value high = Fetch();
                return Or(low, ShiftLeft(high, Cpu80186CompilationConstants.ByteBits));
            }
            private Dynarec.Value MemoryRead(Dynarec.Value physical, bool word)
                => CallValue(word ? Cpu80186CompilationConstants.ReadWordHelper : Cpu80186CompilationConstants.ReadByteHelper,
                    [And(physical, Cpu80186Constants.AddressMask)]);
            private void MemoryWrite(Dynarec.Value physical, Dynarec.Value value, bool word)
                => Call(word ? Cpu80186CompilationConstants.WriteWordHelper : Cpu80186CompilationConstants.WriteByteHelper,
                    [And(physical, Cpu80186Constants.AddressMask), word ? Word(value) : Byte(value)]);
            private Dynarec.Value IoRead(Dynarec.Value port, bool word)
                => CallValue(word ? Cpu80186CompilationConstants.InputWordHelper : Cpu80186CompilationConstants.InputByteHelper, [Word(port)]);
            private void IoWrite(Dynarec.Value port, Dynarec.Value value, bool word)
                => Call(word ? Cpu80186CompilationConstants.OutputWordHelper : Cpu80186CompilationConstants.OutputByteHelper,
                    [Word(port), word ? Word(value) : Byte(value)]);
            private Dynarec.Value Apply(Cpu80186CompilationArithmetic.Result result)
            {
                Store(Cpu80186CompilationConstants.Word.Flags, result.Flags);
                return result.Value;
            }
            private Dynarec.Value Alu(int operation, Dynarec.Value left, Dynarec.Value right, bool word)
                => Apply(Cpu80186CompilationArithmetic.Alu(_b, operation, left, right, Load(Cpu80186CompilationConstants.Word.Flags), word));
            private Dynarec.Value Increment(Dynarec.Value value, bool decrement, bool word)
                => Apply(Cpu80186CompilationArithmetic.Increment(_b, value, Load(Cpu80186CompilationConstants.Word.Flags), decrement, word));
            private Dynarec.Value Has(ushort flag) => Cpu80186CompilationArithmetic.Has(_b, Load(Cpu80186CompilationConstants.Word.Flags), flag);
            private void Flag(ushort flag, Dynarec.Value active)
                => Store(Cpu80186CompilationConstants.Word.Flags, Cpu80186CompilationArithmetic.Flag(_b, Load(Cpu80186CompilationConstants.Word.Flags), flag, active));
            private void Next(Cpu80186CompilationConstants.Stage stage) => Store(Cpu80186CompilationConstants.Word.Continuation, Const((uint)stage));

            private int Destination()
            {
                Dynarec.Value stage = Load(Cpu80186CompilationConstants.Word.Continuation);
                Dynarec.Value opcode = Choose(Binary(Dynarec.IrOp.LessUnsigned, stage, Const((uint)Cpu80186CompilationConstants.Stage.Execute)),
                    Const(0), ShiftLeft(Load(Cpu80186CompilationConstants.Word.Opcode), Cpu80186CompilationConstants.OpcodeKeyShift));
                Dynarec.Value withModRm = Or(Equal(stage, Const((uint)Cpu80186CompilationConstants.Stage.ModRm)), Equal(stage, Const((uint)Cpu80186CompilationConstants.Stage.Shift)));
                Dynarec.Value withCount = Or(Equal(stage, Const((uint)Cpu80186CompilationConstants.Stage.Shift)),
                    Or(Equal(stage, Const((uint)Cpu80186CompilationConstants.Stage.Enter)), Equal(stage, Const((uint)Cpu80186CompilationConstants.Stage.Radix))));
                Dynarec.Value mode = Or(Or(stage, opcode), Or(
                    Choose(withModRm, ShiftLeft(Load(Cpu80186CompilationConstants.Word.ModRm), Cpu80186CompilationConstants.ModRmKeyShift), Const(0)),
                    Choose(withCount, ShiftLeft(Load(Cpu80186CompilationConstants.Word.AcquiredCount), Cpu80186CompilationConstants.CountKeyShift), Const(0))));
                return _b.AddExit(new(0, 0, 0, 0), [], true,
                [
                    new(Dynarec.LocationField.Pc, Unary(Dynarec.IrOp.ZeroExtend, Load(Cpu80186CompilationConstants.Word.Ip), Dynarec.DataType.I64)),
                    new(Dynarec.LocationField.Mode, Unary(Dynarec.IrOp.ZeroExtend, mode, Dynarec.DataType.I64)),
                    new(Dynarec.LocationField.Variant, Unary(Dynarec.IrOp.ZeroExtend, Segment(Cpu80186Constants.Cs), Dynarec.DataType.I64))
                ]);
            }


            private void ChargeContinuation() => _b.Effect(Dynarec.IrOp.ChargeCycles,
                Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                immediate: Cpu80186CompilationConstants.ContinuationBudget);
            private void Guard(Dynarec.Value condition, int snapshot, Dynarec.ExitReason reason, uint clockOffset = 0)
            {
                int leave = _b.CreateBlock(), next = _b.CreateBlock();
                _b.Branch(condition, leave, next);
                _b.SelectBlock(leave);
                ChargeContinuation();
                _b.Exit(reason, snapshot);
                _b.SelectBlock(next);
            }

            private void RaiseIf(Dynarec.Value condition, uint vector, bool fault, int instructionCycles)
                => RaiseIf(condition, Const(vector), fault, instructionCycles);

            private void RaiseIf(Dynarec.Value condition, Dynarec.Value vector, bool fault, int instructionCycles)
            {
                Store(Cpu80186CompilationConstants.Word.ExceptionVector, vector);
                Store(Cpu80186CompilationConstants.Word.ExceptionFault, Const(fault ? 1u : 0u));
                Store(Cpu80186CompilationConstants.Word.ExceptionEntered, Const(0));
                Store(Cpu80186CompilationConstants.Word.InstructionCycles, Const(checked((uint)instructionCycles)));
                Store(Cpu80186CompilationConstants.Word.Continuation, Choose(condition, Const((uint)Cpu80186CompilationConstants.Stage.Exception), Load(Cpu80186CompilationConstants.Word.Continuation)));
                Guard(condition, Destination(), Dynarec.ExitReason.None, 0);
            }

            private void TransferIf(Dynarec.Value condition, Dynarec.Value offset, int takenCycles)
            {
                Store(Cpu80186CompilationConstants.Word.TransferIp, Word(offset));
                Store(Cpu80186CompilationConstants.Word.InstructionCycles, Const(checked((uint)takenCycles)));
                Store(Cpu80186CompilationConstants.Word.Continuation, Choose(condition, Const((uint)Cpu80186CompilationConstants.Stage.Transfer), Load(Cpu80186CompilationConstants.Word.Continuation)));
                Guard(condition, Destination(), Dynarec.ExitReason.None, 0);
            }

            private void FinishIf(Dynarec.Value condition, int cycles)
            {
                Store(Cpu80186CompilationConstants.Word.InstructionCycles, Const(checked((uint)cycles)));
                Store(Cpu80186CompilationConstants.Word.Continuation, Choose(condition, Const((uint)Cpu80186CompilationConstants.Stage.Complete), Load(Cpu80186CompilationConstants.Word.Continuation)));
                Guard(condition, Destination(), Dynarec.ExitReason.None, 0);
            }

            private void Finish(Dynarec.Value cycles)
            {
                Call(Cpu80186CompilationConstants.FinishHelper, [cycles]);
                _exit = Dynarec.ExitReason.Stop;
            }
            private void Finish(int cycles) => Finish(Const(checked((uint)cycles)));
            private void TransferControl(Dynarec.Value offset, Dynarec.Value? segment = null)
            {
                if (segment is Dynarec.Value selector) Segment(Cpu80186Constants.Cs, selector);
                Store(Cpu80186CompilationConstants.Word.Ip, Word(offset));
                Call(Cpu80186CompilationConstants.FlushHelper, []);
            }
            private void Push(Dynarec.Value value)
            {
                Register(Cpu80186Constants.Sp, Sub(Register(Cpu80186Constants.Sp), Const(Cpu80186Constants.StackWordBytes)));
                MemoryWrite(Physical(Segment(Cpu80186Constants.Ss), Register(Cpu80186Constants.Sp)), value, true);
            }
            private void PushRegister(int register)
                => Push(register == Cpu80186Constants.Sp ? Word(Sub(Register(Cpu80186Constants.Sp), Const(Cpu80186Constants.StackWordBytes))) : Register(register));
            private Dynarec.Value Pop()
            {
                Dynarec.Value value = MemoryRead(Physical(Segment(Cpu80186Constants.Ss), Register(Cpu80186Constants.Sp)), true);
                Register(Cpu80186Constants.Sp, Add(Register(Cpu80186Constants.Sp), Const(Cpu80186Constants.StackWordBytes)));
                return value;
            }
        }
    }
}
