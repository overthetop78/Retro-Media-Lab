using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

public partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool CompleteInstruction()
    {
        switch (_branch)
        {
            case 0: PC = unchecked(PC + 2); break;
            case 1: PC = unchecked(PC + 2); _branch = 2; break;
            case 2: PC = PPC; _branch = 0; break;
        }
        if (!_yield) return true;
        _yield = false; if (Cycles < _executionEnd) step((int)(_executionEnd - Cycles));
        return false;
    }
}
