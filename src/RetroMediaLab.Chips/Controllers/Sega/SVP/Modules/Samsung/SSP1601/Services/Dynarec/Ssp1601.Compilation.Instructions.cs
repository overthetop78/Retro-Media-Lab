using JitApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using SspConstants = RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601.Ssp1601DynarecConstants;

namespace RetroMediaLab.Chips.Controllers.Sega.SVP.Modules.Samsung.SSP1601;

internal sealed partial class Ssp1601InstructionEmitter
{
    private JitApi.Destination Destination()
        => new(_b.Unary(JitApi.IrOp.ZeroExtend, Word(Pc), JitApi.IrType.I64),
            _b.Constant(_key.Mode), _b.Constant(_key.Variant));

    private JitApi.Value FetchOperand()
    {
        JitApi.Value address = Pc;
        AdvancePc();
        return CallValue(SspConstants.Helper.ProgramRead, address);
    }

    // PC a déjà avancé après l’acquisition du mot d’instruction, comme dans Fetch().
    // La valeur retournée est le coût hors branche conditionnelle prise, traité par sa garde.
    private uint EmitInstruction(int instruction, uint cyclesBefore)
    {
        int group = instruction >> 9;
        int destination = instruction >> 4 & 15;
        switch (group)
        {
            case 0:
                if (instruction == 0) return 1;
                if (instruction == 0x37) General(3, Product());
                else WriteRegister(destination, ReadRegister(instruction & 15));
                return destination == 6 ? 2u : 1u;
            case 1:
                WriteRegister(destination, PointerRead(instruction));
                return destination == 6 ? 2u : 1u;
            case 2:
                PointerWrite(instruction, ReadRegister(destination));
                return 1;
            case 3:
                High(3, RamRead(U((uint)(instruction & 0x1FF))));
                return 1;
            case 4:
                WriteRegister(destination, FetchOperand());
                return destination == 6 ? 2u : 1u;
            case 5:
                WriteRegister(destination, PointerReadIndirect(instruction));
                return destination == 6 ? 2u : 1u;
            case 6:
                PointerWrite(instruction, FetchOperand());
                return 1;
            case 7:
                RamWrite(U((uint)(instruction & 0x1FF)), High(3));
                return 1;
            case 9:
                WriteRegister(destination, Pointer((instruction & 3) | (instruction >> 6 & 4)));
                return destination == 6 ? 2u : 1u;
            case 10:
                Pointer((instruction & 3) | (instruction >> 6 & 4), ReadRegister(destination));
                return 1;
            case 12: case 13: case 14: case 15:
                Pointer(instruction >> 8 & 7, U((uint)(instruction & 255)));
                return 1;
            case 0x24:
            case 0x26:
            {
                JitApi.Value condition = Condition(instruction);
                _b.BeginIf(condition);
                JitApi.Value target = FetchOperand();
                if (group == 0x24) Call(SspConstants.Helper.StackWrite, Pc);
                PcWrite(target);
                _b.EndIf();
                _b.BeginIf(Eq(condition, U(0)));
                AdvancePc();
                _b.EndIf();
                _b.Guard(condition, Destination(), JitApi.Exit.Stopped, checked(cyclesBefore + 2));
                _b.Guard(Eq(condition, U(0)), Destination(), JitApi.Exit.Stopped, checked(cyclesBefore + 1));
                // Les deux chemins sont sortis ; le terminal structurel conserve le coût maximal.
                return 2;
            }
            case 0x25:
                WriteRegister(destination, CallValue(SspConstants.Helper.ProgramRead, High(3)));
                return destination == 6 ? 2u : 1u;
            case 0x48:
            {
                _b.BeginIf(Condition(instruction));
                JitApi.Value accumulator = General(3);
                JitApi.Value result = (instruction & 7) switch
                {
                    2 => B(JitApi.IrOp.ShiftArithmetic, accumulator, U(1)),
                    3 => Shl(accumulator, 1),
                    6 => B(JitApi.IrOp.Subtract, U(0), accumulator),
                    7 => _b.Choose(B(JitApi.IrOp.LessSigned, accumulator, U(0)),
                        B(JitApi.IrOp.Subtract, U(0), accumulator), accumulator),
                    _ => accumulator
                };
                General(3, result);
                Flags(result, false);
                _b.EndIf();
                return 1;
            }
            case 0x1B:
            case 0x4B:
            {
                JitApi.Value product = Product();
                JitApi.Value result = B(group == 0x1B ? JitApi.IrOp.Subtract : JitApi.IrOp.Add, General(3), product);
                General(3, result);
                Flags(result, false);
                LoadProductOperands(instruction);
                return 1;
            }
            case 0x5B:
                General(3, U(0));
                High(4, And(Status, SspConstants.LowFlags));
                LoadProductOperands(instruction);
                return 1;
            default:
            {
                int operation = group & 0x70;
                int mode = group & 15;
                if (operation is not (0x10 or 0x30 or 0x40 or 0x50 or 0x60 or 0x70)) return 1;
                JitApi.Value value;
                switch (mode)
                {
                    case 0:
                    {
                        int source = instruction & 15;
                        value = source == 7 ? Product() : source == 3 ? General(3) : Shl(ReadRegister(source), SspConstants.HighShift);
                        break;
                    }
                    case 1: value = Shl(PointerRead(instruction), SspConstants.HighShift); break;
                    case 3: value = Shl(RamRead(U((uint)(instruction & 0x1FF))), SspConstants.HighShift); break;
                    case 4: value = Shl(FetchOperand(), SspConstants.HighShift); break;
                    case 5: value = Shl(PointerReadIndirect(instruction), SspConstants.HighShift); break;
                    case 9: value = Shl(Pointer((instruction & 3) | (instruction >> 6 & 4)), SspConstants.HighShift); break;
                    case 12: value = U((uint)(instruction & 255) << SspConstants.HighShift); break;
                    // L’interpréteur actuel utilise continue : ni cycle ni ShouldYield à ce point.
                    default: return 0;
                }
                Arithmetic(operation, value);
                return 1;
            }
        }
    }

    private static bool EndsBlock(int instruction)
    {
        int group = instruction >> 9;
        if (group is 0x24 or 0x26) return true;
        if ((instruction >> 4 & 15) != 6) return false;
        return group is 0 or 1 or 4 or 5 or 9 or 0x25;
    }
}
