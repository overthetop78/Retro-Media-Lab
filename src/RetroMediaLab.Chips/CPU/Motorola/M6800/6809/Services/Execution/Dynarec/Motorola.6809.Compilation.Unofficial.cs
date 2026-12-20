using Cpu6809Constants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809Constants;
using Cpu6809NativeConstants = RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Constants.Cpu6809CompilationConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Motorola.M6800.Chip6809.Services;

public sealed partial class Cpu6809
{
    private sealed partial class PortableFrontend
    {
        private sealed partial class InstructionEmitter
        {
            private Dynarec.Value StoreFlags(Dynarec.Value value, Dynarec.Value overflow)
            {
                value = Byte(value);
                return Or(Or(
                    Choose(Equal(And(value, Cpu6809Constants.ByteSign), Const(0)), Const(0), Const(Cpu6809Constants.Negative)),
                    Choose(Equal(value, Const(0)), Const(Cpu6809Constants.Zero), Const(0))),
                    Choose(overflow, Const(Cpu6809Constants.Overflow), Const(0)));
            }

            private Dynarec.Value DecrementStoreFlags(Dynarec.Value value)
                => StoreFlags(Byte(Sub(value, Const(1))), Equal(Byte(value), Const(Cpu6809Constants.ByteSign)));

            private int StoreImmediate(byte opcode, int page)
            {
                Fetch();
                bool word = (opcode & Cpu6809Constants.NibbleMask) == Cpu6809Constants.NibbleMask;
                Dynarec.Value register = opcode < 0xc0
                    ? Load(page == Cpu6809Constants.FirstPrefix ? Cpu6809NativeConstants.Word.Y : Cpu6809NativeConstants.Word.X)
                    : Load(page == Cpu6809Constants.FirstPrefix ? Cpu6809NativeConstants.Word.S : Cpu6809NativeConstants.Word.U);
                if (word)
                {
                    Dynarec.Value address = Load(Cpu6809NativeConstants.Word.Pc);
                    Store(Cpu6809NativeConstants.Word.Pc, Word(Add(address, Const(1))));
                    Write(address, Byte(register));
                }
                Dynarec.Value flags = page == 0 ? Load(Cpu6809NativeConstants.Word.ImmediateStoreFlags) : Const(Cpu6809Constants.Negative);
                if (word)
                {
                    flags = And(flags, unchecked((uint)~Cpu6809Constants.Overflow));
                    flags = Choose(Equal(Byte(register), Const(0)), flags,
                        And(flags, unchecked((uint)~Cpu6809Constants.Zero)));
                }
                Store(Cpu6809NativeConstants.Word.Cc, Or(And(Load(Cpu6809NativeConstants.Word.Cc), unchecked((uint)~Cpu6809Constants.NzvMask)), flags));
                return (word ? 3 : 2) + (page == 0 ? 0 : 1);
            }

            private void RememberStoreFlags(byte opcode, int page)
            {
                int operation = opcode & Cpu6809Constants.NibbleMask;
                Dynarec.Value flags = Const(Cpu6809Constants.Negative);
                if (opcode is >= 0x30 and <= 0x33)
                {
                    Dynarec.Value address = Load(opcode switch
                    {
                        0x30 => Cpu6809NativeConstants.Word.X,
                        0x31 => Cpu6809NativeConstants.Word.Y,
                        0x32 => Cpu6809NativeConstants.Word.S,
                        _ => Cpu6809NativeConstants.Word.U
                    });
                    flags = DecrementStoreFlags(Byte(Or(ShiftRight(address, Cpu6809Constants.ByteBits), address)));
                }
                else if ((opcode is >= 0x80 and <= 0xbf && operation == 0x0c)
                    || (page != 0 && operation == 3 && opcode >= 0x80))
                    flags = DecrementStoreFlags(Byte(ShiftRight(Load(Cpu6809NativeConstants.Word.WordResult), Cpu6809Constants.ByteBits)));
                else if (opcode is >= 0x80 and <= 0xbf && operation is 1 or 5)
                    flags = Const(Cpu6809Constants.Zero);
                else if ((opcode is >= 0x80 and <= 0xbf && operation == 6)
                    || (opcode >= 0xc0 && operation == 0x0c))
                    flags = StoreFlags(Load(Cpu6809NativeConstants.Word.A), Const(0));
                else if (opcode is >= 0x80 and <= 0xbf && operation is 0 or 2 or 4 or 8 or 9 or 0x0a or 0x0b)
                    flags = StoreFlags(Byte(Unary(Dynarec.IrOp.Not, Load(Cpu6809NativeConstants.Word.A), Dynarec.DataType.I32)), Const(0));
                else if (opcode is >= 0x40 and <= 0x4d || opcode == 0x19
                    || (page == 0 && opcode is >= 0x80 and <= 0xbf && operation == 3))
                    flags = DecrementStoreFlags(Load(Cpu6809NativeConstants.Word.A));
                else if (opcode == 0x1d)
                    flags = DecrementStoreFlags(Load(Cpu6809NativeConstants.Word.B));
                Store(Cpu6809NativeConstants.Word.ImmediateStoreFlags, flags);
            }
        }
    }
}
