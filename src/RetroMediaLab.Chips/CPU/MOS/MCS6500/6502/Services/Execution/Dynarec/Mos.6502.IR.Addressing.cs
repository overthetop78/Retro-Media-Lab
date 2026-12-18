using N = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502JitConstants;
using C = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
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
            private J.Value Index() => _mode switch
            {
                Mode.ZeroPageX or Mode.AbsoluteX or Mode.IndexedIndirect or Mode.AbsoluteIndexedIndirect
                    => Load(N.Word.X),
                Mode.ZeroPageY or Mode.AbsoluteY or Mode.IndirectIndexed => Load(N.Word.Y),
                _ => Const(0)
            };

            private J.Value PageCrossing()
                => NotBool(Equal(And(Load(N.Word.Base), C.PageMask),
                    And(Load(N.Word.Address), C.PageMask)));

            private J.Value StackAddress() => Or(Const(C.StackBase), Load(N.Word.S));
            private J.Value Pair(J.Value low, J.Value high)
                => Or(low, ShiftLeft(high, C.HighByteShift));

            private void BeginData()
            {
                if (_stores)
                {
                    J.Value value;
                    if (_cmos)
                    {
                        value = _operation switch
                        {
                            Op.Sta => Load(N.Word.A),
                            Op.Stx => Load(N.Word.X),
                            Op.Sty => Load(N.Word.Y),
                            _ => Const(0)
                        };
                    }
                    else
                    {
                        if (_operation == Op.Tas)
                            Store(N.Word.S, And(Load(N.Word.A), Load(N.Word.X)));
                        J.Value high = Add(ShiftRight(Load(N.Word.Base), C.HighByteShift), Const(1));
                        value = _operation switch
                        {
                            Op.Sta => Load(N.Word.A),
                            Op.Stx => Load(N.Word.X),
                            Op.Sty => Load(N.Word.Y),
                            Op.Sax => And(Load(N.Word.A), Load(N.Word.X)),
                            Op.Shx => And(Load(N.Word.X), high),
                            Op.Shy => And(Load(N.Word.Y), high),
                            _ => And(And(Load(N.Word.A), Load(N.Word.X)), high)
                        };
                    }
                    Store(N.Word.Data, value);
                    if (!_cmos && _operation is Op.Shx or Op.Shy or Op.Ahx or Op.Tas)
                    {
                        J.Value address = _b.Choose(PageCrossing(),
                            Pair(Byte(Load(N.Word.Address)), Load(N.Word.Data)), Load(N.Word.Address));
                        Store(N.Word.Address, address);
                    }
                }
                Next(Phase.Data);
            }

            private void FinishAddress()
            {
                J.Value index = _mode == Mode.IndexedIndirect ? Const(0) : Index();
                Store(N.Word.Address, Add(Load(N.Word.Base), index));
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

            private void FinishRead(J.Value value)
            {
                if (_cmos && _decimalMode && _operation is Op.Adc or Op.Sbc)
                {
                    Store(N.Word.Data, value);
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
                J.Value value = Read(Load(N.Word.Pc));
                Store(N.Word.Pc, Add(Load(N.Word.Pc), Const(1)));
                Store(N.Word.Low, value);
                Store(N.Word.Pointer, value);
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
                        if (_repeated == N.CmosLongNopRepeatedCycles) Next(Phase.OperandHigh);
                        else Complete();
                        break;
                    case Mode.Relative:
                        J.Value taken = BranchTaken();
                        Next(taken, Phase.BranchTaken, Phase.Opcode);
                        if (!_cmos)
                            Call(N.BranchSampleHelper, [taken, Const(0)]);
                        Complete(NotBool(taken));
                        break;
                    case Mode.ZeroPage:
                        Store(N.Word.Address, value);
                        Store(N.Word.Base, value);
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
                J.Value value = Read(Load(N.Word.Pc));
                Store(N.Word.Pc, Add(Load(N.Word.Pc), Const(1)));
                Store(N.Word.Base, Pair(Load(N.Word.Low), value));
                if (_cmos && _mode == Mode.NopRepeatedOperand)
                    Complete();
                else if (_operation == Op.Jsr || _operation == Op.Jmp && _mode == Mode.Absolute)
                {
                    Store(N.Word.Pc, Load(N.Word.Base));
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
