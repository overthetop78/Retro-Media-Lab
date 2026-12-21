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
            Store(Z80BusCompilationConstants.Word.Point, (uint)Z80BusCompilationConstants.Point.Complete);
            Dynarec.Value mode = _b.Constant(Dynarec.DataType.I64, (uint)Z80BusCompilationConstants.Point.Complete);
            AddMode(Load(Z80BusCompilationConstants.Word.Flow), Z80BusCompilationConstants.FlowShift);
            AddMode(Load(Z80BusCompilationConstants.Word.Opcode), Z80BusCompilationConstants.OpcodeShift);
            AddMode(Load(Z80BusCompilationConstants.Word.Index), Z80BusCompilationConstants.IndexShift);
            AddMode(Load(Z80BusCompilationConstants.Word.Operation), Z80BusCompilationConstants.OperationShift);
            AddMode(Load(Z80BusCompilationConstants.Word.RegisterCode), Z80BusCompilationConstants.RegisterShift);
            AddMode(Load(Z80BusCompilationConstants.Word.PairCode), Z80BusCompilationConstants.PairShift);
            Dynarec.Value interruptKey = Or(Load(Z80BusCompilationConstants.Word.InterruptMode),
                Choose(NonZero(Load(Z80BusCompilationConstants.Word.InterruptSequence)),
                    C(Z80BusCompilationConstants.InterruptSequenceFlag), C(0)));
            AddMode(interruptKey, Z80BusCompilationConstants.InterruptShift);
            _b.Effect(Dynarec.IrOp.StoreState, mode, Dynarec.Value.None, Dynarec.Value.None,
                auxiliary: Field(Z80BusCompilationConstants.ModeOffset));

            void AddMode(Dynarec.Value value, int shift)
            {
                Dynarec.Value wide = Unary(Dynarec.IrOp.ZeroExtend, value, Dynarec.DataType.I64);
                wide = _b.Emit(Dynarec.IrOp.ShiftLeft, Dynarec.DataType.I64, wide, C(checked((uint)shift)));
                mode = _b.Emit(Dynarec.IrOp.Or, Dynarec.DataType.I64, mode, wide);
            }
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
