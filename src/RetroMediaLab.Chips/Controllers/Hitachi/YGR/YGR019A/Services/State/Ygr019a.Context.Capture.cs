using System.IO;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    public void CaptureContext(BinaryWriter writer)
    {
        writer.Write(ContextVersion);

        writer.Write(_transferControl);

        writer.Write(_cdIrqLow);
        writer.Write(_cdIrqHigh);
        writer.Write(_cdMaskLow);
        writer.Write(_cdMaskHigh);

        writer.Write(_hirq);
        writer.Write(_hirqMask);

        writer.Write(_commandRegister1);
        writer.Write(_commandRegister2);
        writer.Write(_commandRegister3);
        writer.Write(_commandRegister4);

        writer.Write(_responseRegister1);
        writer.Write(_responseRegister2);
        writer.Write(_responseRegister3);
        writer.Write(_responseRegister4);

        writer.Write(_mpegRgb);

        writer.Write(Register0C);
        writer.Write(_register0E);
        writer.Write(_register18);
        writer.Write(_register1A);
        writer.Write(_register1C);

        writer.Write(_fifoReadPointer);
        writer.Write(_fifoWritePointer);
        writer.Write(_fifoCount);

        if (BitConverter.IsLittleEndian)
        {
            writer.Write(
                MemoryMarshal.AsBytes(_fifo.AsSpan()));

            return;
        }

        foreach (ushort value in _fifo)
            writer.Write(value);
    }
}
