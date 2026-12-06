using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    private readonly byte[] buffer;
    private readonly int physicalMask;
    private int _pointerMask = Aic300BufferConstants.PointerLowMask;

    private void SetBufferSize(byte value)
    {
        size = value;
        _pointerMask = (value << Aic300BufferConstants.HighByteShift) | Aic300BufferConstants.PointerLowMask;
    }

    private static ushort Low(ushort pointer, byte value) => (ushort)((pointer & Aic300BufferConstants.PointerHighMask) | value);

    private static ushort High(ushort pointer, byte value) => (ushort)((pointer & Aic300BufferConstants.PointerLowMask) | value << Aic300BufferConstants.HighByteShift);

    private ushort Next(ushort pointer) => (ushort)((pointer + 1) & _pointerMask);

    public byte ReadBuffer()
    {
        if (ResetAsserted) throw new InvalidOperationException();
        var result = buffer[ReadPointer & physicalMask];
        ReadPointer = Next(ReadPointer);
        return result;
    }

    public void WriteBuffer(byte value)
    {
        if (ResetAsserted) return;
        buffer[WritePointer & physicalMask] = value;
        WritePointer = Next(WritePointer);
    }

}
