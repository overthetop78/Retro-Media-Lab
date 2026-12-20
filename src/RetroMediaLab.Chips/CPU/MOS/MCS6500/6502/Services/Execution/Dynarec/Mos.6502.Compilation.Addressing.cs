using Cpu6502CompilationConstants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502CompilationConstants;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

public partial class Cpu6502
{
    private sealed unsafe partial class PortableFrontend
    {
        private sealed partial class PhaseEmitter
        {
            private Dynarec.Value Index() => _mode switch
            {
                Mode.ZeroPageX or Mode.AbsoluteX or Mode.IndexedIndirect or Mode.AbsoluteIndexedIndirect
                    => Load(Cpu6502CompilationConstants.Word.X),
                Mode.ZeroPageY or Mode.AbsoluteY or Mode.IndirectIndexed => Load(Cpu6502CompilationConstants.Word.Y),
                _ => Const(0)
            };

            private Dynarec.Value PageCrossing()
                => NotBool(Equal(And(Load(Cpu6502CompilationConstants.Word.Base), Cpu6502Constants.PageMask),
                    And(Load(Cpu6502CompilationConstants.Word.Address), Cpu6502Constants.PageMask)));

            private Dynarec.Value StackAddress() => Or(Const(Cpu6502Constants.StackBase), Load(Cpu6502CompilationConstants.Word.S));
            private Dynarec.Value Pair(Dynarec.Value low, Dynarec.Value high)
                => Or(low, ShiftLeft(high, Cpu6502Constants.HighByteShift));

            private void BeginData()
            {
                if (_stores)
                {
                    Dynarec.Value value;
                    if (_cmos)
                    {
                        value = _operation switch
                        {
                            Op.Sta => Load(Cpu6502CompilationConstants.Word.A),
                            Op.Stx => Load(Cpu6502CompilationConstants.Word.X),
                            Op.Sty => Load(Cpu6502CompilationConstants.Word.Y),
                            _ => Const(0)
                        };
                    }
                    else
                    {
                        if (_operation == Op.Tas)
                            Store(Cpu6502CompilationConstants.Word.S, And(Load(Cpu6502CompilationConstants.Word.A), Load(Cpu6502CompilationConstants.Word.X)));
                        Dynarec.Value high = Add(ShiftRight(Load(Cpu6502CompilationConstants.Word.Base), Cpu6502Constants.HighByteShift), Const(1));
                        value = _operation switch
                        {
                            Op.Sta => Load(Cpu6502CompilationConstants.Word.A),
                            Op.Stx => Load(Cpu6502CompilationConstants.Word.X),
                            Op.Sty => Load(Cpu6502CompilationConstants.Word.Y),
                            Op.Sax => And(Load(Cpu6502CompilationConstants.Word.A), Load(Cpu6502CompilationConstants.Word.X)),
                            Op.Shx => And(Load(Cpu6502CompilationConstants.Word.X), high),
                            Op.Shy => And(Load(Cpu6502CompilationConstants.Word.Y), high),
                            _ => And(And(Load(Cpu6502CompilationConstants.Word.A), Load(Cpu6502CompilationConstants.Word.X)), high)
                        };
                    }
                    Store(Cpu6502CompilationConstants.Word.Data, value);
                    if (!_cmos && _operation is Op.Shx or Op.Shy or Op.Ahx or Op.Tas)
                    {
                        Dynarec.Value address = Choose(PageCrossing(),
                            Pair(Byte(Load(Cpu6502CompilationConstants.Word.Address)), Load(Cpu6502CompilationConstants.Word.Data)), Load(Cpu6502CompilationConstants.Word.Address));
                        Store(Cpu6502CompilationConstants.Word.Address, address);
                    }
                }
                Next(Phase.Data);
            }

            private void FinishAddress()
            {
                Dynarec.Value index = _mode == Mode.IndexedIndirect ? Const(0) : Index();
                Store(Cpu6502CompilationConstants.Word.Address, Add(Load(Cpu6502CompilationConstants.Word.Base), index));
                if (_mode is Mode.AbsoluteX or Mode.AbsoluteY or Mode.IndirectIndexed)
                {
                    bool fixedModify = _modifies && (!_cmos || _operation is Op.Inc or Op.Dec);
                    if (_stores || fixedModify)
                        Next(Phase.IndexedRead);
                    else
                        Next(PageCrossing(), Phase.IndexedRead, Phase.Data);
                }
                else
                {
                    BeginData();
                }
            }

            private void FinishRead(Dynarec.Value value)
            {
                if (_cmos && _decimalMode && _operation is Op.Adc or Op.Sbc)
                {
                    Store(Cpu6502CompilationConstants.Word.Data, value);
                    Next(Phase.DecimalAdjust);
                }
                else
                {
                    ReadOperation(value);
                    Complete();
                }
            }

            private void OperandLow()
            {
                Dynarec.Value value = Read(Load(Cpu6502CompilationConstants.Word.Pc));
                Store(Cpu6502CompilationConstants.Word.Pc, Add(Load(Cpu6502CompilationConstants.Word.Pc), Const(1)));
                Store(Cpu6502CompilationConstants.Word.Low, value);
                Store(Cpu6502CompilationConstants.Word.Pointer, value);
                switch (_mode)
                {
                    case Mode.Immediate:
                        if (_cmos) FinishRead(value);
                        else { ReadOperation(value); Complete(); }
                        break;
                    case Mode.NopImmediate:
                        Complete();
                        break;
                    case Mode.NopRepeatedOperand:
                        if (_repeated == Cpu6502CompilationConstants.CmosLongNopRepeatedCycles) Next(Phase.OperandHigh);
                        else Complete();
                        break;
                    case Mode.Relative:
                        Dynarec.Value taken = BranchTaken();
                        Next(taken, Phase.BranchTaken, Phase.Opcode);
                        if (!_cmos)
                            SampleBranch(taken, Const(0));
                        Complete(NotBool(taken));
                        break;
                    case Mode.ZeroPage:
                        Store(Cpu6502CompilationConstants.Word.Address, value);
                        Store(Cpu6502CompilationConstants.Word.Base, value);
                        BeginData();
                        break;
                    case Mode.ZeroPageX:
                    case Mode.ZeroPageY:
                    case Mode.IndexedIndirect:
                        Next(Phase.ZeroIndex);
                        break;
                    case Mode.IndirectIndexed:
                    case Mode.ZeroPageIndirect:
                        Next(Phase.PointerLow);
                        break;
                    default:
                        Next(_operation == Op.Jsr ? Phase.JsrDummy : Phase.OperandHigh);
                        break;
                }
            }

            private void OperandHigh()
            {
                Dynarec.Value value = Read(Load(Cpu6502CompilationConstants.Word.Pc));
                Store(Cpu6502CompilationConstants.Word.Pc, Add(Load(Cpu6502CompilationConstants.Word.Pc), Const(1)));
                Store(Cpu6502CompilationConstants.Word.Base, Pair(Load(Cpu6502CompilationConstants.Word.Low), value));
                if (_cmos && _mode == Mode.NopRepeatedOperand)
                    Complete();
                else if (_operation == Op.Jsr || _operation == Op.Jmp && _mode == Mode.Absolute)
                {
                    Store(Cpu6502CompilationConstants.Word.Pc, Load(Cpu6502CompilationConstants.Word.Base));
                    Complete();
                }
                else if (_mode == Mode.Indirect)
                    Next(Phase.JumpIndirectLow);
                else if (_cmos && _mode == Mode.AbsoluteIndexedIndirect)
                    Next(Phase.JumpIndexed);
                else
                    FinishAddress();
            }
        }
    }
}
