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
            private J.Value Carry()
                => Binary(J.IrOp.LessUnsigned, Const(0), And(Load(N.Word.Cc), C.Carry));

            private J.Value Publish(Cpu6809Ir.Result result, bool wordArithmetic = false)
            {
                Store(N.Word.Cc, result.ConditionCode);
                if (wordArithmetic) Store(N.Word.WordResult, result.Value);
                return result.Value;
            }

            private J.Value LoadFlags(J.Value value, bool word)
                => Publish(Cpu6809Ir.Load(_b, value, Load(N.Word.Cc), word));

            private int DataInstruction(byte opcode, int page, J.Value address)
            {
                int mode = opcode >> (C.ByteBits / 2) & C.RegisterMask;
                int operation = opcode & C.NibbleMask;
                bool second = opcode >= 0xc0;
                if (page != 0)
                    return PrefixedData(opcode, page, mode, operation, second, address);

                if (!second && operation == 0x0d)
                {
                    if (mode == 0)
                    {
                        J.Value displacement = SignedByte(Fetch());
                        Idle(3);
                        PushPc();
                        Store(N.Word.Pc, Word(Add(Load(N.Word.Pc), displacement)));
                        return 7;
                    }
                    Read(Load(N.Word.Pc));
                    Idle();
                    PushPc();
                    Store(N.Word.Pc, address);
                    return mode == 3 ? 8 : 7;
                }

                bool word = operation == 3 || operation >= 0x0c;
                bool store = operation == 7 || operation == 0x0f || second && operation == 0x0d;
                if (mode == 0 && store) return StoreImmediate(opcode, page);
                int cycles = mode == 0 ? 2 : mode == 3 ? 5 : 4;
                if (word)
                {
                    if (store)
                    {
                        J.Value value = operation == 0x0d ? D() : Load(second ? N.Word.U : N.Word.X);
                        WriteWord(address, LoadFlags(value, true));
                        return cycles + 1;
                    }
                    J.Value operand = mode == 0 ? FetchWord() : ReadWord(address);
                    switch (operation)
                    {
                        case 3:
                            SetD(Publish(second
                                ? Cpu6809Ir.AddWord(_b, D(), operand, Load(N.Word.Cc))
                                : Cpu6809Ir.SubtractWord(_b, D(), operand, Load(N.Word.Cc)), true));
                            Read(Load(N.Word.Pc));
                            return cycles + 2;
                        case 0x0c:
                            if (second) { SetD(LoadFlags(operand, true)); return cycles + 1; }
                            Publish(Cpu6809Ir.SubtractWord(_b, Load(N.Word.X), operand, Load(N.Word.Cc)), true);
                            Read(Load(N.Word.Pc));
                            return cycles + 2;
                        case 0x0e:
                            Store(second ? N.Word.U : N.Word.X, LoadFlags(operand, true));
                            return cycles + 1;
                        default:
                            throw Illegal(opcode);
                    }
                }
                // Le moteur source capture A/B avant la lecture de l'opérande.
                N.Word target = second ? N.Word.B : N.Word.A;
                J.Value accumulator = Load(target);
                if (store)
                {
                    Write(address, LoadFlags(accumulator, false));
                    return cycles;
                }
                J.Value data = mode == 0 ? Fetch() : Read(address);
                J.Value cc = Load(N.Word.Cc);
                Cpu6809Ir.Result result = operation switch
                {
                    0 or 1 => Cpu6809Ir.SubtractByte(_b, accumulator, data, Const(0), cc),
                    2 => Cpu6809Ir.SubtractByte(_b, accumulator, data, Carry(), cc),
                    4 or 5 => Cpu6809Ir.Load(_b, Binary(J.IrOp.And, accumulator, data), cc, false),
                    6 => Cpu6809Ir.Load(_b, data, cc, false),
                    8 => Cpu6809Ir.Load(_b, Xor(accumulator, data), cc, false),
                    9 => Cpu6809Ir.AddByte(_b, accumulator, data, Carry(), cc),
                    0x0a => Cpu6809Ir.Load(_b, Or(accumulator, data), cc, false),
                    0x0b => Cpu6809Ir.AddByte(_b, accumulator, data, Const(0), cc),
                    _ => throw Illegal(opcode)
                };
                J.Value computed = Publish(result);
                if (operation is not (1 or 5)) Store(target, computed);
                return cycles;
            }

            private int PrefixedData(byte opcode, int page, int mode, int operation,
                bool second, J.Value address)
            {
                bool compare = !second && operation is 3 or 0x0c;
                bool addCompare = second && operation == 3;
                bool load = page == C.FirstPrefix && operation == 0x0e;
                bool store = page == C.FirstPrefix && operation == 0x0f && mode != 0;
                if (mode == 0 && operation is 7 or 0x0f) return StoreImmediate(opcode, page);
                if (!compare && !load && !store && !addCompare)
                    return DataInstruction(opcode, 0, address) + 1;
                int cycles = mode == 0 ? 4 : mode == 3 ? 7 : 6;
                if (store)
                {
                    WriteWord(address, LoadFlags(Load(second ? N.Word.S : N.Word.Y), true));
                    return cycles;
                }
                J.Value operand = mode == 0 ? FetchWord() : ReadWord(address);
                if (addCompare)
                {
                    J.Value value = page == C.FirstPrefix ? D() : Or(Load(N.Word.U), Const(C.WordHighByte));
                    Publish(Cpu6809Ir.AddWord(_b, value, operand, Load(N.Word.Cc)), true);
                    Read(Load(N.Word.Pc));
                    return cycles + 1;
                }
                if (compare)
                {
                    J.Value value = page == C.FirstPrefix
                        ? operation == 3 ? D() : Load(N.Word.Y)
                        : Load(operation == 3 ? N.Word.U : N.Word.S);
                    Publish(Cpu6809Ir.SubtractWord(_b, value, operand, Load(N.Word.Cc)), true);
                    Read(Load(N.Word.Pc));
                    return cycles + 1;
                }
                Store(second ? N.Word.S : N.Word.Y, LoadFlags(operand, true));
                if (second) Store(N.Word.StackInitialized, Const(1));
                return cycles;
            }
        }
    }
}
