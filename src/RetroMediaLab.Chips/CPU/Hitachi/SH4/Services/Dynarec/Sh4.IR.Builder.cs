using J = RetroMediaLab.Chips.Common.Dynarec.Jit;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4PortableEmitter
{
    private readonly J.Builder _b;
    private readonly J.Key _key;
    private readonly Sh4RuntimeBlockInfo _block;

    internal Sh4PortableEmitter(J.Key key, Sh4RuntimeBlockInfo block)
    {
        _key = key;
        _block = block;
        _b = new J.Builder(key, checked((int)Sh4ContextLayout.Size));
    }

    private J.Value U(uint value) => _b.Constant(value);
    private J.Value Binary(J.IrOp operation, J.Value first, J.Value second)
        => _b.Binary(operation, first, second, first.Type);
    private J.Value Add(J.Value first, J.Value second) => Binary(J.IrOp.Add, first, second);
    private J.Value Sub(J.Value first, J.Value second) => Binary(J.IrOp.Subtract, first, second);
    private J.Value And(J.Value first, uint bits) => Binary(J.IrOp.And, first, U(bits));
    private J.Value Or(J.Value first, J.Value second) => Binary(J.IrOp.Or, first, second);
    private J.Value Xor(J.Value first, J.Value second) => Binary(J.IrOp.Xor, first, second);
    private J.Value Not(J.Value value) => _b.Unary(J.IrOp.Not, value, value.Type);
    private J.Value Zero(J.Value value) => _b.Binary(J.IrOp.Equal, value, U(0), J.IrType.I32);
    private J.Value NonZero(J.Value value) => _b.Binary(J.IrOp.LessUnsigned, U(0), value, J.IrType.I32);

    private J.Value Read(Sh4ShilParameter parameter, J.IrType type = J.IrType.I32, int lane = 0)
    {
        if (parameter.IsImmediate)
        {
            if (lane != 0 || type != J.IrType.I32)
                throw new InvalidOperationException(Sh4PortableConstants.ParameterError);
            return U(parameter.Immediate);
        }
        if (!parameter.IsRegister || (uint)lane >= (uint)parameter.Count)
            throw new InvalidOperationException(Sh4PortableConstants.ParameterError);
        int offset = checked((int)parameter.GetRegisterOffset() + lane * sizeof(uint));
        return _b.LoadState(offset, type);
    }

    private void Write(Sh4ShilParameter parameter, J.Value value, int lane = 0)
    {
        if (!parameter.IsRegister || (uint)lane >= (uint)parameter.Count)
            throw new InvalidOperationException(Sh4PortableConstants.ParameterError);
        int offset = checked((int)parameter.GetRegisterOffset() + lane * sizeof(uint));
        _b.StoreState(offset, value);
    }

    private J.Value Extend(J.Value value, bool signed)
        => _b.Unary(signed ? J.IrOp.SignExtend : J.IrOp.ZeroExtend, value, J.IrType.I64);
    private J.Value Low(J.Value value) => _b.Unary(J.IrOp.Truncate, value, J.IrType.I32);
    private J.Value High(J.Value value)
        => Low(_b.Binary(J.IrOp.ShiftRight, value, U(Sh4PortableConstants.RegisterBits), J.IrType.I64));
}
