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
            private void PushByte(ref Dynarec.Value stack, Dynarec.Value value)
            {
                stack = Word(Sub(stack, Const(1)));
                Write(stack, value);
            }

            private void PushWord(ref Dynarec.Value stack, Dynarec.Value value)
            {
                PushByte(ref stack, Byte(value));
                PushByte(ref stack, ShiftRight(value, Cpu6809Constants.ByteBits));
            }

            private Dynarec.Value PullByte(ref Dynarec.Value stack)
            {
                Dynarec.Value address = stack;
                stack = Word(Add(stack, Const(1)));
                return Read(address);
            }

            private Dynarec.Value PullWord(ref Dynarec.Value stack)
            {
                Dynarec.Value high = PullByte(ref stack);
                Dynarec.Value low = PullByte(ref stack);
                return Or(ShiftLeft(high, Cpu6809Constants.ByteBits), low);
            }

            private int PushRegisters(byte mask, bool user)
            {
                Cpu6809NativeConstants.Word pointer = user ? Cpu6809NativeConstants.Word.U : Cpu6809NativeConstants.Word.S;
                Dynarec.Value stack = Load(pointer);
                int count = 0;
                if ((mask & 0x80) != 0) { PushWord(ref stack, Load(Cpu6809NativeConstants.Word.Pc)); count += 2; }
                if ((mask & 0x40) != 0) { PushWord(ref stack, Load(user ? Cpu6809NativeConstants.Word.S : Cpu6809NativeConstants.Word.U)); count += 2; }
                if ((mask & 0x20) != 0) { PushWord(ref stack, Load(Cpu6809NativeConstants.Word.Y)); count += 2; }
                if ((mask & 0x10) != 0) { PushWord(ref stack, Load(Cpu6809NativeConstants.Word.X)); count += 2; }
                if ((mask & 0x08) != 0) { PushByte(ref stack, Load(Cpu6809NativeConstants.Word.Dp)); count++; }
                if ((mask & 0x04) != 0) { PushByte(ref stack, Load(Cpu6809NativeConstants.Word.B)); count++; }
                if ((mask & 0x02) != 0) { PushByte(ref stack, Load(Cpu6809NativeConstants.Word.A)); count++; }
                if ((mask & 0x01) != 0) { PushByte(ref stack, Load(Cpu6809NativeConstants.Word.Cc)); count++; }
                Store(pointer, stack);
                return count;
            }

            private int PullRegisters(byte mask, bool user)
            {
                Cpu6809NativeConstants.Word pointer = user ? Cpu6809NativeConstants.Word.U : Cpu6809NativeConstants.Word.S;
                Dynarec.Value stack = Load(pointer);
                int count = 0;
                if ((mask & 0x01) != 0) { Store(Cpu6809NativeConstants.Word.Cc, PullByte(ref stack)); count++; }
                if ((mask & 0x02) != 0) { Store(Cpu6809NativeConstants.Word.A, PullByte(ref stack)); count++; }
                if ((mask & 0x04) != 0) { Store(Cpu6809NativeConstants.Word.B, PullByte(ref stack)); count++; }
                if ((mask & 0x08) != 0) { Store(Cpu6809NativeConstants.Word.Dp, PullByte(ref stack)); count++; }
                if ((mask & 0x10) != 0) { Store(Cpu6809NativeConstants.Word.X, PullWord(ref stack)); count += 2; }
                if ((mask & 0x20) != 0) { Store(Cpu6809NativeConstants.Word.Y, PullWord(ref stack)); count += 2; }
                if ((mask & 0x40) != 0)
                {
                    Store(user ? Cpu6809NativeConstants.Word.S : Cpu6809NativeConstants.Word.U, PullWord(ref stack));
                    if (user) Store(Cpu6809NativeConstants.Word.StackInitialized, Const(1));
                    count += 2;
                }
                if ((mask & 0x80) != 0) { Store(Cpu6809NativeConstants.Word.Pc, PullWord(ref stack)); count += 2; }
                Store(pointer, stack);
                return count;
            }

            private void PushPc()
            {
                Dynarec.Value stack = Load(Cpu6809NativeConstants.Word.S);
                PushWord(ref stack, Load(Cpu6809NativeConstants.Word.Pc));
                Store(Cpu6809NativeConstants.Word.S, stack);
            }

            private Dynarec.Value PullPc()
            {
                Dynarec.Value stack = Load(Cpu6809NativeConstants.Word.S);
                Dynarec.Value pc = PullWord(ref stack);
                Store(Cpu6809NativeConstants.Word.S, stack);
                return pc;
            }

            private int StackInstruction(byte mask, bool pull, bool user)
            {
                // Le masque a été lu par la continuation précédente, pas les cycles internes.
                Idle(Cpu6809Constants.StackAddressCycles);
                int count;
                if (pull)
                {
                    count = PullRegisters(mask, user);
                    Read(Load(user ? Cpu6809NativeConstants.Word.U : Cpu6809NativeConstants.Word.S));
                }
                else
                {
                    Read(Load(user ? Cpu6809NativeConstants.Word.U : Cpu6809NativeConstants.Word.S));
                    count = PushRegisters(mask, user);
                }
                return Cpu6809Constants.StackInstructionBaseCycles + count;
            }
        }
    }
}
