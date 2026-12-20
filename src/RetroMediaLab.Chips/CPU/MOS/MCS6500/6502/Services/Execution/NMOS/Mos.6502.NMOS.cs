using RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums;
using Cpu6502Constants = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Constants.Cpu6502Constants;
using Phase = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502BusPhase;
using Mode = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502AddressMode;
using Op = RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Enums.Cpu6502Operation;

namespace RetroMediaLab.Chips.CPU.MOS.MCS6500.Chip6502.Services;

/// <summary>Séquenceur NMOS sans allocation : une phase conservée par cycle de bus, même pendant RDY.</summary>
public partial class Cpu6502
{
    private Phase _nmosPhase;
    private NmosInstruction _nmosInstruction;
    private byte _nmosFlagsBefore;
    private byte _nmosLow;
    private byte _nmosPointer;
    private byte _nmosData;
    private ushort _nmosAddress;
    private ushort _nmosBase;
    private ushort _nmosVector;
    private bool _nmosHardwareInterrupt;
    private bool _nmosSync;
    private bool _nmosOpcodeHeld;
    private bool _nmosResetHeld;

    public bool AtInstructionBoundary => cmos
        ? _cmosPhase == Phase.Opcode && !_cmosOpcodeHeld
        : _nmosPhase == Phase.Opcode && !_nmosOpcodeHeld;

    private bool _nmosHeldSync;

    private void SetNmosSync(bool asserted)
    {
        if (_nmosSync == asserted) return;
        _nmosSync = asserted;
        if (_publishesSync) bus.SetSync(asserted);
    }

    private void ResetNmosSequence()
    {
        _nmosPhase = Phase.Opcode;
        _nmosOpcodeHeld = false;
        _nmosHardwareInterrupt = false;
        _nmosResetHeld = false;
        SetNmosSync(false);
    }

    private void BeginNmosReset()
    {
        ResetNmosSequence();
        ResetNmiInput();
        ResetOverflowInput();
        _nmiPending = _nmiPrevious = _nmiAccepted = false;
        _irqPending = _irqPrevious = _irqLevel = false;
        _branchIrqSample = _branchNmiSample = null;
        _p |= Unused;
        _nmosPhase = Phase.ResetFirst;
    }

    private void HoldNmosReset()
    {
        _nmosResetHeld = true;
        _nmosOpcodeHeld = false;
        _nmosPhase = Phase.ResetFirst;
        SetNmosSync(false);
    }

    private void StepNmos()
    {
        _nmosHeldSync = false;
        if (_samplesReset && ResetInputActive)
        {
            HoldNmosReset();
            Tick();
            return;
        }
        if (_nmosResetHeld) BeginNmosReset();
        if (_nmosPhase == Phase.Opcode)
        {
            _nmosFlagsBefore = _p;
            if (_nmiAccepted) BeginNmosInterrupt(Cpu6502Constants.NmiVector);
            else if (_irqPending) BeginNmosInterrupt(Cpu6502Constants.IrqVector);
            else _instructionAddress = _pc;
        }
        try
        {
            ExecuteNmosPhase(completeInstruction: true);
        }
        finally
        {
            if (!_nmosHeldSync) SetNmosSync(false);
        }
    }

    private bool ReadNmosCycle(ushort address, out byte value, bool sync = false)
    {
        value = default;
        if (!_clockCyclePrepared)
        {
            SetNmosSync(sync);
            _cyclePins?.PrepareRead(address);
        }
        if (_clockPresentOnly) return false;
        Tick();
        if (_samplesReset && ResetInputActive) { HoldNmosReset(); return false; }
        value = bus.Read(address);
        if (!_samplesReady || ReadyInputHigh) return true;
        _nmosOpcodeHeld |= _nmosPhase == Phase.Opcode;
        _nmosHeldSync = sync;
        return false;
    }

