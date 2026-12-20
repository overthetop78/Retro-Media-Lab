using Cpu80186Constants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186Constants;
using Cpu80186JitConstants = RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Constants.Cpu80186JitConstants;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Intel.MCS80x86.Chip80186.Services;

public sealed partial class Cpu80186
{
    private sealed unsafe partial class PortableFrontend
    {
        public Dynarec.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<Dynarec.Slot> arguments, out Dynarec.Slot result)
        {
            result = default;
            long before = _cpu.Cycles;
            try
            {
                switch (helper)
                {
                    case Cpu80186JitConstants.BeforeHelper:
                        result.Low = _cpu.BeginPortable80186();
                        break;
                    case Cpu80186JitConstants.FetchHelper:
                        result.Low = _cpu.Fetch();
                        break;
                    case Cpu80186JitConstants.ReadByteHelper:
                        result.Low = _cpu.ReadMemoryByte((int)(arguments[0].Low & Cpu80186Constants.AddressMask));
                        break;
                    case Cpu80186JitConstants.ReadWordHelper:
                        result.Low = _cpu.ReadMemoryWord((int)(arguments[0].Low & Cpu80186Constants.AddressMask));
                        break;
                    case Cpu80186JitConstants.WriteByteHelper:
                        _cpu.WriteMemoryByte((int)(arguments[0].Low & Cpu80186Constants.AddressMask), (byte)arguments[1].Low);
                        break;
                    case Cpu80186JitConstants.WriteWordHelper:
                        _cpu.WriteMemoryWord((int)(arguments[0].Low & Cpu80186Constants.AddressMask), (ushort)arguments[1].Low);
                        break;
                    case Cpu80186JitConstants.InputByteHelper:
                        result.Low = _cpu.ReadIoByte((ushort)arguments[0].Low);
                        break;
                    case Cpu80186JitConstants.InputWordHelper:
                        result.Low = _cpu.ReadIoWord((ushort)arguments[0].Low);
                        break;
                    case Cpu80186JitConstants.OutputByteHelper:
                        _cpu.WriteIoByte((ushort)arguments[0].Low, (byte)arguments[1].Low);
                        break;
                    case Cpu80186JitConstants.OutputWordHelper:
                        _cpu.WriteIoWord((ushort)arguments[0].Low, (ushort)arguments[1].Low);
                        break;
                    case Cpu80186JitConstants.OutputAccumulatorHelper:
                        _cpu.WriteIoAccumulatorByte((ushort)arguments[0].Low);
                        break;
                    case Cpu80186JitConstants.FlushHelper:
                        _cpu.FlushPrefetch();
                        break;
                    case Cpu80186JitConstants.InterruptHelper:
                        if (arguments[2].Low != 0)
                        {
                            uint[] words = _cpu.Portable80186Words;
                            if (words[(int)Cpu80186JitConstants.Word.ExceptionEntered] == 0)
                            {
                                _cpu.Interrupt((byte)arguments[0].Low, arguments[1].Low != 0);
                                words[(int)Cpu80186JitConstants.Word.ExceptionEntered] = 1;
                            }
                            words[(int)Cpu80186JitConstants.Word.InstructionCycles] = checked((uint)arguments[3].Low);
                            words[(int)Cpu80186JitConstants.Word.Continuation] = (uint)Cpu80186JitConstants.Stage.Exception;
                        }
                        break;
                    case Cpu80186JitConstants.PrefixHelper:
                        _cpu.PrefetchDuringPrefix(checked((int)arguments[0].Low));
                        break;
                    case Cpu80186JitConstants.FinishHelper:
                        _cpu.FinishPortable80186(checked((int)arguments[0].Low));
                        break;
                    case Cpu80186JitConstants.FinishPrefixesHelper:
                        _cpu.FinishPortable80186Prefixes();
                        break;
                    case Cpu80186JitConstants.SynchronizeHelper:
                        break;
                    case Cpu80186JitConstants.StartExecutionHelper:
                        _cpu.PreparePortable80186Execution(arguments[0].Low != 0);
                        break;
                    default:
                        throw new InvalidOperationException(Cpu80186JitConstants.StateError);
                }
                return new(Dynarec.CallbackResult.Completed,
                    checked((uint)(_cpu.Cycles - before)), 0, true);
            }
            finally
            {
                _cpu.ExportPortable80186();
            }
        }
    }
}
