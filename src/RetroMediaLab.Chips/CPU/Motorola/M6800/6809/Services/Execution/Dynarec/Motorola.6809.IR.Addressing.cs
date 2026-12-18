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
            private J.Value DirectAddress()
            {
                // DP est évalué avant Fetch(), conformément à l'expression source.
                J.Value high = ShiftLeft(Load(N.Word.Dp), C.ByteBits);
                J.Value low = Fetch();
                J.Value address = Word(Or(high, low));
                Idle();
                return address;
            }

            private J.Value ExtendedAddress()
            {
                J.Value address = FetchWord();
                Idle();
                return address;
            }

            private J.Value IndexedAddress(byte post)
            {
                int register = post >> C.RegisterShift & C.RegisterMask;
                N.Word slot = IndexSlot(register);
                // Capturé après la lecture réelle du post-octet, avant cette continuation.
                J.Value basis = Load(N.Word.Basis);
                if ((post & C.IndexedForm) == 0)
                {
                    int offset = post & C.IndexedSmallMask;
                    if ((offset & C.IndexedSmallSign) != 0)
                        offset -= C.IndexedSmallMask + 1;
                    AddIndexedCycles(1);
                    Read(Load(N.Word.Pc));
                    Idle();
                    return Word(Add(basis, Const(unchecked((uint)offset))));
                }

                J.Value address;
                switch (post & C.NibbleMask)
                {
                    case 0:
                        address = basis;
                        Store(slot, Word(Add(basis, Const(1))));
                        AddIndexedCycles(2);
                        Read(Load(N.Word.Pc));
                        Idle(2);
                        break;
                    case 1:
                        address = basis;
                        Store(slot, Word(Add(basis, Const(2))));
                        AddIndexedCycles(3);
                        Read(Load(N.Word.Pc));
                        Idle(3);
                        break;
                    case 2:
                        address = Word(Sub(basis, Const(1)));
                        Store(slot, address);
                        AddIndexedCycles(2);
                        Read(Load(N.Word.Pc));
                        Idle(2);
                        break;
                    case 3:
                        address = Word(Sub(basis, Const(2)));
                        Store(slot, address);
                        AddIndexedCycles(3);
                        Read(Load(N.Word.Pc));
                        Idle(3);
                        break;
                    case 4:
                        address = basis;
                        Read(Load(N.Word.Pc));
                        break;
                    case 5:
                        address = Word(Add(basis, SignedByte(Load(N.Word.B))));
                        AddIndexedCycles(1);
                        Read(Load(N.Word.Pc));
                        Idle();
                        break;
                    case 6:
                        address = Word(Add(basis, SignedByte(Load(N.Word.A))));
                        AddIndexedCycles(1);
                        Read(Load(N.Word.Pc));
                        Idle();
                        break;
                    case 8:
                        address = Word(Add(basis, SignedByte(Fetch())));
                        AddIndexedCycles(1);
                        Read(Load(N.Word.Pc));
                        break;
                    case 9:
                        address = Word(Add(basis, SignedWord(FetchWord())));
                        AddIndexedCycles(4);
                        Idle(3);
                        break;
                    case 11:
                        address = Word(Add(basis, SignedWord(D())));
                        AddIndexedCycles(4);
                        Read(Load(N.Word.Pc));
                        Read(Word(Add(Load(N.Word.Pc), Const(1))));
                        Idle(3);
                        break;
                    case 12:
                    {
                        J.Value offset = SignedByte(Fetch());
                        address = Word(Add(Load(N.Word.Pc), offset));
                        AddIndexedCycles(1);
                        Idle();
                        break;
                    }
                    case 13:
                    {
                        J.Value offset = SignedWord(FetchWord());
                        address = Word(Add(Load(N.Word.Pc), offset));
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
                if ((post & C.IndexedIndirect) != 0)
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