    private bool WriteNmosCycle(ushort address, byte value)
    {
        if (!_clockCyclePrepared)
        {
            SetNmosSync(false);
            _cyclePins?.PrepareWrite(address, value);
        }
        if (_clockPresentOnly) { _busCycleData = value; return false; }
        if (_clockCyclePrepared) value = _busCycleData;
        Tick();
        if (_samplesReset && ResetInputActive) { HoldNmosReset(); return false; }
        // Les écritures NMOS ne sont jamais retenues par RDY.
        // The NMOS 6502 has no DBE pin (the SY6512 is a different device).
        bus.Write(address, value);
        return true;
    }

    private bool ExecuteNmosPhase(bool completeInstruction = false)
    {
        // Step conserve la boucle dans le séquenceur canonique. Clock/PH0 ne
        // demandent qu'une phase ; chaque transfert conserve Tick et ses entrées.
    ExecuteNextPhase:
        byte value = default;
        switch (_nmosPhase)
        {
            case Phase.Opcode:
                if (!ReadNmosCycle(_pc, out value, sync: true)) return false;
                // Une attente sur SYNC laisse les entrées se stabiliser avant d'accepter l'opcode.
                if (_nmosOpcodeHeld && (_nmiPrevious || _irqPrevious && (_p & InterruptDisable) == 0))
                {
                    BeginNmosInterrupt(_nmiPrevious ? Cpu6502Constants.NmiVector : Cpu6502Constants.IrqVector, opcodeRead: true);
                    break;
                }
                _nmosOpcodeHeld = false;
                _pc++;
                _nmosInstruction = NmosInstructions[value];
                _nmosHardwareInterrupt = false;
                _branchIrqSample = _branchNmiSample = null;
                _nmosPhase = _nmosInstruction.FirstPhase;
                break;
            case Phase.OperandLow:
                if (!ReadNmosCycle(_pc, out value)) return false;

                _pc++;
                _nmosLow = _nmosPointer = value;
                switch (_nmosInstruction.Mode)
                {
                    case Mode.Immediate: ApplyNmosRead(value); CompleteNmosInstruction(); break;
                    case Mode.Relative:
                        if (!NmosBranchTaken) CompleteNmosInstruction();
                        else
                        {
                            _branchIrqSample = _irqPrevious && (_p & InterruptDisable) == 0;
                            _branchNmiSample = _nmiPrevious;
                            _nmosPhase = Phase.BranchTaken;
                        }
                        break;
                    case Mode.ZeroPage: _nmosBase = _nmosAddress = value; BeginNmosData(); break;
                    case Mode.ZeroPageX or Mode.ZeroPageY or Mode.IndexedIndirect: _nmosPhase = Phase.ZeroIndex; break;
                    case Mode.IndirectIndexed: _nmosPhase = Phase.PointerLow; break;
                    default: _nmosPhase = _nmosInstruction.Operation == Op.Jsr ? Phase.JsrDummy : Phase.OperandHigh; break;
                }
                break;
            case Phase.OperandHigh:
                if (!ReadNmosCycle(_pc, out value)) return false;

                _pc++;
                _nmosBase = (ushort)(_nmosLow | value << Cpu6502Constants.HighByteShift);
                if (_nmosInstruction.Operation == Op.Jsr || _nmosInstruction.Operation == Op.Jmp && _nmosInstruction.Mode == Mode.Absolute)
                {
                    _pc = _nmosBase;
                    CompleteNmosInstruction();
                }
                else if (_nmosInstruction.Mode == Mode.Indirect) _nmosPhase = Phase.JumpIndirectLow;
                else FinishNmosAddress();
                break;
            case Phase.ZeroIndex:
                if (!ReadNmosCycle(_nmosPointer, out value)) return false;

                _nmosPointer = (byte)(_nmosPointer + NmosIndex);
                if (_nmosInstruction.Mode == Mode.IndexedIndirect) _nmosPhase = Phase.PointerLow;
                else { _nmosAddress = _nmosBase = _nmosPointer; BeginNmosData(); }
                break;
            case Phase.PointerLow:
                if (!ReadNmosCycle(_nmosPointer, out value)) return false;
                _nmosLow = value; _nmosPhase = Phase.PointerHigh; break;
            case Phase.PointerHigh:
                if (!ReadNmosCycle((byte)(_nmosPointer + 1), out value)) return false;
                _nmosBase = (ushort)(_nmosLow | value << Cpu6502Constants.HighByteShift); FinishNmosAddress(); break;
            case Phase.IndexedRead:
                if (!ReadNmosCycle((ushort)((_nmosBase & Cpu6502Constants.PageMask) | (byte)_nmosAddress), out value)) return false;
                BeginNmosData(); break;
            case Phase.Data:
                if (NmosStores)
                {
                    if (!WriteNmosCycle(_nmosAddress, _nmosData)) return false;
                }
                else if (!ReadNmosCycle(_nmosAddress, out value)) return false;

                if (NmosStores) CompleteNmosInstruction();
                else if (NmosModifies) { _nmosData = value; _nmosPhase = Phase.RmwOriginal; }
                else { ApplyNmosRead(value); CompleteNmosInstruction(); }
                break;
            case Phase.RmwOriginal:
                if (!WriteNmosCycle(_nmosAddress, _nmosData)) return false;
                _nmosData = ModifyNmosValue(_nmosData); _nmosPhase = Phase.RmwResult; break;
            case Phase.RmwResult:
                if (!WriteNmosCycle(_nmosAddress, _nmosData)) return false;
                ApplyNmosModified(_nmosData); CompleteNmosInstruction(); break;
            case Phase.Implied:
                if (!ReadNmosCycle(_pc, out value)) return false;

                switch (_nmosInstruction.Operation)
                {
                    case Op.Pha or Op.Php: _nmosPhase = Phase.StackPush; break;
                    case Op.Pla or Op.Plp or Op.Rts or Op.Rti: _nmosPhase = Phase.StackDummy; break;
                    default: ApplyNmosImplied(); CompleteNmosInstruction(); break;
                }
                break;
            case Phase.BranchTaken:
                if (!ReadNmosCycle(_pc, out value)) return false;

                _nmosBase = _pc;
                _pc = (ushort)(_pc + (sbyte)_nmosLow);
                if ((_pc & Cpu6502Constants.PageMask) == (_nmosBase & Cpu6502Constants.PageMask)) CompleteNmosInstruction();
                else _nmosPhase = Phase.BranchCross;
                break;
            case Phase.BranchCross:
                if (!ReadNmosCycle((ushort)((_nmosBase & Cpu6502Constants.PageMask) | (byte)_pc), out value)) return false;

                _branchIrqSample |= _irqPrevious && (_p & InterruptDisable) == 0;
                _branchNmiSample |= _nmiPrevious;
                CompleteNmosInstruction();
                break;
            case Phase.StackPush:
                if (!WriteNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), _nmosInstruction.Operation == Op.Pha ? _a : (byte)(_p | Break | Unused))) return false;
                _s--; CompleteNmosInstruction(); break;
            case Phase.StackDummy:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;

