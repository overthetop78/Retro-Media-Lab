using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Constants;
using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Contracts;
using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Interfaces;
using RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Tables;

namespace RetroMediaLab.Chips.CPU.Mitsubishi.M58710S.Services;

/// <summary>Interpréteur du jeu d’instructions 8080A du Mitsubishi M58710S. Aucun périphérique n’est possédé par le CPU.</summary>
public sealed partial class M58710S
{
    public M58710S(IM58710SBus bus) { _bus = bus ?? throw new ArgumentNullException(nameof(bus)); Reset(); }
    public void Reset()
    {
        _a = _b = _c = _d = _e = _h = _l = _enableDelay = 0;
        _flags = M58710SConstants.Reserved; _pc = _sp = 0;
        _halted = _interruptEnabled = _interruptLine = false; _interruptInstruction = 0xff;
    }
    public void SetInterruptLine(bool asserted, byte instruction = 0xff) { _interruptLine = asserted; _interruptInstruction = instruction; }
    public M58710SContext CaptureContext() => new(_a, _b, _c, _d, _e, _h, _l, _flags,
        _pc, _sp, _halted, _interruptEnabled, _enableDelay, _interruptLine, _interruptInstruction);
    public void RestoreContext(in M58710SContext state)
    {
        _a = state.A; _b = state.B; _c = state.C; _d = state.D; _e = state.E; _h = state.H; _l = state.L;
        _flags = (byte)((state.Flags & M58710SConstants.FlagMask) | M58710SConstants.Reserved);
        _pc = state.ProgramCounter; _sp = state.StackPointer; _halted = state.Halted;
        _interruptEnabled = state.InterruptEnabled; _enableDelay = state.EnableDelay;
        _interruptLine = state.InterruptLine; _interruptInstruction = state.InterruptInstruction;
    }
    public int Step()
    {
        if (_interruptLine && _interruptEnabled && _enableDelay == 0)
        {
            _halted = _interruptEnabled = _interruptLine = false;
            return M58710STables.Cycles[_interruptInstruction] + Execute(_interruptInstruction);
        }
        if (_halted) return M58710SConstants.HaltCycles;
        var opcode = Fetch();
        var cycles = M58710STables.Cycles[opcode] + Execute(opcode);
        if (_enableDelay > 0) _enableDelay--;
        return cycles;
    }
    public int Run(int cycleBudget)
    {
        var elapsed = 0;
        while (elapsed < cycleBudget) elapsed += Step();
        return elapsed;
    }
    private byte Fetch() => _bus.ReadMemory(_pc++);
    private ushort FetchWord() { var low = Fetch(); return (ushort)(low | Fetch() << 8); }
    private void Push(ushort value) { _bus.WriteMemory(--_sp, (byte)(value >> 8)); _bus.WriteMemory(--_sp, (byte)value); }
    private ushort Pop() { var low = _bus.ReadMemory(_sp++); return (ushort)(low | _bus.ReadMemory(_sp++) << 8); }
    private byte ReadRegister(int register) => register switch { 0 => _b, 1 => _c, 2 => _d, 3 => _e, 4 => _h, 5 => _l, 6 => _bus.ReadMemory(Hl), _ => _a };
    private void WriteRegister(int register, byte value)
    {
        switch (register) { case 0: _b = value; break; case 1: _c = value; break; case 2: _d = value; break;
            case 3: _e = value; break; case 4: _h = value; break; case 5: _l = value; break;
            case 6: _bus.WriteMemory(Hl, value); break; default: _a = value; break; }
    }
    private ushort ReadPair(int pair) => pair switch { 0 => Bc, 1 => De, 2 => Hl, _ => _sp };
    private void WritePair(int pair, ushort value) { switch (pair) { case 0: Bc = value; break; case 1: De = value; break; case 2: Hl = value; break; default: _sp = value; break; } }
    private bool Condition(int condition) => condition switch
    {
        0 => (_flags & M58710SConstants.Zero) == 0, 1 => (_flags & M58710SConstants.Zero) != 0,
        2 => (_flags & M58710SConstants.Carry) == 0, 3 => (_flags & M58710SConstants.Carry) != 0,
        4 => (_flags & M58710SConstants.Parity) == 0, 5 => (_flags & M58710SConstants.Parity) != 0,
        6 => (_flags & M58710SConstants.Sign) == 0, _ => (_flags & M58710SConstants.Sign) != 0
    };
}
