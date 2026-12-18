using System.Buffers.Binary;
using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using N = RetroMediaLab.Chips.CPU.Hitachi.SH4.Sh4PortableConstants;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed unsafe partial class Sh4PortableFrontend
{
    private static void ValidateMemoryAccess(J.Access access, ulong address, int length)
    {
        if (access.Space != N.VirtualSpace || address > uint.MaxValue ||
            access.Bytes != length || length is not (1 or 2 or 4 or 8))
            throw new InvalidOperationException(N.ParameterError);
    }

    public J.CallbackEffect ReadMemorySlow(J.Access access, ulong address, Span<byte> bytes)
    {
        ValidateMemoryAccess(access, address, bytes.Length);
        uint guestAddress = (uint)address;
        try
        {
            switch (bytes.Length)
            {
            case 1: bytes[0] = _context.ReadMemory8(guestAddress); break;
            case 2: BinaryPrimitives.WriteUInt16LittleEndian(bytes, _context.ReadMemory16(guestAddress)); break;
            case 4: BinaryPrimitives.WriteUInt32LittleEndian(bytes, _context.ReadMemory32(guestAddress)); break;
            case 8: BinaryPrimitives.WriteUInt64LittleEndian(bytes, _context.ReadMemory64(guestAddress)); break;
            }
            QueueRamRange(guestAddress, (uint)bytes.Length);
        }
        catch (Sh4InstructionException exception)
        {
            AdjustFaultForInstructionPoint(exception);
            throw;
        }
        return new(J.CallbackResult.Completed, 0, 0, true);
    }

    public J.CallbackEffect WriteMemorySlow(J.Access access, ulong address, ReadOnlySpan<byte> bytes)
    {
        ValidateMemoryAccess(access, address, bytes.Length);
        uint guestAddress = (uint)address;
        try
        {
            switch (bytes.Length)
            {
            case 1: _context.WriteMemory8(guestAddress, bytes[0]); break;
            case 2: _context.WriteMemory16(guestAddress, BinaryPrimitives.ReadUInt16LittleEndian(bytes)); break;
            case 4: _context.WriteMemory32(guestAddress, BinaryPrimitives.ReadUInt32LittleEndian(bytes)); break;
            case 8: _context.WriteMemory64(guestAddress, BinaryPrimitives.ReadUInt64LittleEndian(bytes)); break;
            }
            QueueRamRange(guestAddress, (uint)bytes.Length);
        }
        catch (Sh4InstructionException exception)
        {
            AdjustFaultForInstructionPoint(exception);
            throw;
        }
        return new(J.CallbackResult.Completed, 0, 0, true);
    }
    private void AdjustFaultForInstructionPoint(Sh4InstructionException exception)
    {
        ulong point = *(ulong*)(_context.NativeAddress + N.InstructionPointOffset);
        if ((point & (1UL << 32)) != 0) exception.AdjustForDelaySlot();
    }

}
