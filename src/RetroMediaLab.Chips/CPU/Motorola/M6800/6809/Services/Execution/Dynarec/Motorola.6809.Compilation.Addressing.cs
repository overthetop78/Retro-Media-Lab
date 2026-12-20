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
            private Dynarec.Value DirectAddress()
            {
                // DP est évalué avant Fetch(), conformément à l'expression source.
                Dynarec.Value high = ShiftLeft(Load(Cpu6809NativeConstants.Word.Dp), Cpu6809Constants.ByteBits);
                Dynarec.Value low = Fetch();
                Dynarec.Value address = Word(Or(high, low));
                Idle();
                return address;
            }

            private Dynarec.Value ExtendedAddress()
            {
                Dynarec.Value address = FetchWord();
                Idle();
                return address;
            }

            private Dynarec.Value IndexedAddress(byte post)
            {
                int register = post >> Cpu6809Constants.RegisterShift & Cpu6809Constants.RegisterMask;
                Cpu6809NativeConstants.Word slot = IndexSlot(register);
                // Capturé après la lecture réelle du post-octet, avant cette continuation.
                Dynarec.Value basis = Load(Cpu6809NativeConstants.Word.Basis);
                if ((post & Cpu6809Constants.IndexedForm) == 0)
                {
                    int offset = post & Cpu6809Constants.IndexedSmallMask;
                    if ((offset & Cpu6809Constants.IndexedSmallSign) != 0)
                        offset -= Cpu6809Constants.IndexedSmallMask + 1;
                    AddIndexedCycles(1);
                    Read(Load(Cpu6809NativeConstants.Word.Pc));
                    Idle();
                    return Word(Add(basis, Const(unchecked((uint)offset))));
                }

                Dynarec.Value address;
                switch (post & Cpu6809Constants.NibbleMask)
                {
                    case 0:
                        address = basis;
                        Store(slot, Word(Add(basis, Const(1))));
                        AddIndexedCycles(2);
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Idle(2);
                        break;
                    case 1:
                        address = basis;
                        Store(slot, Word(Add(basis, Const(2))));
                        AddIndexedCycles(3);
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Idle(3);
                        break;
                    case 2:
                        address = Word(Sub(basis, Const(1)));
                        Store(slot, address);
                        AddIndexedCycles(2);
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Idle(2);
                        break;
                    case 3:
                        address = Word(Sub(basis, Const(2)));
                        Store(slot, address);
                        AddIndexedCycles(3);
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Idle(3);
                        break;
                    case 4:
                        address = basis;
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        break;
                    case 5:
                        address = Word(Add(basis, SignedByte(Load(Cpu6809NativeConstants.Word.B))));
                        AddIndexedCycles(1);
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Idle();
                        break;
                    case 6:
                        address = Word(Add(basis, SignedByte(Load(Cpu6809NativeConstants.Word.A))));
                        AddIndexedCycles(1);
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Idle();
                        break;
                    case 8:
                        address = Word(Add(basis, SignedByte(Fetch())));
                        AddIndexedCycles(1);
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        break;
                    case 9:
                        address = Word(Add(basis, SignedWord(FetchWord())));
                        AddIndexedCycles(4);
                        Idle(3);
                        break;
                    case 11:
                        address = Word(Add(basis, SignedWord(D())));
                        AddIndexedCycles(4);
                        Read(Load(Cpu6809NativeConstants.Word.Pc));
                        Read(Word(Add(Load(Cpu6809NativeConstants.Word.Pc), Const(1))));
                        Idle(3);
                        break;
                    case 12:
                    {
                        Dynarec.Value offset = SignedByte(Fetch());
                        address = Word(Add(Load(Cpu6809NativeConstants.Word.Pc), offset));
                        AddIndexedCycles(1);
                        Idle();
                        break;
                    }
                    case 13:
                    {
                        Dynarec.Value offset = SignedWord(FetchWord());
                        address = Word(Add(Load(Cpu6809NativeConstants.Word.Pc), offset));
                        AddIndexedCycles(5);
                        Idle(4);
                        break;
                    }
                    case 15:
                        address = FetchWord();
                        AddIndexedCycles(2);
                        Idle();
                        break;
                    default:
                        // Valeur existante du moteur pour ces formes non définies.
                        address = Const(0);
                        break;
                }
                if ((post & Cpu6809Constants.IndexedIndirect) != 0)
                {
                    address = ReadWord(address);
                    Idle();
                    AddIndexedCycles(3);
                }
                return address;
            }
        }
    }
}
