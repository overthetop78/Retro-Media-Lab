using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using System.Runtime.CompilerServices;
using System.Threading;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;

internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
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
        if (Volatile.Read(ref _executionRequests) == 0) return true;
        // Keep Stop published until the outer execution returns, including nested calls.
        int requests = Interlocked.And(ref _executionRequests, Sh2ExecutionConstants.Stop);
        if ((requests & Sh2ExecutionConstants.Stop) != 0)
        {
            ExecutionStopped = true;
            return false;
        }
        if ((requests & Sh2ExecutionConstants.Yield) != 0 && Cycles < _executionEnd)
            step((int)(_executionEnd - Cycles));
        return false;
    }

    private bool ConsumeExecutionStop()
    {
        if ((Volatile.Read(ref _executionRequests) & Sh2ExecutionConstants.Stop) == 0) return false;
        ExecutionStopped = true;
        return true;
    }

    internal bool StopBeforeExecution()
    {
        if (!_portableExecuting) ExecutionStopped = false;
        if (!ConsumeExecutionStop()) return false;
        if (!_portableExecuting)
            Interlocked.And(ref _executionRequests, ~Sh2ExecutionConstants.Stop);
        return true;
    }
}