                _s++;
                _nmosPhase = _nmosInstruction.Operation switch { Op.Rti => Phase.PullStatus, Op.Rts => Phase.PullLow, _ => Phase.StackPull };
                break;
            case Phase.StackPull:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;

                if (_nmosInstruction.Operation == Op.Pla) _a = Nz(value);
                else _p = (byte)((value & ~Break) | Unused);
                CompleteNmosInstruction();
                break;
            case Phase.PullStatus:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;
                _p = (byte)((value & ~Break) | Unused); _s++; _nmosPhase = Phase.PullLow; break;
            case Phase.PullLow:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;
                _nmosLow = value; _s++; _nmosPhase = Phase.PullHigh; break;
            case Phase.PullHigh:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;

                _nmosAddress = (ushort)(_nmosLow | value << Cpu6502Constants.HighByteShift);
                if (_nmosInstruction.Operation == Op.Rts) _nmosPhase = Phase.ReturnRead;
                else { _pc = _nmosAddress; CompleteNmosInstruction(); }
                break;
            case Phase.ReturnRead:
                if (!ReadNmosCycle(_nmosAddress, out value)) return false;
                _pc = (ushort)(_nmosAddress + 1); CompleteNmosInstruction(); break;
            case Phase.JsrDummy:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;
                _nmosPhase = Phase.PushHigh; break;
            case Phase.PushHigh:
                if (!WriteNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), (byte)(_pc >> Cpu6502Constants.HighByteShift))) return false;
                _s--; _nmosPhase = Phase.PushLow; break;
            case Phase.PushLow:
                if (!WriteNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), (byte)_pc)) return false;

                _s--;
                _nmosPhase = !_nmosHardwareInterrupt && _nmosInstruction.Operation == Op.Jsr ? Phase.OperandHigh : Phase.PushStatus;
                break;
            case Phase.BrkPadding:
                if (!ReadNmosCycle(_pc, out value)) return false;
                _pc++; _nmosVector = Cpu6502Constants.IrqVector; _nmosPhase = Phase.PushHigh; break;
            case Phase.InterruptOpcode:
                if (!ReadNmosCycle(_pc, out value, sync: true)) return false;
                _nmosPhase = Phase.InterruptDummy; break;
            case Phase.InterruptDummy:
                if (!ReadNmosCycle(_pc, out value)) return false;
                _nmosPhase = Phase.PushHigh; break;
            case Phase.PushStatus:
                if (!WriteNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), (byte)(_nmosHardwareInterrupt ? (_p | Unused) & ~Break : _p | Unused | Break))) return false;

                _s--;
                _p |= InterruptDisable;
                _nmosVector = InterruptVector(_nmosVector, _nmosHardwareInterrupt);
                _nmosPhase = Phase.VectorLow;
                break;
            case Phase.VectorLow:
                if (!ReadNmosCycle(_nmosVector, out value)) return false;
                _nmosLow = value; _nmosPhase = Phase.VectorHigh; break;
            case Phase.VectorHigh:
                if (!ReadNmosCycle((ushort)(_nmosVector + 1), out value)) return false;
                _pc = (ushort)(_nmosLow | value << Cpu6502Constants.HighByteShift); CompleteNmosInstruction(); break;
            case Phase.JumpIndirectLow:
                if (!ReadNmosCycle(_nmosBase, out value)) return false;
                _nmosLow = value; _nmosPhase = Phase.JumpIndirectHigh; break;
            case Phase.JumpIndirectHigh:
                if (!ReadNmosCycle((ushort)((_nmosBase & Cpu6502Constants.PageMask) | (byte)(_nmosBase + 1)), out value)) return false;
                _pc = (ushort)(_nmosLow | value << Cpu6502Constants.HighByteShift); CompleteNmosInstruction(); break;
            case Phase.JamOperand:
                if (!ReadNmosCycle(_pc, out value)) return false;
                _nmosPhase = Phase.JamHigh; break;
            case Phase.JamHigh:
                if (!ReadNmosCycle(Cpu6502Constants.JamBusAddress, out value)) return false;
                _nmosPhase = Phase.JamLowFirst; break;
            case Phase.JamLowFirst:
                if (!ReadNmosCycle(Cpu6502Constants.IrqVector, out value)) return false;
                _nmosPhase = Phase.JamLowSecond; break;
            case Phase.JamLowSecond:
                if (!ReadNmosCycle(Cpu6502Constants.IrqVector, out value)) return false;
                CompleteNmosInstruction(Phase.Jammed); break;
            case Phase.Jammed:
                if (!ReadNmosCycle(Cpu6502Constants.JamBusAddress, out value)) return false;
                break;
            case Phase.ResetFirst:
                if (!ReadNmosCycle(_pc, out value)) return false;
                _nmosPhase = Phase.ResetSecond; break;
            case Phase.ResetSecond:
                if (!ReadNmosCycle(_pc, out value)) return false;
                _nmosPhase = Phase.ResetStackFirst; break;
            case Phase.ResetStackFirst:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;
                _s--; _nmosPhase = Phase.ResetStackSecond; break;
            case Phase.ResetStackSecond:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;
                _s--; _nmosPhase = Phase.ResetStackThird; break;
            case Phase.ResetStackThird:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.StackBase | _s), out value)) return false;
                _s--; _p |= InterruptDisable; _nmosPhase = Phase.ResetVectorLow; break;
            case Phase.ResetVectorLow:
                if (!ReadNmosCycle(Cpu6502Constants.ResetVector, out value)) return false;
                _nmosLow = value; _nmosPhase = Phase.ResetVectorHigh; break;
            case Phase.ResetVectorHigh:
                if (!ReadNmosCycle((ushort)(Cpu6502Constants.ResetVector + 1), out value)) return false;

                _pc = (ushort)(_nmosLow | value << Cpu6502Constants.HighByteShift);
                _irqPending = false;
                _nmiAccepted = _nmiPrevious;
                _nmosPhase = Phase.Opcode;
                break;
            default: throw new InvalidOperationException(nameof(_nmosPhase));
        }
        if (completeInstruction && _nmosPhase is not (Phase.Opcode or Phase.Jammed)) goto ExecuteNextPhase;
        return true;
    }

    private void BeginNmosInterrupt(ushort vector, bool opcodeRead = false)
    {
        if (vector == Cpu6502Constants.NmiVector) _nmiPending = _nmiAccepted = false;
        _irqPending = false;
        _nmosHardwareInterrupt = true;
        _nmosVector = vector;
        _nmosOpcodeHeld = false;
        _branchIrqSample = _branchNmiSample = null;
        _nmosPhase = opcodeRead ? Phase.InterruptDummy : Phase.InterruptOpcode;
    }

    private void CompleteNmosInstruction(Phase next = Phase.Opcode)
    {
        _p |= Unused;
        var flags = !_nmosHardwareInterrupt && _nmosInstruction.Operation is Op.Cli or Op.Sei or Op.Plp ? _nmosFlagsBefore : _p;
        _irqPending = _branchIrqSample ?? (_irqPrevious && (flags & InterruptDisable) == 0);
        _nmiAccepted = _branchNmiSample ?? _nmiPrevious;
        _nmosPhase = next;
    }

    private byte NmosIndex => _nmosInstruction.Mode switch
    {
        Mode.ZeroPageX or Mode.AbsoluteX or Mode.IndexedIndirect => _x,
        Mode.ZeroPageY or Mode.AbsoluteY or Mode.IndirectIndexed => _y,
        _ => 0
    };

    private bool NmosStores => _nmosInstruction.Stores;
    private bool NmosModifies => _nmosInstruction.Modifies;

    private void FinishNmosAddress()
    {
        _nmosAddress = (ushort)(_nmosBase + (_nmosInstruction.Mode == Mode.IndexedIndirect ? 0 : NmosIndex));
        if (_nmosInstruction.Mode is Mode.AbsoluteX or Mode.AbsoluteY or Mode.IndirectIndexed &&
            (NmosStores || NmosModifies || (_nmosAddress & Cpu6502Constants.PageMask) != (_nmosBase & Cpu6502Constants.PageMask)))
            _nmosPhase = Phase.IndexedRead;
        else BeginNmosData();
    }

    private void BeginNmosData()
    {
        if (NmosStores)
        {
            if (_nmosInstruction.Operation == Op.Tas) _s = (byte)(_a & _x);
            _nmosData = _nmosInstruction.Operation switch
            {
                Op.Sta => _a,
                Op.Stx => _x,
                Op.Sty => _y,
                Op.Sax => (byte)(_a & _x),
                Op.Shx => (byte)(_x & ((_nmosBase >> Cpu6502Constants.HighByteShift) + 1)),
                Op.Shy => (byte)(_y & ((_nmosBase >> Cpu6502Constants.HighByteShift) + 1)),
                _ => (byte)(_a & _x & ((_nmosBase >> Cpu6502Constants.HighByteShift) + 1))
            };
            if (_nmosInstruction.Operation is Op.Shx or Op.Shy or Op.Ahx or Op.Tas &&
                (_nmosAddress & Cpu6502Constants.PageMask) != (_nmosBase & Cpu6502Constants.PageMask))
                _nmosAddress = (ushort)((_nmosData << Cpu6502Constants.HighByteShift) | (byte)_nmosAddress);
        }
        _nmosPhase = Phase.Data;
    }
}
