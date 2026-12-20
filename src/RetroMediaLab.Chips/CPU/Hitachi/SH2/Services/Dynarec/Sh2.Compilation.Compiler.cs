using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;
internal sealed partial class Sh2NativeInstructionEmitter
{
    internal Dynarec.IrRegion Compile()
    {
        if (_key.MemoryView != 0 || _key.Continuation != 0 ||
            (Sh2CompilationConstants.Point)(uint)(_key.Mode & Sh2CompilationConstants.PointMask) != Sh2CompilationConstants.Point.Execute ||
            !(TryEmitArithmetic() || TryEmitLogical() || TryEmitTransfers() || TryEmitBranches() || TryEmitSystem()) || !_ended)
            throw new InvalidOperationException(Sh2CompilationConstants.StateError);
        _b.AddDependency(new(Sh2CompilationConstants.CodeSpace, _key.Pc, sizeof(ushort), _opcode));
        return _b.Finish(_entry);
    }
}