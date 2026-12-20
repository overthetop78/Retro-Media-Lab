using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly Dynarec.Key _key;
            private readonly Dynarec.Builder _b;
            private Dynarec.Exit _exit = Dynarec.Exit.CodeChanged;

            internal InstructionEmitter(Dynarec.Key key)
            {
                _key = key;
                _b = new Dynarec.Builder(key, Cpu80186JitConstants.StateBytes, false);
            }

            private Dynarec.Value Const(uint value) => _b.Constant(value);
            private Dynarec.Value Load(Cpu80186JitConstants.Word slot) => _b.LoadState(Cpu80186JitConstants.Offset(slot), Dynarec.IrType.I32);
            private void Store(Cpu80186JitConstants.Word slot, Dynarec.Value value) => _b.StoreState(Cpu80186JitConstants.Offset(slot), value);
            private Dynarec.Value Binary(Dynarec.IrOp op, Dynarec.Value a, Dynarec.Value b)
                => _b.Binary(op, a, b, Dynarec.IrType.I32);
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
            private Dynarec.Value Byte(Dynarec.Value value) => And(value, Cpu80186JitConstants.ByteMask);
            private Dynarec.Value Word(Dynarec.Value value) => And(value, Cpu80186JitConstants.WordMask);
            private Dynarec.Value SignedByte(Dynarec.Value value)
                => Binary(Dynarec.IrOp.ShiftArithmetic, ShiftLeft(Byte(value), Cpu80186JitConstants.StateBits - Cpu80186JitConstants.ByteBits),
                    Const(Cpu80186JitConstants.StateBits - Cpu80186JitConstants.ByteBits));
            private Dynarec.Value SignedWord(Dynarec.Value value)
                => Binary(Dynarec.IrOp.ShiftArithmetic, ShiftLeft(Word(value), Cpu80186JitConstants.StateBits - Cpu80186JitConstants.WordBits),
                    Const(Cpu80186JitConstants.StateBits - Cpu80186JitConstants.WordBits));
            private void Call(int helper, ReadOnlySpan<Dynarec.Value> arguments)
                => _b.Call(helper, null, arguments);
            private Dynarec.Value CallValue(int helper, ReadOnlySpan<Dynarec.Value> arguments)
                => _b.Call(helper, Dynarec.IrType.I32, arguments);
            private static Cpu80186JitConstants.Word RegisterSlot(int index) => (Cpu80186JitConstants.Word)((int)Cpu80186JitConstants.Word.Ax + index);
            private static Cpu80186JitConstants.Word SegmentSlot(int index) => (Cpu80186JitConstants.Word)((int)Cpu80186JitConstants.Word.Es + index);
            private Dynarec.Value Register(int index) => Load(RegisterSlot(index));
            private void Register(int index, Dynarec.Value value) => Store(RegisterSlot(index), Word(value));
            private Dynarec.Value Segment(int index) => Load(SegmentSlot(index));
            private void Segment(int index, Dynarec.Value value) => Store(SegmentSlot(index), Word(value));
            private Dynarec.Value ByteRegister(int index)
                => index < Cpu80186Constants.HighAccumulatorByte ? Byte(Register(index))
                    : ShiftRight(Register(index - Cpu80186Constants.HighAccumulatorByte), Cpu80186JitConstants.ByteBits);
            private void ByteRegister(int index, Dynarec.Value value)
            {
                if (index < Cpu80186Constants.HighAccumulatorByte)
                    Register(index, Or(And(Register(index), Cpu80186JitConstants.WordMask & ~Cpu80186JitConstants.ByteMask), Byte(value)));
                else
                {
                    int target = index - Cpu80186Constants.HighAccumulatorByte;
                    Register(target, Or(Byte(Register(target)), ShiftLeft(Byte(value), Cpu80186JitConstants.ByteBits)));
                }
            }
            private Dynarec.Value ReadRegister(int index, bool word) => word ? Register(index) : ByteRegister(index);
            private void WriteRegister(int index, Dynarec.Value value, bool word)
            {
                if (word) Register(index, value);
                else ByteRegister(index, value);
            }
            private Dynarec.Value Fetch() => Byte(CallValue(Cpu80186JitConstants.FetchHelper, []));
            private Dynarec.Value FetchWord()
            {
                Dynarec.Value low = Fetch();
                Dynarec.Value high = Fetch();
                return Or(low, ShiftLeft(high, Cpu80186JitConstants.ByteBits));
            }
            private Dynarec.Value MemoryRead(Dynarec.Value physical, bool word)
                => CallValue(word ? Cpu80186JitConstants.ReadWordHelper : Cpu80186JitConstants.ReadByteHelper,
                    [And(physical, Cpu80186Constants.AddressMask)]);
            private void MemoryWrite(Dynarec.Value physical, Dynarec.Value value, bool word)
                => Call(word ? Cpu80186JitConstants.WriteWordHelper : Cpu80186JitConstants.WriteByteHelper,
                    [And(physical, Cpu80186Constants.AddressMask), word ? Word(value) : Byte(value)]);
            private Dynarec.Value IoRead(Dynarec.Value port, bool word)
                => CallValue(word ? Cpu80186JitConstants.InputWordHelper : Cpu80186JitConstants.InputByteHelper, [Word(port)]);
            private void IoWrite(Dynarec.Value port, Dynarec.Value value, bool word)
                => Call(word ? Cpu80186JitConstants.OutputWordHelper : Cpu80186JitConstants.OutputByteHelper,
                    [Word(port), word ? Word(value) : Byte(value)]);
            private Dynarec.Value Apply(Cpu80186Ir.Result result)
            {
                Store(Cpu80186JitConstants.Word.Flags, result.Flags);
                return result.Value;
            }
            private Dynarec.Value Alu(int operation, Dynarec.Value left, Dynarec.Value right, bool word)
                => Apply(Cpu80186Ir.Alu(_b, operation, left, right, Load(Cpu80186JitConstants.Word.Flags), word));
            private Dynarec.Value Increment(Dynarec.Value value, bool decrement, bool word)
                => Apply(Cpu80186Ir.Increment(_b, value, Load(Cpu80186JitConstants.Word.Flags), decrement, word));
            private Dynarec.Value Has(ushort flag) => Cpu80186Ir.Has(_b, Load(Cpu80186JitConstants.Word.Flags), flag);
            private void Flag(ushort flag, Dynarec.Value active)
                => Store(Cpu80186JitConstants.Word.Flags, Cpu80186Ir.Flag(_b, Load(Cpu80186JitConstants.Word.Flags), flag, active));
            private void Next(Cpu80186JitConstants.Stage stage) => Store(Cpu80186JitConstants.Word.Continuation, Const((uint)stage));

            private Dynarec.Destination Destination()
            {
                Dynarec.Value stage = Load(Cpu80186JitConstants.Word.Continuation);
                Dynarec.Value opcode = _b.Choose(Binary(Dynarec.IrOp.LessUnsigned, stage, Const((uint)Cpu80186JitConstants.Stage.Execute)),
                    Const(0), ShiftLeft(Load(Cpu80186JitConstants.Word.Opcode), Cpu80186JitConstants.OpcodeKeyShift));
                Dynarec.Value withModRm = Or(Equal(stage, Const((uint)Cpu80186JitConstants.Stage.ModRm)), Equal(stage, Const((uint)Cpu80186JitConstants.Stage.Shift)));
                Dynarec.Value withCount = Or(Equal(stage, Const((uint)Cpu80186JitConstants.Stage.Shift)),
                    Or(Equal(stage, Const((uint)Cpu80186JitConstants.Stage.Enter)), Equal(stage, Const((uint)Cpu80186JitConstants.Stage.Radix))));
                Dynarec.Value mode = Or(Or(stage, opcode), Or(
                    _b.Choose(withModRm, ShiftLeft(Load(Cpu80186JitConstants.Word.ModRm), Cpu80186JitConstants.ModRmKeyShift), Const(0)),
                    _b.Choose(withCount, ShiftLeft(Load(Cpu80186JitConstants.Word.AcquiredCount), Cpu80186JitConstants.CountKeyShift), Const(0))));
                return new(_b.Unary(Dynarec.IrOp.ZeroExtend, Load(Cpu80186JitConstants.Word.Ip), Dynarec.IrType.I64),
                    _b.Unary(Dynarec.IrOp.ZeroExtend, mode, Dynarec.IrType.I64),
                    _b.Unary(Dynarec.IrOp.ZeroExtend, Segment(Cpu80186Constants.Cs), Dynarec.IrType.I64));
            }

            private void RaiseIf(Dynarec.Value condition, uint vector, bool fault, int instructionCycles)
                => RaiseIf(condition, Const(vector), fault, instructionCycles);

            private void RaiseIf(Dynarec.Value condition, Dynarec.Value vector, bool fault, int instructionCycles)
            {
                Store(Cpu80186JitConstants.Word.ExceptionVector, vector);
                Store(Cpu80186JitConstants.Word.ExceptionFault, Const(fault ? 1u : 0u));
                Store(Cpu80186JitConstants.Word.ExceptionEntered, Const(0));
                Store(Cpu80186JitConstants.Word.InstructionCycles, Const(checked((uint)instructionCycles)));
                Store(Cpu80186JitConstants.Word.Continuation, _b.Choose(condition, Const((uint)Cpu80186JitConstants.Stage.Exception), Load(Cpu80186JitConstants.Word.Continuation)));
                _b.Guard(condition, Destination(), Dynarec.Exit.CodeChanged, 0);
            }

            private void TransferIf(Dynarec.Value condition, Dynarec.Value offset, int takenCycles)
            {
                Store(Cpu80186JitConstants.Word.TransferIp, Word(offset));
                Store(Cpu80186JitConstants.Word.InstructionCycles, Const(checked((uint)takenCycles)));
                Store(Cpu80186JitConstants.Word.Continuation, _b.Choose(condition, Const((uint)Cpu80186JitConstants.Stage.Transfer), Load(Cpu80186JitConstants.Word.Continuation)));
                _b.Guard(condition, Destination(), Dynarec.Exit.CodeChanged, 0);
            }

            private void FinishIf(Dynarec.Value condition, int cycles)
            {
                Store(Cpu80186JitConstants.Word.InstructionCycles, Const(checked((uint)cycles)));
                Store(Cpu80186JitConstants.Word.Continuation, _b.Choose(condition, Const((uint)Cpu80186JitConstants.Stage.Complete), Load(Cpu80186JitConstants.Word.Continuation)));
                _b.Guard(condition, Destination(), Dynarec.Exit.CodeChanged, 0);
            }

            private void Finish(Dynarec.Value cycles)
            {
                Call(Cpu80186JitConstants.FinishHelper, [cycles]);
                _exit = Dynarec.Exit.Stopped;
            }
            private void Finish(int cycles) => Finish(Const(checked((uint)cycles)));
            private void TransferControl(Dynarec.Value offset, Dynarec.Value? segment = null)
            {
                if (segment is Dynarec.Value selector) Segment(Cpu80186Constants.Cs, selector);
                Store(Cpu80186JitConstants.Word.Ip, Word(offset));
                Call(Cpu80186JitConstants.FlushHelper, []);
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
