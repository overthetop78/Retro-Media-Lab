using Contracts = RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;
using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Common;
internal partial class Sh2<TBus> where TBus : Contracts.ISh2Bus
{
    private sealed partial class PortableInstructionEmitter
    {
        internal Dynarec.IrRegion Compile()
        {
            if (_key.MemoryView != 0 || _key.Continuation != 0 ||
                (Sh2CompilationConstants.Point)(uint)(_key.Mode & Sh2CompilationConstants.PointMask) != Sh2CompilationConstants.Point.Execute ||
                !(TryEmitArithmetic() || TryEmitLogical() || TryEmitTransfers() || TryEmitControlTransfers() || TryEmitControl()) || !_ended)
                throw new InvalidOperationException(Sh2CompilationConstants.StateError);
            _b.AddDependency(new(Sh2CompilationConstants.CodeSpace, _key.Pc, sizeof(ushort), _opcode));
            return _b.Finish(_entry);
        }
    }
}