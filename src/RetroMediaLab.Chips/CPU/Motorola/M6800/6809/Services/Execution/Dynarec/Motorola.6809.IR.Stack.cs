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
            private void PushByte(ref J.Value stack, J.Value value)
            {
                stack = Word(Sub(stack, Const(1)));
                Write(stack, value);
            }

            private void PushWord(ref J.Value stack, J.Value value)
            {
                PushByte(ref stack, Byte(value));
                PushByte(ref stack, ShiftRight(value, C.ByteBits));
            }

            private J.Value PullByte(ref J.Value stack)
            {
                J.Value address = stack;
                stack = Word(Add(stack, Const(1)));
                return Read(address);
            }

            private J.Value PullWord(ref J.Value stack)
            {
                J.Value high = PullByte(ref stack);
                J.Value low = PullByte(ref stack);
                return Or(ShiftLeft(high, C.ByteBits), low);
            }

            private int PushRegisters(byte mask, bool user)
            {
                N.Word pointer = user ? N.Word.U : N.Word.S;
                J.Value stack = Load(pointer);
                int count = 0;
                if ((mask & 0x80) != 0) { PushWord(ref stack, Load(N.Word.Pc)); count += 2; }
                if ((mask & 0x40) != 0) { PushWord(ref stack, Load(user ? N.Word.S : N.Word.U)); count += 2; }
                if ((mask & 0x20) != 0) { PushWord(ref stack, Load(N.Word.Y)); count += 2; }
                if ((mask & 0x10) != 0) { PushWord(ref stack, Load(N.Word.X)); count += 2; }
                if ((mask & 0x08) != 0) { PushByte(ref stack, Load(N.Word.Dp)); count++; }
                if ((mask & 0x04) != 0) { PushByte(ref stack, Load(N.Word.B)); count++; }
                if ((mask & 0x02) != 0) { PushByte(ref stack, Load(N.Word.A)); count++; }
                if ((mask & 0x01) != 0) { PushByte(ref stack, Load(N.Word.Cc)); count++; }
                Store(pointer, stack);
                return count;
            }

            private int PullRegisters(byte mask, bool user)
            {
                N.Word pointer = user ? N.Word.U : N.Word.S;
                J.Value stack = Load(pointer);
                int count = 0;
                if ((mask & 0x01) != 0) { Store(N.Word.Cc, PullByte(ref stack)); count++; }
                if ((mask & 0x02) != 0) { Store(N.Word.A, PullByte(ref stack)); count++; }
                if ((mask & 0x04) != 0) { Store(N.Word.B, PullByte(ref stack)); count++; }
                if ((mask & 0x08) != 0) { Store(N.Word.Dp, PullByte(ref stack)); count++; }
                if ((mask & 0x10) != 0) { Store(N.Word.X, PullWord(ref stack)); count += 2; }
                if ((mask & 0x20) != 0) { Store(N.Word.Y, PullWord(ref stack)); count += 2; }
                if ((mask & 0x40) != 0)
                {
                    Store(user ? N.Word.S : N.Word.U, PullWord(ref stack));
                    if (user) Store(N.Word.StackInitialized, Const(1));
                    count += 2;
                }
                if ((mask & 0x80) != 0) { Store(N.Word.Pc, PullWord(ref stack)); count += 2; }
                Store(pointer, stack);
                return count;
            }

            private void PushPc()
            {
                J.Value stack = Load(N.Word.S);
                PushWord(ref stack, Load(N.Word.Pc));
                Store(N.Word.S, stack);
            }

            private J.Value PullPc()
            {
                J.Value stack = Load(N.Word.S);
                J.Value pc = PullWord(ref stack);
                Store(N.Word.S, stack);
                return pc;
            }

            private int StackInstruction(byte mask, bool pull, bool user)
            {
                // Le masque a été lu par la continuation précédente, pas les cycles internes.
                Idle(C.StackAddressCycles);
                int count;
                if (pull)
                {
                    count = PullRegisters(mask, user);
                    Read(Load(user ? N.Word.U : N.Word.S));
                }
                else
                {
                    Read(Load(user ? N.Word.U : N.Word.S));
                    count = PushRegisters(mask, user);
                }
                return C.StackInstructionBaseCycles + count;
            }
        }
    }
}
