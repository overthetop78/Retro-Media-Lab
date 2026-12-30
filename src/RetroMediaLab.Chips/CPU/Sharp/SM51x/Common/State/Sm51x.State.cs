using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Contracts;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Enums;
using RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Interfaces;

namespace RetroMediaLab.Chips.CPU.Sharp.SM51x.Common.Services;

internal sealed partial class Sm51xCore
{
    private readonly Sm51xModel _model;
    private readonly Sm51xFixedProgram _program;
    private readonly ISm51xPins _pins;
    private readonly int _rMask;
    private readonly byte[] _ram = new byte[128];
    private int _pc, _accumulator, _bank, _cell, _bankMask, _carry;
    private int _return0, _return1, _clockDivisor, _pendingTicks;
    private int _divider, _lcdTicks, _scan, _sOutput, _backplate, _lcdL, _lcdX, _blink;
    private int _r, _rOutput, _melodyAddress, _melodyStep, _melodyDuty, _melodyCount;
    private bool _skip, _previousLoad, _halted, _wake, _secondPending, _bleeder;
    private bool _melodyEnabled, _melodyEnded, _waking, _advancing;
    internal ulong InstructionCount { get; private set; }
    internal uint IllegalInstructionCount { get; private set; }
    internal ushort ProgramCounter => (ushort)_pc;
}
