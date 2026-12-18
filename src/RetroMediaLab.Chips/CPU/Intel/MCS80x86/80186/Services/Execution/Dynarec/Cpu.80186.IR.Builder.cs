using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly J.Key _key;
            private readonly J.Builder _b;
            private J.Exit _exit = J.Exit.CodeChanged;

            internal InstructionEmitter(J.Key key)
            {
                _key = key;
                _b = new J.Builder(key, N.StateBytes, false);
            }

            private J.Value Const(uint value) => _b.Constant(value);
            private J.Value Load(N.Word slot) => _b.LoadState(N.Offset(slot), J.IrType.I32);
            private void Store(N.Word slot, J.Value value) => _b.StoreState(N.Offset(slot), value);
            private J.Value Binary(J.IrOp op, J.Value a, J.Value b)
                => _b.Binary(op, a, b, J.IrType.I32);
            private J.Value Add(J.Value a, J.Value b) => Binary(J.IrOp.Add, a, b);
            private J.Value Sub(J.Value a, J.Value b) => Binary(J.IrOp.Subtract, a, b);
            private J.Value And(J.Value a, uint mask) => Binary(J.IrOp.And, a, Const(mask));
            private J.Value Or(J.Value a, J.Value b) => Binary(J.IrOp.Or, a, b);
            private J.Value Xor(J.Value a, J.Value b) => Binary(J.IrOp.Xor, a, b);
            private J.Value Equal(J.Value a, J.Value b) => Binary(J.IrOp.Equal, a, b);
            private J.Value NonZero(J.Value value) => Binary(J.IrOp.LessUnsigned, Const(0), value);
            private J.Value NotBool(J.Value value) => Xor(value, Const(1));
            private J.Value ShiftLeft(J.Value value, int bits)
                => Binary(J.IrOp.ShiftLeft, value, Const(checked((uint)bits)));
            private J.Value ShiftRight(J.Value value, int bits)
                => Binary(J.IrOp.ShiftRight, value, Const(checked((uint)bits)));
            private J.Value Byte(J.Value value) => And(value, N.ByteMask);
            private J.Value Word(J.Value value) => And(value, N.WordMask);
            private J.Value SignedByte(J.Value value)
                => Binary(J.IrOp.ShiftArithmetic, ShiftLeft(Byte(value), N.StateBits - N.ByteBits),
                    Const(N.StateBits - N.ByteBits));
            private J.Value SignedWord(J.Value value)
                => Binary(J.IrOp.ShiftArithmetic, ShiftLeft(Word(value), N.StateBits - N.WordBits),
                    Const(N.StateBits - N.WordBits));
            private void Call(int helper, ReadOnlySpan<J.Value> arguments)
                => _b.Call(helper, null, arguments);
            private J.Value CallValue(int helper, ReadOnlySpan<J.Value> arguments)
                => _b.Call(helper, J.IrType.I32, arguments);
            private static N.Word RegisterSlot(int index) => (N.Word)((int)N.Word.Ax + index);
            private static N.Word SegmentSlot(int index) => (N.Word)((int)N.Word.Es + index);
            private J.Value Register(int index) => Load(RegisterSlot(index));
            private void Register(int index, J.Value value) => Store(RegisterSlot(index), Word(value));
            private J.Value Segment(int index) => Load(SegmentSlot(index));
            private void Segment(int index, J.Value value) => Store(SegmentSlot(index), Word(value));
            private J.Value ByteRegister(int index)
                => index < C.HighAccumulatorByte ? Byte(Register(index))
                    : ShiftRight(Register(index - C.HighAccumulatorByte), N.ByteBits);
            private void ByteRegister(int index, J.Value value)
            {
                if (index < C.HighAccumulatorByte)
                    Register(index, Or(And(Register(index), N.WordMask & ~N.ByteMask), Byte(value)));
                else
                {
                    int target = index - C.HighAccumulatorByte;
                    Register(target, Or(Byte(Register(target)), ShiftLeft(Byte(value), N.ByteBits)));
                }
            }
            private J.Value ReadRegister(int index, bool word) => word ? Register(index) : ByteRegister(index);
            private void WriteRegister(int index, J.Value value, bool word)
            {
                if (word) Register(index, value);
                else ByteRegister(index, value);
            }
            private J.Value Fetch() => Byte(CallValue(N.FetchHelper, []));
            private J.Value FetchWord()
            {
                J.Value low = Fetch();
                J.Value high = Fetch();
                return Or(low, ShiftLeft(high, N.ByteBits));
            }
            private J.Value MemoryRead(J.Value physical, bool word)
                => CallValue(word ? N.ReadWordHelper : N.ReadByteHelper,
                    [And(physical, C.AddressMask)]);
            private void MemoryWrite(J.Value physical, J.Value value, bool word)
                => Call(word ? N.WriteWordHelper : N.WriteByteHelper,
                    [And(physical, C.AddressMask), word ? Word(value) : Byte(value)]);
            private J.Value IoRead(J.Value port, bool word)
                => CallValue(word ? N.InputWordHelper : N.InputByteHelper, [Word(port)]);
            private void IoWrite(J.Value port, J.Value value, bool word)
                => Call(word ? N.OutputWordHelper : N.OutputByteHelper,
                    [Word(port), word ? Word(value) : Byte(value)]);
            private J.Value Apply(Cpu80186Ir.Result result)
            {
                Store(N.Word.Flags, result.Flags);
                return result.Value;
            }
            private J.Value Alu(int operation, J.Value left, J.Value right, bool word)
                => Apply(Cpu80186Ir.Alu(_b, operation, left, right, Load(N.Word.Flags), word));
            private J.Value Increment(J.Value value, bool decrement, bool word)
                => Apply(Cpu80186Ir.Increment(_b, value, Load(N.Word.Flags), decrement, word));
            private J.Value Has(ushort flag) => Cpu80186Ir.Has(_b, Load(N.Word.Flags), flag);
            private void Flag(ushort flag, J.Value active)
                => Store(N.Word.Flags, Cpu80186Ir.Flag(_b, Load(N.Word.Flags), flag, active));
            private void Next(N.Stage stage) => Store(N.Word.Continuation, Const((uint)stage));

            private J.Destination Destination()
            {
                J.Value stage = Load(N.Word.Continuation);
                J.Value opcode = _b.Choose(Binary(J.IrOp.LessUnsigned, stage, Const((uint)N.Stage.Execute)),
                    Const(0), ShiftLeft(Load(N.Word.Opcode), N.OpcodeKeyShift));
                J.Value withModRm = Or(Equal(stage, Const((uint)N.Stage.ModRm)), Equal(stage, Const((uint)N.Stage.Shift)));
                J.Value withCount = Or(Equal(stage, Const((uint)N.Stage.Shift)),
                    Or(Equal(stage, Const((uint)N.Stage.Enter)), Equal(stage, Const((uint)N.Stage.Radix))));
                J.Value mode = Or(Or(stage, opcode), Or(
                    _b.Choose(withModRm, ShiftLeft(Load(N.Word.ModRm), N.ModRmKeyShift), Const(0)),
                    _b.Choose(withCount, ShiftLeft(Load(N.Word.AcquiredCount), N.CountKeyShift), Const(0))));
                return new(_b.Unary(J.IrOp.ZeroExtend, Load(N.Word.Ip), J.IrType.I64),
                    _b.Unary(J.IrOp.ZeroExtend, mode, J.IrType.I64),
                    _b.Unary(J.IrOp.ZeroExtend, Segment(C.Cs), J.IrType.I64));
            }

            private void RaiseIf(J.Value condition, uint vector, bool fault, int instructionCycles)
                => RaiseIf(condition, Const(vector), fault, instructionCycles);

            private void RaiseIf(J.Value condition, J.Value vector, bool fault, int instructionCycles)
            {
                Store(N.Word.ExceptionVector, vector);
                Store(N.Word.ExceptionFault, Const(fault ? 1u : 0u));
                Store(N.Word.ExceptionEntered, Const(0));
                Store(N.Word.InstructionCycles, Const(checked((uint)instructionCycles)));
                Store(N.Word.Continuation, _b.Choose(condition, Const((uint)N.Stage.Exception), Load(N.Word.Continuation)));
                _b.Guard(condition, Destination(), J.Exit.CodeChanged, 0);
            }

            private void TransferIf(J.Value condition, J.Value offset, int takenCycles)
            {
                Store(N.Word.TransferIp, Word(offset));
                Store(N.Word.InstructionCycles, Const(checked((uint)takenCycles)));
                Store(N.Word.Continuation, _b.Choose(condition, Const((uint)N.Stage.Transfer), Load(N.Word.Continuation)));
                _b.Guard(condition, Destination(), J.Exit.CodeChanged, 0);
            }

            private void FinishIf(J.Value condition, int cycles)
            {
                Store(N.Word.InstructionCycles, Const(checked((uint)cycles)));
                Store(N.Word.Continuation, _b.Choose(condition, Const((uint)N.Stage.Complete), Load(N.Word.Continuation)));
                _b.Guard(condition, Destination(), J.Exit.CodeChanged, 0);
            }

            private void Finish(J.Value cycles)
            {
                Call(N.FinishHelper, [cycles]);
                _exit = J.Exit.Stopped;
            }
            private void Finish(int cycles) => Finish(Const(checked((uint)cycles)));
            private void TransferControl(J.Value offset, J.Value? segment = null)
            {
                if (segment is J.Value selector) Segment(C.Cs, selector);
                Store(N.Word.Ip, Word(offset));
                Call(N.FlushHelper, []);
            }
            private void Push(J.Value value)
            {
                Register(C.Sp, Sub(Register(C.Sp), Const(C.StackWordBytes)));
                MemoryWrite(Physical(Segment(C.Ss), Register(C.Sp)), value, true);
            }
            private void PushRegister(int register)
                => Push(register == C.Sp ? Word(Sub(Register(C.Sp), Const(C.StackWordBytes))) : Register(register));
            private J.Value Pop()
            {
                J.Value value = MemoryRead(Physical(Segment(C.Ss), Register(C.Sp)), true);
                Register(C.Sp, Add(Register(C.Sp), Const(C.StackWordBytes)));
                return value;
            }
        }
    }
}
