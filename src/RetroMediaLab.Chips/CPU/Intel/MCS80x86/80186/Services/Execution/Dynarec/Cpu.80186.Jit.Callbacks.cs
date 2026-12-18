using C = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using N = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
        {
            result = default;
            long before = _cpu.Cycles;
            try
            {
                switch (helper)
                {
                    case N.BeforeHelper:
                        result.Low = _cpu.BeginPortable80186();
                        break;
                    case N.FetchHelper:
                        result.Low = _cpu.Fetch();
                        break;
                    case N.ReadByteHelper:
                        result.Low = _cpu.ReadMemoryByte((int)(arguments[0].Low & C.AddressMask));
                        break;
                    case N.ReadWordHelper:
                        result.Low = _cpu.ReadMemoryWord((int)(arguments[0].Low & C.AddressMask));
                        break;
                    case N.WriteByteHelper:
                        _cpu.WriteMemoryByte((int)(arguments[0].Low & C.AddressMask), (byte)arguments[1].Low);
                        break;
                    case N.WriteWordHelper:
                        _cpu.WriteMemoryWord((int)(arguments[0].Low & C.AddressMask), (ushort)arguments[1].Low);
                        break;
                    case N.InputByteHelper:
                        result.Low = _cpu.ReadIoByte((ushort)arguments[0].Low);
                        break;
                    case N.InputWordHelper:
                        result.Low = _cpu.ReadIoWord((ushort)arguments[0].Low);
                        break;
                    case N.OutputByteHelper:
                        _cpu.WriteIoByte((ushort)arguments[0].Low, (byte)arguments[1].Low);
                        break;
                    case N.OutputWordHelper:
                        _cpu.WriteIoWord((ushort)arguments[0].Low, (ushort)arguments[1].Low);
                        break;
                    case N.OutputAccumulatorHelper:
                        _cpu.WriteIoAccumulatorByte((ushort)arguments[0].Low);
                        break;
                    case N.FlushHelper:
                        _cpu.FlushPrefetch();
                        break;
                    case N.InterruptHelper:
                        if (arguments[2].Low != 0)
                        {
                            uint[] words = _cpu.Portable80186Words;
                            if (words[(int)N.Word.ExceptionEntered] == 0)
                            {
                                _cpu.Interrupt((byte)arguments[0].Low, arguments[1].Low != 0);
                                words[(int)N.Word.ExceptionEntered] = 1;
                            }
                            words[(int)N.Word.InstructionCycles] = checked((uint)arguments[3].Low);
                            words[(int)N.Word.Continuation] = (uint)N.Stage.Exception;
                        }
                        break;
                    case N.PrefixHelper:
                        _cpu.PrefetchDuringPrefix(checked((int)arguments[0].Low));
                        break;
                    case N.FinishHelper:
                        _cpu.FinishPortable80186(checked((int)arguments[0].Low));
                        break;
                    case N.FinishPrefixesHelper:
                        _cpu.FinishPortable80186Prefixes();
                        break;
                    case N.SynchronizeHelper:
                        break;
                    case N.StartExecutionHelper:
                        _cpu.PreparePortable80186Execution(arguments[0].Low != 0);
                        break;
                    default:
                        throw new InvalidOperationException(N.StateError);
                }
                return new(J.CallbackResult.Completed,
                    checked((uint)(_cpu.Cycles - before)), 0, true);
            }
            finally
            {
                _cpu.ExportPortable80186();
            }
        }
    }
}
