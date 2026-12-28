using Sh4CompilationConstants = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4CompilationConstants;
using static RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4ShilOperation;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private ReadOnlySpan<float> FloatingView(uint offset, int count)
    {
        uint bytes = checked((uint)count * sizeof(float));
        uint relative = unchecked(offset - Sh4ContextLayout.ExtendedFloatingRegisters);
        const uint bankBytes = Sh4ContextLayout.GeneralRegisters - Sh4ContextLayout.ExtendedFloatingRegisters;
        if ((offset & (sizeof(float) - 1)) != 0 || relative > bankBytes ||
            bytes > bankBytes - relative)
            throw new InvalidOperationException(Sh4CompilationConstants.ParameterError);
        return new ReadOnlySpan<float>((void*)(_context.NativeAddress + offset), count);
    }

    private static uint ConvertFloating(uint kind, uint bits)
    {
        return (Sh4ShilOperation)kind switch
        {
            shop_cvt_f2i_t => Sh4ShilCanonical.Evaluate_cvt_f2i_t(BitConverter.UInt32BitsToSingle(bits)),
            shop_cvt_i2f_n => BitConverter.SingleToUInt32Bits(Sh4ShilCanonical.Evaluate_cvt_i2f_n(bits)),
            shop_cvt_i2f_z => BitConverter.SingleToUInt32Bits(Sh4ShilCanonical.Evaluate_cvt_i2f_z(bits)),
            _ => throw new InvalidOperationException(Sh4CompilationConstants.ParameterError)
        };
    }

    private static ulong SineCosine(uint angle)
    {
        (float sine, float cosine) = Sh4FscaTable.GetPair((int)(angle & ushort.MaxValue));
        return BitConverter.SingleToUInt32Bits(sine) | ((ulong)BitConverter.SingleToUInt32Bits(cosine) << 32);
    }

    private static uint FusedMultiplyAdd(uint accumulator, uint first, uint second)
        => BitConverter.SingleToUInt32Bits(Sh4FloatingPoint.FixNaN(MathF.FusedMultiplyAdd(
            BitConverter.UInt32BitsToSingle(first), BitConverter.UInt32BitsToSingle(second),
            BitConverter.UInt32BitsToSingle(accumulator))));

    private uint InnerProduct(uint left, uint right)
    {
        uint result = Sh4Interpreter.CalculateInnerProduct(_context, FloatingView(left, 4),
            FloatingView(right, 4), 1, out Sh4FpuCause causes);
        _context.Fpscr.PublishCauses(causes);
        return result;
    }

    private void Transform(uint destination, uint vector, uint matrix)
    {
        ReadOnlySpan<float> source = FloatingView(vector, 4);
        ReadOnlySpan<float> transform = FloatingView(matrix, 16);
        FloatingView(destination, 4);
        Span<uint> results = stackalloc uint[4];
        if (!Sh4Interpreter.TryCalculateTransform(_context, source, transform, results, out Sh4FpuCause causes))
        {
            for (int row = 0; row < results.Length; row++)
            {
                results[row] = Sh4Interpreter.CalculateInnerProduct(_context, source, transform[row..],
                    4, out Sh4FpuCause rowCauses);
                causes |= rowCauses;
            }
        }
        _context.Fpscr.PublishCauses(causes);
        for (int row = 0; row < results.Length; row++)
            ((uint*)(_context.NativeAddress + destination))[row] = results[row];
#if RML_DYNAREC_COUNTERS
        _context.ObserveTransformOutput?.Invoke();
#endif
    }
}
