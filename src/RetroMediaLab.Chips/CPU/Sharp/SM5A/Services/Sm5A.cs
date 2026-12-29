using RetroMediaLab.Chips.CPU.Sharp.SM5A.Constants;
using RetroMediaLab.Chips.CPU.Sharp.SM5A.Interfaces;

namespace RetroMediaLab.Chips.CPU.Sharp.SM5A.Services;

/// <summary>MCU Sharp SM5A : CPU quatre bits, ROM/RAM internes, diviseur, pilote LCD et sorties R.</summary>
/// <remarks>Jeu d'instructions et raccordements internes adaptés des références MAME de hap, BSD-3-Clause.</remarks>
public sealed partial class Sm5A
{
    public const int ClockHz = Sm5AConstants.OscillatorHz;
    public Sm5A(ReadOnlySpan<byte> program, ISm5APins pins)
    {
        if (program.Length != Sm5AConstants.ProgramSize) throw new ArgumentException(nameof(program));
        _pins = pins ?? throw new ArgumentNullException(nameof(pins));
        _rom = program.ToArray();
        Reset();
    }
    public void SetWakeup(bool active) => _externalWakeup = active;
    public ushort ProgramCounter => _pc;
    public ulong InstructionCount { get; private set; }
    public uint IllegalInstructionCount { get; private set; }
    public void Reset()
    {
        _skip = _halted = _subroutine = false;
        _opcode = 0; _pc = Sm5AConstants.ResetVector; _stack = _pc;
        _bp = 1; _cb = 0; _gamma = 1; _divider &= 0x3f;
        _r = 15; _rOutput = 0; _instructionTicks = _lcdTicks = 0;
        _pins.WriteR(0);
    }
    public void Advance(int oscillatorTicks)
    {
        if (oscillatorTicks < 0) throw new ArgumentOutOfRangeException(nameof(oscillatorTicks));
        for (var tick = 0; tick < oscillatorTicks; tick++)
        {
            _divider = (_divider + 1) & Sm5AConstants.DividerMask;
            if (_divider == 0) _gamma = 1;
            if (++_lcdTicks == Sm5AConstants.LcdPeriodTicks) { _lcdTicks = 0; UpdateLcd(); }
            if (_instructionTicks > 0) { _instructionTicks--; continue; }
            if (_halted)
            {
                if (!_externalWakeup && _gamma == 0) continue;
                _halted = false; _cb = 0; _pc = 0;
                _instructionTicks = Sm5AConstants.InstructionTicks - 1;
                continue;
            }
            var cycles = ExecuteNext();
            _instructionTicks = cycles * Sm5AConstants.InstructionTicks - 1;
        }
    }
    private byte Fetch()
    {
        var address = _pc;
        if (address >= 0x700) address = (ushort)(0x700 | address & 0x3f);
        var value = _rom[address];
        var feed = ((_pc ^ _pc >> 1) & 1) == 0 ? 0x20 : 0;
        _pc = (ushort)((_pc & ~0x3f) | feed | (_pc >> 1 & 0x1f));
        return value;
    }
    private int RamIndex => Math.Min(_bm & 7, 4) * 13 + Math.Min(_bl & 15, 12);
    private int ReadRam() => _ram[RamIndex];
    private void WriteRam(int value) => _ram[RamIndex] = (byte)(value & 15);
    private void Branch(int upper, int middle, int lower) => _pc = (ushort)(((upper << 10) | (middle << 6 & 0x3c0) | (lower & 0x3f)) & Sm5AConstants.ProgramMask);
    private void SetR()
    {
        var value = ~_r & 15;
        if (value == _rOutput) return;
        _rOutput = value; _pins.WriteR((byte)value);
    }
    private void UpdateLcd()
    {
        for (var group = 0; group < _outputs.Length; group++)
        {
            _pins.WriteLcd(group * 2, (byte)((_bp & 1) != 0 ? _outputs[group] : 0));
            _pins.WriteLcd(group * 2 + 1, (byte)((_bp & 1) != 0 ? _shift[group] : 0));
        }
    }
}
