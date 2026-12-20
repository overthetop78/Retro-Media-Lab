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
            private Dynarec.Value Carry()
                => Binary(Dynarec.IrOp.LessUnsigned, Const(0), And(Load(Cpu6809NativeConstants.Word.Cc), Cpu6809Constants.Carry));

            private Dynarec.Value Publish(Cpu6809Ir.Result result, bool wordArithmetic = false)
            {
                Store(Cpu6809NativeConstants.Word.Cc, result.ConditionCode);
                if (wordArithmetic) Store(Cpu6809NativeConstants.Word.WordResult, result.Value);
                return result.Value;
            }

            private Dynarec.Value LoadFlags(Dynarec.Value value, bool word)
                => Publish(Cpu6809Ir.Load(_b, value, Load(Cpu6809NativeConstants.Word.Cc), word));

            private int DataInstruction(byte opcode, int page, Dynarec.Value address)
            {
                int mode = opcode >> (Cpu6809Constants.ByteBits / 2) & Cpu6809Constants.RegisterMask;
                int operation = opcode & Cpu6809Constants.NibbleMask;
                bool second = opcode >= 0xc0;
                if (page != 0)
                    return PrefixedData(opcode, page, mode, operation, second, address);

                if (!second && operation == 0x0d)
                {
                    if (mode == 0)
                    {
                        Dynarec.Value displacement = SignedByte(Fetch());
                        Idle(3);
                        PushPc();
                        Store(Cpu6809NativeConstants.Word.Pc, Word(Add(Load(Cpu6809NativeConstants.Word.Pc), displacement)));
                        return 7;
                    }
                    Read(Load(Cpu6809NativeConstants.Word.Pc));
                    Idle();
                    PushPc();
                    Store(Cpu6809NativeConstants.Word.Pc, address);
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
                        Dynarec.Value value = operation == 0x0d ? D() : Load(second ? Cpu6809NativeConstants.Word.U : Cpu6809NativeConstants.Word.X);
                        WriteWord(address, LoadFlags(value, true));
                        return cycles + 1;
                    }
                    Dynarec.Value operand = mode == 0 ? FetchWord() : ReadWord(address);
                    switch (operation)
                    {
                        case 3:
                            SetD(Publish(second
                                ? Cpu6809Ir.AddWord(_b, D(), operand, Load(Cpu6809NativeConstants.Word.Cc))
                                : Cpu6809Ir.SubtractWord(_b, D(), operand, Load(Cpu6809NativeConstants.Word.Cc)), true));
                            Read(Load(Cpu6809NativeConstants.Word.Pc));
                            return cycles + 2;
                        case 0x0c:
                            if (second) { SetD(LoadFlags(operand, true)); return cycles + 1; }
                            Publish(Cpu6809Ir.SubtractWord(_b, Load(Cpu6809NativeConstants.Word.X), operand, Load(Cpu6809NativeConstants.Word.Cc)), true);
                            Read(Load(Cpu6809NativeConstants.Word.Pc));
                            return cycles + 2;
                        case 0x0e:
                            Store(second ? Cpu6809NativeConstants.Word.U : Cpu6809NativeConstants.Word.X, LoadFlags(operand, true));
                            return cycles + 1;
                        default:
                            throw Illegal(opcode);
                    }
                }
                // Le moteur source capture A/B avant la lecture de l'opérande.
                Cpu6809NativeConstants.Word target = second ? Cpu6809NativeConstants.Word.B : Cpu6809NativeConstants.Word.A;
                Dynarec.Value accumulator = Load(target);
                if (store)
                {
                    Write(address, LoadFlags(accumulator, false));
                    return cycles;
                }
                Dynarec.Value data = mode == 0 ? Fetch() : Read(address);
                Dynarec.Value cc = Load(Cpu6809NativeConstants.Word.Cc);
                Cpu6809Ir.Result result = operation switch
                {
                    0 or 1 => Cpu6809Ir.SubtractByte(_b, accumulator, data, Const(0), cc),
                    2 => Cpu6809Ir.SubtractByte(_b, accumulator, data, Carry(), cc),
                    4 or 5 => Cpu6809Ir.Load(_b, Binary(Dynarec.IrOp.And, accumulator, data), cc, false),
                    6 => Cpu6809Ir.Load(_b, data, cc, false),
                    8 => Cpu6809Ir.Load(_b, Xor(accumulator, data), cc, false),
                    9 => Cpu6809Ir.AddByte(_b, accumulator, data, Carry(), cc),
                    0x0a => Cpu6809Ir.Load(_b, Or(accumulator, data), cc, false),
                    0x0b => Cpu6809Ir.AddByte(_b, accumulator, data, Const(0), cc),
                    _ => throw Illegal(opcode)
                };
                Dynarec.Value computed = Publish(result);
                if (operation is not (1 or 5)) Store(target, computed);
                return cycles;
            }

            private int PrefixedData(byte opcode, int page, int mode, int operation,
                bool second, Dynarec.Value address)
            {
                bool compare = !second && operation is 3 or 0x0c;
                bool addCompare = second && operation == 3;
                bool load = page == Cpu6809Constants.FirstPrefix && operation == 0x0e;
                bool store = page == Cpu6809Constants.FirstPrefix && operation == 0x0f && mode != 0;
                if (mode == 0 && operation is 7 or 0x0f) return StoreImmediate(opcode, page);
                if (!compare && !load && !store && !addCompare)
                    return DataInstruction(opcode, 0, address) + 1;
                int cycles = mode == 0 ? 4 : mode == 3 ? 7 : 6;
                if (store)
                {
                    WriteWord(address, LoadFlags(Load(second ? Cpu6809NativeConstants.Word.S : Cpu6809NativeConstants.Word.Y), true));
                    return cycles;
                }
                Dynarec.Value operand = mode == 0 ? FetchWord() : ReadWord(address);
                if (addCompare)
                {
                    Dynarec.Value value = page == Cpu6809Constants.FirstPrefix ? D() : Or(Load(Cpu6809NativeConstants.Word.U), Const(Cpu6809Constants.WordHighByte));
                    Publish(Cpu6809Ir.AddWord(_b, value, operand, Load(Cpu6809NativeConstants.Word.Cc)), true);
                    Read(Load(Cpu6809NativeConstants.Word.Pc));
                    return cycles + 1;
                }
                if (compare)
                {
                    Dynarec.Value value = page == Cpu6809Constants.FirstPrefix
                        ? operation == 3 ? D() : Load(Cpu6809NativeConstants.Word.Y)
                        : Load(operation == 3 ? Cpu6809NativeConstants.Word.U : Cpu6809NativeConstants.Word.S);
                    Publish(Cpu6809Ir.SubtractWord(_b, value, operand, Load(Cpu6809NativeConstants.Word.Cc)), true);
                    Read(Load(Cpu6809NativeConstants.Word.Pc));
                    return cycles + 1;
                }
                Store(second ? Cpu6809NativeConstants.Word.S : Cpu6809NativeConstants.Word.Y, LoadFlags(operand, true));
                if (second) Store(Cpu6809NativeConstants.Word.StackInitialized, Const(1));
                return cycles;
            }
        }
    }
}
