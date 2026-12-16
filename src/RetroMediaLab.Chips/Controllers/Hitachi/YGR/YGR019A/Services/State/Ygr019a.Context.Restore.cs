using System.IO;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public void RestoreContext(BinaryReader reader)
    {
        if (reader.ReadInt32() != ContextVersion)
            throw new ChipException(
                ChipError.InvalidContext, ChipName);

        ushort transferControl = reader.ReadUInt16();

        ushort cdIrqLow = reader.ReadUInt16();
        ushort cdIrqHigh = reader.ReadUInt16();
        ushort cdMaskLow = reader.ReadUInt16();
        ushort cdMaskHigh = reader.ReadUInt16();

        ushort hirq = reader.ReadUInt16();
        ushort hirqMask = reader.ReadUInt16();

        ushort commandRegister1 = reader.ReadUInt16();
        ushort commandRegister2 = reader.ReadUInt16();
        ushort commandRegister3 = reader.ReadUInt16();
        ushort commandRegister4 = reader.ReadUInt16();

        ushort responseRegister1 = reader.ReadUInt16();
        ushort responseRegister2 = reader.ReadUInt16();
        ushort responseRegister3 = reader.ReadUInt16();
        ushort responseRegister4 = reader.ReadUInt16();

        ushort mpegRgb = reader.ReadUInt16();

        ushort register0C = reader.ReadUInt16();
        ushort register0E = reader.ReadUInt16();
        ushort register18 = reader.ReadUInt16();
        ushort register1A = reader.ReadUInt16();
        ushort register1C = reader.ReadUInt16();

        int fifoReadPointer = reader.ReadInt32();
        int fifoWritePointer = reader.ReadInt32();
        int fifoCount = reader.ReadInt32();

        if ((transferControl & ~TransferControlWriteMask) != 0
            || (cdIrqLow & ~CdIrqLowWriteMask) != 0
            || (cdIrqHigh & ~CdIrqValidMask) != 0
            || (cdMaskLow & ~CdMaskLowWriteMask) != 0
            || (cdMaskHigh & ~CdMaskHighWriteMask) != 0
            || (hirq & ~HirqValidMask) != 0
            || (register0C & ~Register0CWriteMask) != 0
            || (register18 & ~Register18WriteMask) != 0
            || (register1A & ~Register1AWriteMask) != 0
            || (register1C & ~Register1CWriteMask) != 0
            || fifoReadPointer < 0
            || fifoReadPointer >= FifoSize
            || fifoWritePointer < 0
            || fifoWritePointer >= FifoSize
            || fifoCount < 0
            || fifoCount > FifoSize)
        {
            throw new ChipException(
                ChipError.InvalidContext, ChipName);
        }

        Span<ushort> fifo = stackalloc ushort[FifoSize];

        reader.BaseStream.ReadExactly(
            MemoryMarshal.AsBytes(fifo));

        if (!BitConverter.IsLittleEndian)
        {
            BinaryPrimitives.ReverseEndianness(
                fifo, fifo);
        }

        _transferControl = transferControl;

        _cdIrqLow = cdIrqLow;
        _cdIrqHigh = cdIrqHigh;
        _cdMaskLow = cdMaskLow;
        _cdMaskHigh = cdMaskHigh;

        _hirq = hirq;
        _hirqMask = hirqMask;

        _commandRegister1 = commandRegister1;
        _commandRegister2 = commandRegister2;
        _commandRegister3 = commandRegister3;
        _commandRegister4 = commandRegister4;

        _responseRegister1 = responseRegister1;
        _responseRegister2 = responseRegister2;
        _responseRegister3 = responseRegister3;
        _responseRegister4 = responseRegister4;

        _mpegRgb = mpegRgb;

        Register0C = register0C;
        _register0E = register0E;
        _register18 = register18;
        _register1A = register1A;
        _register1C = register1C;

        fifo.CopyTo(_fifo);

        _fifoReadPointer = fifoReadPointer;
        _fifoWritePointer = fifoWritePointer;
        _fifoCount = fifoCount;
    }
}
