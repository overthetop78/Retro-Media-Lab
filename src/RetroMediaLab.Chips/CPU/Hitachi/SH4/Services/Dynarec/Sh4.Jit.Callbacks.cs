using System.Diagnostics;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private static readonly J.HelperSignature[] Signatures =
    [
        new(J.IrType.I32, [J.IrType.I32]), // Read8
        new(J.IrType.I32, [J.IrType.I32]), // Read16
        new(J.IrType.I32, [J.IrType.I32]), // Read32
        new(J.IrType.I64, [J.IrType.I32]), // Read64
        new(null, [J.IrType.I32, J.IrType.I32]), // Write8
        new(null, [J.IrType.I32, J.IrType.I32]), // Write16
        new(null, [J.IrType.I32, J.IrType.I32]), // Write32
        new(null, [J.IrType.I32, J.IrType.I64]), // Write64
        new(null, []), // SyncSr
        new(null, []), // SyncFpscr
        new(null, [J.IrType.I32]), // Prefetch
        new(null, [J.IrType.I32, J.IrType.I32]), // Illegal
        new(null, [J.IrType.I32]), // Debug1
        new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32]), // Debug3
        new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]), // FloatProtected
        new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]), // FloatConvert
        new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]), // FloatInnerProduct
        new(null, [J.IrType.I32, J.IrType.I32, J.IrType.I32]), // FloatTransform
        new(J.IrType.I64, [J.IrType.I32]), // FloatSineCosine
        new(J.IrType.I32, [J.IrType.I32, J.IrType.I32, J.IrType.I32]), // FloatFusedMultiplyAdd
        new(null, []), // DivideOverflow
        new(null, [J.IrType.I32, J.IrType.I32]), // RaiseException
        new(null, []), // UpdateInterrupts
        new(J.IrType.I32, [J.IrType.I32, J.IrType.I32]), // Fallback
        new(null, []), // InvalidateCode
    ];

    public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
    {
        result = default;
        uint first = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
        uint second = arguments.Length > 1 ? (uint)arguments[1].Low : 0;
        uint third = arguments.Length > 2 ? (uint)arguments[2].Low : 0;
        try
        {
            switch ((N.Helper)helper)
            {
                case N.Helper.Read8: result.Low = _context.ReadMemory8(first); break;
                case N.Helper.Read16: result.Low = _context.ReadMemory16(first); break;
                case N.Helper.Read32: result.Low = _context.ReadMemory32(first); break;
                case N.Helper.Read64: result.Low = _context.ReadMemory64(first); break;
                case N.Helper.Write8: _context.WriteMemory8(first, unchecked((byte)second)); break;
                case N.Helper.Write16: _context.WriteMemory16(first, unchecked((ushort)second)); break;
                case N.Helper.Write32: _context.WriteMemory32(first, second); break;
                case N.Helper.Write64: _context.WriteMemory64(first, arguments[1].Low); break;
                case N.Helper.SyncSr: _context.UpdateStatusRegister(); break;
                case N.Helper.SyncFpscr: _context.UpdateFpscr(updateHostMode: false); break;
                case N.Helper.Prefetch:
                    if (first >> 26 == N.StoreQueueRegion) _context.WriteStoreQueue(first);
                    break;
                case N.Helper.Illegal:
                    _context.RaiseException(unchecked(first - (second == 1 ? 2u : 0u)),
                        second == 1 ? Sh4ExceptionEvent.SlotIllegalInstruction : Sh4ExceptionEvent.IllegalInstruction);
                    AbandonPrepayment();
                    break;
                case N.Helper.Debug1:
                    Trace.WriteLine(string.Format(N.DebugOneFormat, first));
                    break;
                case N.Helper.Debug3:
                    Trace.WriteLine(string.Format(N.DebugThreeFormat, first, second, third));
                    break;
                case N.Helper.FloatProtected:
                case N.Helper.Fallback:
                    result.Low = unchecked((uint)Sh4OpcodeTable.ExecuteProtectedFallback((nint)_context.NativeAddress, first, second));
                    if (result.Low != 0) AbandonPrepayment();
                    break;
                case N.Helper.FloatConvert: result.Low = ConvertFloating(first, second); break;
                case N.Helper.FloatInnerProduct: result.Low = InnerProduct(first, second); break;
                case N.Helper.FloatTransform: Transform(first, second, third); break;
                case N.Helper.FloatSineCosine: result.Low = SineCosine(first); break;
                case N.Helper.FloatFusedMultiplyAdd: result.Low = FusedMultiplyAdd(first, second, third); break;
                case N.Helper.DivideOverflow: throw new OverflowException();
                case N.Helper.RaiseException:
                    _context.RaiseException(first, (Sh4ExceptionEvent)second);
                    AbandonPrepayment();
                    break;
                case N.Helper.UpdateInterrupts: _context.Interrupts.Update(); break;
                case N.Helper.InvalidateCode: _engine!.InvalidateCode(); break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }
        catch (Sh4InstructionException exception)
        {
            AdjustFaultForInstructionPoint(exception);
            throw;
        }
        finally { RefreshControlKey(); }
        return new(J.CallbackResult.Completed, 0, 0, true);
    }
}
