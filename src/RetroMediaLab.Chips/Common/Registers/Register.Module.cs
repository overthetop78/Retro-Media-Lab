using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Common.Registers;

internal sealed class ModuleRegister(uint[] module, uint addressMask, uint baseAddress) : HardwareRegister
{
    internal void SetReadWrite(uint address, int size, uint mask, uint orMask)
    {
        SetReadHandler(size, _ => ReadModule(address));
        SetWriteHandler(size, (_, data) => WriteModule(address, data, mask, orMask));
    }

    internal void SetReadOnly(uint address, int size) =>
        SetReadHandler(size, _ => ReadModule(address));

    internal void SetWriteOnly(uint address, int size, uint mask, uint orMask) =>
        SetWriteHandler(size, (_, data) => WriteModule(address, data, mask, orMask));

    private uint ReadModule(uint address) => module[(unchecked(address - baseAddress) & addressMask) / sizeof(uint)];

    private void WriteModule(uint address, uint data, uint mask, uint orMask) =>
        module[(unchecked(address - baseAddress) & addressMask) / sizeof(uint)] = (data & mask) | orMask;
}
