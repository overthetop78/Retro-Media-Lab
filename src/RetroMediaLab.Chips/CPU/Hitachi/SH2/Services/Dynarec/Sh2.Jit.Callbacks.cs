using System.Buffers.Binary;
using DynarecApi = RetroMediaLab.Chips.Common.Dynarec.Jit;
using Sh2JitConstants = RetroMediaLab.Chips.CPU.Hitachi.SH2.Sh2JitConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH2;

internal sealed unsafe partial class Sh2PortableFrontend
{
    public DynarecApi.CallbackEffect InvokeHelper(int helper, ReadOnlySpan<DynarecApi.Slot> arguments, out DynarecApi.Slot result)
    {
        result = default;
        uint address = arguments.Length != 0 ? (uint)arguments[0].Low : 0;
        uint value = arguments.Length > 1 ? (uint)arguments[1].Low : 0;
        try
        {
            switch ((Sh2JitConstants.Helper)helper)
            {
                case Sh2JitConstants.Helper.Read8: result.Low = _bus!.Read8(address); break;
                case Sh2JitConstants.Helper.Read16: result.Low = _bus!.Read16(address); break;
                case Sh2JitConstants.Helper.Read32: result.Low = _bus!.Read32(address); break;
                case Sh2JitConstants.Helper.Write8: _bus!.Write8(address, (byte)value); break;
                case Sh2JitConstants.Helper.Write16: _bus!.Write16(address, (ushort)value); break;
                case Sh2JitConstants.Helper.Write32: _bus!.Write32(address, value); break;
                case Sh2JitConstants.Helper.CheckWait: result.Low = _bus!.CheckWait(address, (int)value) ? 1UL : 0UL; break;
                case Sh2JitConstants.Helper.HandleBiosFunction: result.Low = _bus!.HandleBiosFunction(_state) ? 1UL : 0UL; break;
                default: throw new InvalidOperationException(Sh2JitConstants.StateError);
            }
        }
        finally { _state.GetJitKey(); }
        return new(DynarecApi.CallbackResult.Completed, 0, 0, true);
    }
    public void AttachMemory(DynarecApi.MemoryContext context)
    {
        if (_memoryContext is not null) throw new InvalidOperationException(Sh2JitConstants.StateError);
        _memoryContext = context;
        context.Map(Sh2JitConstants.RegisterSpace, 0, new DynarecApi.FastPage
        {
            Host = _state.JitRegisterPointer, Flags = DynarecApi.PageFlags.Read | DynarecApi.PageFlags.Write,
            ValidBytes = Sh2JitConstants.RegisterBytes, PhysicalSpace = Sh2JitConstants.RegisterSpace, PhysicalAddress = 0
        });
    }
    public void DetachMemory(DynarecApi.MemoryContext context)
    {
        if (ReferenceEquals(_memoryContext, context)) _memoryContext = null;
    }
    private static int RegisterIndex(DynarecApi.Access access, ulong address, int length)
    {
        if (access.Space != Sh2JitConstants.RegisterSpace || access.Bytes != sizeof(uint) || length != sizeof(uint) ||
            address >= Sh2JitConstants.RegisterBytes || (address & (sizeof(uint) - 1)) != 0)
            throw new InvalidOperationException(Sh2JitConstants.StateError);
        return checked((int)(address / sizeof(uint)));
    }
    public DynarecApi.CallbackEffect ReadMemorySlow(DynarecApi.Access access, ulong address, Span<byte> bytes)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, _state.R[RegisterIndex(access, address, bytes.Length)]);
        return new(DynarecApi.CallbackResult.Completed, 0, 0, true);
    }
    public DynarecApi.CallbackEffect WriteMemorySlow(DynarecApi.Access access, ulong address, ReadOnlySpan<byte> bytes)
    {
        _state.R[RegisterIndex(access, address, bytes.Length)] = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        return new(DynarecApi.CallbackResult.Completed, 0, 0, true);
    }
}
