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
            private J.Value StoreFlags(J.Value value, J.Value overflow)
            {
                value = Byte(value);
                return Or(Or(
                    _b.Choose(Equal(And(value, C.ByteSign), Const(0)), Const(0), Const(C.Negative)),
                    _b.Choose(Equal(value, Const(0)), Const(C.Zero), Const(0))),
                    _b.Choose(overflow, Const(C.Overflow), Const(0)));
            }

            private J.Value DecrementStoreFlags(J.Value value)
                => StoreFlags(Byte(Sub(value, Const(1))), Equal(Byte(value), Const(C.ByteSign)));

            private int StoreImmediate(byte opcode, int page)
            {
                Fetch();
                bool word = (opcode & C.NibbleMask) == C.NibbleMask;
                J.Value register = opcode < 0xc0
                    ? Load(page == C.FirstPrefix ? N.Word.Y : N.Word.X)
                    : Load(page == C.FirstPrefix ? N.Word.S : N.Word.U);
                if (word)
                {
                    J.Value address = Load(N.Word.Pc);
                    Store(N.Word.Pc, Word(Add(address, Const(1))));
                    Write(address, Byte(register));
                }
                J.Value flags = page == 0 ? Load(N.Word.ImmediateStoreFlags) : Const(C.Negative);
                if (word)
                {
                    flags = And(flags, unchecked((uint)~C.Overflow));
                    flags = _b.Choose(Equal(Byte(register), Const(0)), flags,
                        And(flags, unchecked((uint)~C.Zero)));
                }
                Store(N.Word.Cc, Or(And(Load(N.Word.Cc), unchecked((uint)~C.NzvMask)), flags));
                return (word ? 3 : 2) + (page == 0 ? 0 : 1);
            }

            private void RememberStoreFlags(byte opcode, int page)
            {
                int operation = opcode & C.NibbleMask;
                J.Value flags = Const(C.Negative);
                if (opcode is >= 0x30 and <= 0x33)
                {
                    J.Value address = Load(opcode switch
                    {
                        0x30 => N.Word.X,
                        0x31 => N.Word.Y,
                        0x32 => N.Word.S,
                        _ => N.Word.U
                    });
                    flags = DecrementStoreFlags(Byte(Or(ShiftRight(address, C.ByteBits), address)));
                }
                else if ((opcode is >= 0x80 and <= 0xbf && operation == 0x0c)
                    || (page != 0 && operation == 3 && opcode >= 0x80))
                    flags = DecrementStoreFlags(Byte(ShiftRight(Load(N.Word.WordResult), C.ByteBits)));
                else if (opcode is >= 0x80 and <= 0xbf && operation is 1 or 5)
                    flags = Const(C.Zero);
                else if ((opcode is >= 0x80 and <= 0xbf && operation == 6)
                    || (opcode >= 0xc0 && operation == 0x0c))
                    flags = StoreFlags(Load(N.Word.A), Const(0));
                else if (opcode is >= 0x80 and <= 0xbf && operation is 0 or 2 or 4 or 8 or 9 or 0x0a or 0x0b)
                    flags = StoreFlags(Byte(_b.Unary(J.IrOp.Not, Load(N.Word.A), J.IrType.I32)), Const(0));
                else if (opcode is >= 0x40 and <= 0x4d || opcode == 0x19
                    || (page == 0 && opcode is >= 0x80 and <= 0xbf && operation == 3))
                    flags = DecrementStoreFlags(Load(N.Word.A));
                else if (opcode == 0x1d)
                    flags = DecrementStoreFlags(Load(N.Word.B));
                Store(N.Word.ImmediateStoreFlags, flags);
            }
        }
    }
}
