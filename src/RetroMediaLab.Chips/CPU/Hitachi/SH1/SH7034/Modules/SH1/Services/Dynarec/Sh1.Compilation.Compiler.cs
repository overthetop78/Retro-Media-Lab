using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH1.SH7034.Modules.SH1;
internal sealed partial class Sh1NativeInstructionEmitter
{
    internal Dynarec.IrRegion Compile()
    {
        if (_key.MemoryView != 0 || _key.Continuation != 0 ||
            (Sh1CompilationConstants.Point)(uint)(_key.Mode & Sh1CompilationConstants.PointMask) != Sh1CompilationConstants.Point.Execute ||
            !(TryEmitArithmetic() || TryEmitLogical() || TryEmitTransfers() || TryEmitBranches() || TryEmitSystem()) || !_ended)
            throw new InvalidOperationException(Sh1CompilationConstants.StateError);
        _b.AddDependency(new(Sh1CompilationConstants.CodeSpace, _key.Pc, sizeof(ushort), _opcode));
        return _b.Finish(_entry);
    }
}