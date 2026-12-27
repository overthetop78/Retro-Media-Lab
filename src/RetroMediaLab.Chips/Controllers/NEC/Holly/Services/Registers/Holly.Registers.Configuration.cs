using System;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed partial class HollyRegisters
{
    private void SetReadWrite(uint address, uint mask = uint.MaxValue, uint orMask = 0)
    {
        ref RegisterEntry entry = ref Entry(address);
        entry.Access = RegisterAccess.Read | RegisterAccess.Write;
        entry.Read = null;
        entry.Write = null;
        entry.Mask = mask;
        entry.OrMask = orMask;
    }

    internal void SetReadOnly(uint address, Func<uint, uint>? read = null)
    {
        ref RegisterEntry entry = ref Entry(address);
        entry.Access |= RegisterAccess.Read;
        entry.Read = read;
    }

    internal void SetWriteOnly(uint address, Action<uint, uint>? write = null,
        uint mask = uint.MaxValue, uint orMask = 0)
    {
        ref RegisterEntry entry = ref Entry(address);
        entry.Access |= RegisterAccess.Write;
        entry.Write = write;
        entry.Mask = mask;
        entry.OrMask = orMask;
    }

    internal void SetWriteHandler(uint address, Action<uint, uint> write)
    {
        SetReadOnly(address);
        SetWriteOnly(address, write);
    }

    internal void SetHandlers(uint address, Func<uint, uint> read, Action<uint, uint> write)
    {
        SetReadOnly(address, read);
        SetWriteOnly(address, write);
    }
}
