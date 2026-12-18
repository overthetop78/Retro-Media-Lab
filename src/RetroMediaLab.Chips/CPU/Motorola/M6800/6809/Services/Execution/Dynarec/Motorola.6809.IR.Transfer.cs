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
            private J.Value ReadTransferRegister(int register, bool exchangeFromWord)
            {
                return register switch
                {
                    0 => D(),
                    1 => Load(N.Word.X),
                    2 => Load(N.Word.Y),
                    3 => Load(N.Word.U),
                    4 => Load(N.Word.S),
                    5 => Load(N.Word.Pc),
                    8 => Or(Const(C.WordHighByte), Load(N.Word.A)),
                    9 => Or(Const(C.WordHighByte), Load(N.Word.B)),
                    10 => DuplicateTransferByte(Load(N.Word.Cc), exchangeFromWord),
                    11 => DuplicateTransferByte(Load(N.Word.Dp), exchangeFromWord),
                    _ => Const(N.WordMask)
                };
            }

            private J.Value DuplicateTransferByte(J.Value value, bool exchangeFromWord)
                => exchangeFromWord
                    ? Or(Const(C.WordHighByte), value)
                    : Or(ShiftLeft(value, C.ByteBits), value);

            private void WriteTransferRegister(int register, J.Value value)
            {
                switch (register)
                {
                    case 0: SetD(value); break;
                    case 1: Store(N.Word.X, Word(value)); break;
                    case 2: Store(N.Word.Y, Word(value)); break;
                    case 3: Store(N.Word.U, Word(value)); break;
                    case 4:
                        Store(N.Word.S, Word(value));
                        Store(N.Word.StackInitialized, Const(1));
                        break;
                    case 5: Store(N.Word.Pc, Word(value)); break;
                    case 8: Store(N.Word.A, Byte(value)); break;
                    case 9: Store(N.Word.B, Byte(value)); break;
                    case 10: Store(N.Word.Cc, Byte(value)); break;
                    case 11: Store(N.Word.Dp, Byte(value)); break;
                }
            }

            private void Transfer(byte post, bool exchange)
            {
                int source = post >> (C.ByteBits / 2);
                int destination = post & C.NibbleMask;
                bool exchangeFromWord = exchange && (source & C.ByteRegisterMask) == 0;
                // Les deux valeurs sont capturées avant la première écriture, même en cas d'alias.
                J.Value first = ReadTransferRegister(source, exchangeFromWord);
                J.Value second = ReadTransferRegister(destination, exchangeFromWord);
                WriteTransferRegister(destination, first);
                if (exchange) WriteTransferRegister(source, second);
            }
        }
    }
}
