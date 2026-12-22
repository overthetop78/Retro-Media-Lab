using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private int _operationIndex = -1;
    private readonly Dictionary<int, int> _memorySuccessExits = [];

    private int ResumeExit(int kind, Dynarec.Value result, Dynarec.Value? publishedPc = null)
    {
        if (_operationIndex < 0) return _b.AddExit(_root, [], true);
        uint token = checked((uint)(_operationIndex * Sh4CompilationConstants.ResumeKinds + kind + 1));
        var saved = new List<Dynarec.StateBinding>();
        if (!result.IsNone)
            saved.Add(new(Field(result.Type == Dynarec.DataType.I64 ? Sh4CompilationConstants.ResumeWideOffset
                : Sh4CompilationConstants.ResumeWordOffset, result.Type), result));
        if (publishedPc is { } pc)
            saved.Add(new(Field((int)Sh4ContextLayout.Pc, Dynarec.DataType.I32), pc));
        return _b.AddExit(new(_root.Pc, _key.Mode, _key.Variant, _recipe, token), saved.ToArray(), true);
    }

    private Dynarec.IrRegion FinishRegion()
    {
        Dynarec.IrRegion region = _b.Finish(_entry);
        if (_memorySuccessExits.Count == 0) return region;
        var blocks = new Dynarec.IrBlock[region.Blocks.Length];
        for (int index = 0; index < blocks.Length; index++)
        {
            Dynarec.IrBlock block = region.Blocks[index];
            Dynarec.IrInstruction[] instructions = block.Instructions.ToArray();
            for (int position = 0; position < instructions.Length; position++)
            {
                Dynarec.IrInstruction instruction = instructions[position];
                if (instruction.Op == Dynarec.IrOp.LoadMemory &&
                    _memorySuccessExits.TryGetValue(instruction.Result.Id, out int exit))
                    instructions[position] = instruction with { High = checked((ulong)exit) };
            }
            blocks[index] = new(block.Id, block.Phis, instructions, block.Terminal);
        }
        return new(region.Identity, region.Location, region.StateBytes, region.Entry,
            blocks, region.Types, region.Fields, region.Accesses, region.Exits, region.Dependencies, region.Calls);
    }

    private bool CompleteResumedOperation(Sh4ShilOpcode op, int kind)
    {
        if (kind == Sh4CompilationConstants.ResumeProtectedFloating)
        {
            EmitProtectedFloating(op);
            return false;
        }
        if (kind == Sh4CompilationConstants.ResumeWrite) return false;
        if (kind == Sh4CompilationConstants.ResumeReadWord)
        {
            Write(op.Destination, LoadState(Sh4CompilationConstants.ResumeWordOffset, Dynarec.DataType.I32));
            return false;
        }
        if (kind == Sh4CompilationConstants.ResumeReadWide)
        {
            Dynarec.Value value = LoadState(Sh4CompilationConstants.ResumeWideOffset, Dynarec.DataType.I64);
            Write(op.Destination, Low(value), 0);
            Write(op.Destination, High(value), 1);
            return false;
        }
        switch ((Sh4CompilationConstants.Helper)kind)
        {
            case Sh4CompilationConstants.Helper.FloatProtected:
            case Sh4CompilationConstants.Helper.FloatCommit32:
            case Sh4CompilationConstants.Helper.FloatCommit64:
            case Sh4CompilationConstants.Helper.Fallback:
                Guard(NonZero(LoadState(Sh4CompilationConstants.ResumeWordOffset, Dynarec.DataType.I32)),
                    ContextWord(Sh4ContextLayout.Pc), Dynarec.ExitReason.Stop, _instructionCycles);
                break;
            case Sh4CompilationConstants.Helper.FloatConvert:
            case Sh4CompilationConstants.Helper.FloatInnerProduct:
            case Sh4CompilationConstants.Helper.FloatFusedMultiplyAdd:
                Write(op.Destination, LoadState(Sh4CompilationConstants.ResumeWordOffset, Dynarec.DataType.I32));
                break;
            case Sh4CompilationConstants.Helper.SyncSr:
            case Sh4CompilationConstants.Helper.SyncFpscr:
            case Sh4CompilationConstants.Helper.Prefetch:
            case Sh4CompilationConstants.Helper.Debug1:
            case Sh4CompilationConstants.Helper.Debug3:
            case Sh4CompilationConstants.Helper.FloatTransform:
                break;
            case Sh4CompilationConstants.Helper.Illegal:
            case Sh4CompilationConstants.Helper.RaiseException:
                Charge(_instructionCycles);
                _b.Exit(Dynarec.ExitReason.Stop, Destination(ContextWord(Sh4ContextLayout.Pc)));
                return true;
            default:
                throw new InvalidOperationException(Sh4CompilationConstants.StateError);
        }
        return false;
    }
}
