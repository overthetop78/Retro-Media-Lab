using C = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using N = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private readonly J.Builder _b;
            private readonly J.Key _key;
            private uint _baseCycles;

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
            private J.Value And(J.Value value, uint mask) => Binary(J.IrOp.And, value, Const(mask));
            private J.Value Or(J.Value a, J.Value b) => Binary(J.IrOp.Or, a, b);
            private J.Value Xor(J.Value a, J.Value b) => Binary(J.IrOp.Xor, a, b);
            private J.Value Equal(J.Value a, J.Value b) => Binary(J.IrOp.Equal, a, b);
            private J.Value ShiftLeft(J.Value value, int bits)
                => Binary(J.IrOp.ShiftLeft, value, Const(checked((uint)bits)));
            private J.Value ShiftRight(J.Value value, int bits)
                => Binary(J.IrOp.ShiftRight, value, Const(checked((uint)bits)));
            private J.Value Byte(J.Value value) => And(value, N.ByteMask);
            private J.Value Word(J.Value value) => And(value, N.WordMask);
            private J.Value SignedByte(J.Value value)
                => Binary(J.IrOp.ShiftArithmetic,
                    ShiftLeft(Byte(value), N.StateWordBits - C.ByteBits),
                    Const(N.StateWordBits - C.ByteBits));
            private J.Value SignedWord(J.Value value)
                => Binary(J.IrOp.ShiftArithmetic,
                    ShiftLeft(Word(value), N.StateWordBits - 2 * C.ByteBits),
                    Const(N.StateWordBits - 2 * C.ByteBits));
            private J.Value D()
                => Or(ShiftLeft(Load(N.Word.A), C.ByteBits), Load(N.Word.B));
            private void SetD(J.Value value)
            {
                Store(N.Word.A, Byte(ShiftRight(value, C.ByteBits)));
                Store(N.Word.B, Byte(value));
            }

            private void Call(int helper, ReadOnlySpan<J.Value> arguments)
                => _b.Call(helper, null, arguments, _baseCycles);

            private J.Value Read(J.Value address)
            {
                J.Value result = _b.Call(N.ReadHelper, J.IrType.I32,
                    [Word(address)], _baseCycles);
                _baseCycles = checked(_baseCycles + 1);
                return Byte(result);
            }

            private void Write(J.Value address, J.Value value)
            {
                Call(N.WriteHelper, [Word(address), Byte(value)]);
                _baseCycles = checked(_baseCycles + 1);
            }

            private J.Value Fetch()
            {
                J.Value address = Load(N.Word.Pc);
                // Le code existant utilise Read(PC++) : publier PC avant le bus.
                Store(N.Word.Pc, Word(Add(address, Const(1))));
                return Read(address);
            }

            private J.Value FetchWord()
            {
                J.Value high = Fetch();
                J.Value low = Fetch();
                return Or(ShiftLeft(high, C.ByteBits), low);
            }

            private J.Value ReadWord(J.Value address)
            {
                J.Value high = Read(address);
                J.Value low = Read(Word(Add(address, Const(1))));
                return Or(ShiftLeft(high, C.ByteBits), low);
            }

            private void WriteWord(J.Value address, J.Value value)
            {
                Write(address, ShiftRight(value, C.ByteBits));
                Write(Word(Add(address, Const(1))), value);
            }

            private void Idle(uint count = 1) => Call(N.IdleHelper, [Const(count)]);
            private void AddIndexedCycles(uint count)
                => Store(N.Word.IndexedCycles, Add(Load(N.Word.IndexedCycles), Const(count)));
            private static N.Word IndexSlot(int register) => register switch
            {
                0 => N.Word.X,
                1 => N.Word.Y,
                2 => N.Word.U,
                _ => N.Word.S
            };
        }
    }
}
