using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal partial class Sh4Interpreter
{
    internal static bool TryCalculateTransform(Sh4Context context, ReadOnlySpan<float> vector,
        ReadOnlySpan<float> matrix, Span<uint> results, out Sh4FpuCause causes)
    {
#if RML_DYNAREC_COUNTERS
        context.ObserveTransformInput?.Invoke();
#endif
        causes = Sh4FpuCause.None;
        if (!Vector128.IsHardwareAccelerated || vector.Length < 4 ||
            matrix.Length < 16 || results.Length < 4)
            return false;

        Vector128<float> source = Vector128.LoadUnsafe(ref MemoryMarshal.GetReference(vector));
        ref float first = ref MemoryMarshal.GetReference(matrix);
        Vector128<float> column0 = Vector128.LoadUnsafe(ref first);
        Vector128<float> column1 = Vector128.LoadUnsafe(ref first, (nuint)4);
        Vector128<float> column2 = Vector128.LoadUnsafe(ref first, (nuint)8);
        Vector128<float> column3 = Vector128.LoadUnsafe(ref first, (nuint)12);
        Vector128<uint> exceptional = ExceptionalTransformInput(source) |
            ExceptionalTransformInput(column0) | ExceptionalTransformInput(column1) |
            ExceptionalTransformInput(column2) | ExceptionalTransformInput(column3);
        if (!Vector128.EqualsAll(exceptional, Vector128<uint>.Zero))
            return false;

        Vector128<double> source0 = Vector128.Create((double)vector[0]);
        Vector128<double> source1 = Vector128.Create((double)vector[1]);
        Vector128<double> source2 = Vector128.Create((double)vector[2]);
        Vector128<double> source3 = Vector128.Create((double)vector[3]);

        // Each binary32 product is exact in binary64. Preserve scalar addition order.
        Vector128<double> low = Vector128.Add(
            Vector128.Multiply(Vector128.WidenLower(column0), source0),
            Vector128.Multiply(Vector128.WidenLower(column1), source1));
        low = Vector128.Add(low, Vector128.Multiply(Vector128.WidenLower(column2), source2));
        low = Vector128.Add(low, Vector128.Multiply(Vector128.WidenLower(column3), source3));
        Vector128<double> high = Vector128.Add(
            Vector128.Multiply(Vector128.WidenUpper(column0), source0),
            Vector128.Multiply(Vector128.WidenUpper(column1), source1));
        high = Vector128.Add(high, Vector128.Multiply(Vector128.WidenUpper(column2), source2));
        high = Vector128.Add(high, Vector128.Multiply(Vector128.WidenUpper(column3), source3));

        results[0] = FinishInnerProduct(context, low.GetElement(0), out Sh4FpuCause row0);
        results[1] = FinishInnerProduct(context, low.GetElement(1), out Sh4FpuCause row1);
        results[2] = FinishInnerProduct(context, high.GetElement(0), out Sh4FpuCause row2);
        results[3] = FinishInnerProduct(context, high.GetElement(1), out Sh4FpuCause row3);
        causes = row0 | row1 | row2 | row3;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<uint> ExceptionalTransformInput(Vector128<float> value)
    {
        Vector128<uint> magnitude = value.AsUInt32() & Vector128.Create(0x7fffffffu);
        Vector128<uint> subnormal = Vector128.LessThan(magnitude, Vector128.Create(0x00800000u)) &
            Vector128.GreaterThan(magnitude, Vector128<uint>.Zero);
        return subnormal | Vector128.GreaterThanOrEqual(magnitude, Vector128.Create(0x7f800000u));
    }
}
