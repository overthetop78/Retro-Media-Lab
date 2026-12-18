using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed unsafe partial class Sh2PortableFrontend
{
    public J.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<J.Slot> arguments, out J.Slot result)
    {
        result = default;
        uint address = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
        uint value = arguments.Length > 1 ? (uint)arguments[1].Low : 0;
        try
        {
            switch ((N.Helper)helper)
            {
                case N.Helper.Read8: result.Low = _bus!.Read8(address); break;
                case N.Helper.Read16: result.Low = _bus!.Read16(address); break;
                case N.Helper.Read32: result.Low = _bus!.Read32(address); break;
                case N.Helper.Write8: _bus!.Write8(address, (byte)value); break;
                case N.Helper.Write16: _bus!.Write16(address, (ushort)value); break;
                case N.Helper.Write32: _bus!.Write32(address, value); break;
                case N.Helper.CheckWait: result.Low = _bus!.CheckWait(address, (int)value) ? 1UL : 0UL; break;
                case N.Helper.HandleBiosFunction: result.Low = _bus!.HandleBiosFunction(_state) ? 1UL : 0UL; break;
                default: throw new InvalidOperationException(N.StateError);
            }
        }
        finally { _state.GetJitKey(); }
        return new(J.CallbackResult.Completed, 0, 0, true);
    }
    public void AttachMemory(J.MemoryContext context)
    {
        if (_memoryContext is not null) throw new InvalidOperationException(N.StateError);
        _memoryContext = context;
        context.Map(N.RegisterSpace, 0, new J.FastPage
        {
            Host = _state.JitRegisterPointer, Flags = J.PageFlags.Read | J.PageFlags.Write,
            ValidBytes = N.RegisterBytes, PhysicalSpace = N.RegisterSpace, PhysicalAddress = 0
        });
    }
    public void DetachMemory(J.MemoryContext context)
    {
        if (ReferenceEquals(_memoryContext, context)) _memoryContext = null;
    }
    private static int RegisterIndex(J.Access access, ulong address, int length)
    {
        if (access.Space != N.RegisterSpace || access.Bytes != sizeof(uint) || length != sizeof(uint) ||
            address >= N.RegisterBytes || (address & (sizeof(uint) - 1)) != 0)
            throw new InvalidOperationException(N.StateError);
        return checked((int)(address / sizeof(uint)));
    }
    public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, _state.R[RegisterIndex(access, address, bytes.Length)]);
        return new(J.CallbackResult.Completed, 0, 0, true);
    }
    public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
    {
        _state.R[RegisterIndex(access, address, bytes.Length)] = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        return new(J.CallbackResult.Completed, 0, 0, true);
    }
}
