using RetroMediaLab.Chips.CPU.Sharp.SM5A.Constants;
using RetroMediaLab.Chips.CPU.Sharp.SM5A.Interfaces;

namespace RetroMediaLab.Chips.CPU.Sharp.SM5A.Services;

public sealed partial class Sm5A
{
    private readonly ISm5APins _pins;
    private readonly byte[] _rom, _ram = new byte[Sm5AConstants.RamWords];
    private readonly byte[] _outputs = new byte[Sm5AConstants.OutputGroups], _shift = new byte[Sm5AConstants.OutputGroups];
    private ushort _pc, _stack, _opcode;
    private int _acc, _bl, _bm, _carry, _bp, _mx, _cb, _r = 15, _rOutput, _divider, _gamma;
    private int _instructionTicks, _lcdTicks;
    private bool _skip, _halted, _subroutine, _externalWakeup;
}
