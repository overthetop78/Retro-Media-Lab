using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using Z80BusCompilationConstants = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Services;

public sealed partial class CpuZ80
{
    private sealed partial class BusInstructionEmitter
    {
        internal Dynarec.IrRegion Compile()
        {
            switch ((Z80BusCompilationConstants.Point)(byte)_key.Mode)
            {
                case Z80BusCompilationConstants.Point.DecodeBase: EmitBase(); break;
                case Z80BusCompilationConstants.Point.DecodeEd: EmitEd(); break;
                case Z80BusCompilationConstants.Point.DecodeCb: EmitCb(); break;
                case Z80BusCompilationConstants.Point.DecodeIndexedCb: EmitIndexedCb(); break;
                case Z80BusCompilationConstants.Point.BusCompleted: EmitBusCompleted(); break;
                case Z80BusCompilationConstants.Point.InternalCompleted: EmitInternalCompleted(); break;
                default: throw new InvalidOperationException(Z80BusCompilationConstants.StateError);
            }
            Call(Z80BusCompilationConstants.Helper.Finish);
            _b.Effect(Dynarec.IrOp.ChargeCycles, Dynarec.Value.None, Dynarec.Value.None, Dynarec.Value.None,
                immediate: Z80BusCompilationConstants.ContinuationBudget);
            _b.Exit(Dynarec.ExitReason.Stop, _b.AddExit(new(0, 0, 0, 0), [], true,
            [
                new(Dynarec.LocationField.Pc, Unary(Dynarec.IrOp.ZeroExtend,
                    Load(Z80BusCompilationConstants.Word.PC), Dynarec.DataType.I64)),
                new(Dynarec.LocationField.Mode, LoadWide(Z80BusCompilationConstants.ModeOffset)),
                new(Dynarec.LocationField.Variant, LoadWide(Z80BusCompilationConstants.VariantOffset))
            ]));
            _b.AddDependency(new(Z80BusCompilationConstants.CodeSpace, _key.Pc, 1, _key.Mode));
            return _b.Finish(_entry);
        }
    }
}
