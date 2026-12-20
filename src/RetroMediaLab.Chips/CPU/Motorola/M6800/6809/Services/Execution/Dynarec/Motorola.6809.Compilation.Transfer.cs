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
            private Dynarec.Value ReadTransferRegister(int register, bool exchangeFromWord)
            {
                return register switch
                {
                    0 => D(),
                    1 => Load(Cpu6809NativeConstants.Word.X),
                    2 => Load(Cpu6809NativeConstants.Word.Y),
                    3 => Load(Cpu6809NativeConstants.Word.U),
                    4 => Load(Cpu6809NativeConstants.Word.S),
                    5 => Load(Cpu6809NativeConstants.Word.Pc),
                    8 => Or(Const(Cpu6809Constants.WordHighByte), Load(Cpu6809NativeConstants.Word.A)),
                    9 => Or(Const(Cpu6809Constants.WordHighByte), Load(Cpu6809NativeConstants.Word.B)),
                    10 => DuplicateTransferByte(Load(Cpu6809NativeConstants.Word.Cc), exchangeFromWord),
                    11 => DuplicateTransferByte(Load(Cpu6809NativeConstants.Word.Dp), exchangeFromWord),
                    _ => Const(Cpu6809NativeConstants.WordMask)
                };
            }

            private Dynarec.Value DuplicateTransferByte(Dynarec.Value value, bool exchangeFromWord)
                => exchangeFromWord
                    ? Or(Const(Cpu6809Constants.WordHighByte), value)
                    : Or(ShiftLeft(value, Cpu6809Constants.ByteBits), value);

            private void WriteTransferRegister(int register, Dynarec.Value value)
            {
                switch (register)
                {
                    case 0: SetD(value); break;
                    case 1: Store(Cpu6809NativeConstants.Word.X, Word(value)); break;
                    case 2: Store(Cpu6809NativeConstants.Word.Y, Word(value)); break;
                    case 3: Store(Cpu6809NativeConstants.Word.U, Word(value)); break;
                    case 4:
                        Store(Cpu6809NativeConstants.Word.S, Word(value));
                        Store(Cpu6809NativeConstants.Word.StackInitialized, Const(1));
                        break;
                    case 5: Store(Cpu6809NativeConstants.Word.Pc, Word(value)); break;
                    case 8: Store(Cpu6809NativeConstants.Word.A, Byte(value)); break;
                    case 9: Store(Cpu6809NativeConstants.Word.B, Byte(value)); break;
                    case 10: Store(Cpu6809NativeConstants.Word.Cc, Byte(value)); break;
                    case 11: Store(Cpu6809NativeConstants.Word.Dp, Byte(value)); break;
                }
            }

            private void Transfer(byte post, bool exchange)
            {
                int source = post >> (Cpu6809Constants.ByteBits / 2);
                int destination = post & Cpu6809Constants.NibbleMask;
                bool exchangeFromWord = exchange && (source & Cpu6809Constants.ByteRegisterMask) == 0;
                // Les deux valeurs sont capturées avant la première écriture, même en cas d'alias.
                Dynarec.Value first = ReadTransferRegister(source, exchangeFromWord);
                Dynarec.Value second = ReadTransferRegister(destination, exchangeFromWord);
                WriteTransferRegister(destination, first);
                if (exchange) WriteTransferRegister(source, second);
            }
        }
    }
}
