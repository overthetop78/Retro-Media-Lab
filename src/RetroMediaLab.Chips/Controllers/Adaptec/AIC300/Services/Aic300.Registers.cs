using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
using Aic300RegisterConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    public static bool CanRead(byte register) => register is Aic300RegisterConstants.HostInterfaceControl or Aic300RegisterConstants.DmaControl
        || register is >= Aic300RegisterConstants.ReadPointerLow and <= Aic300RegisterConstants.StopPointerHigh || register == Aic300RegisterConstants.CpuBuffer;

    public static bool CanWrite(byte register) => register is Aic300RegisterConstants.HostInterfaceControl or Aic300RegisterConstants.DmaControl or Aic300RegisterConstants.BufferSize or Aic300RegisterConstants.ResetControl
        || register is >= Aic300RegisterConstants.ReadPointerLow and <= Aic300RegisterConstants.StopPointerHigh || register == Aic300RegisterConstants.CpuBuffer;

    public bool TryRead(byte register, out byte value)
    {
        value = register switch
        {
            Aic300RegisterConstants.HostInterfaceControl => ReadHostInterface(),
            Aic300RegisterConstants.DmaControl => (byte)(dmaControl | (done ? Aic300RegisterConstants.DmaDone : 0)),
            Aic300RegisterConstants.ReadPointerLow => (byte)ReadPointer,
            Aic300RegisterConstants.ReadPointerHigh => (byte)(ReadPointer >> Aic300BufferConstants.HighByteShift),
            Aic300RegisterConstants.WritePointerLow => (byte)WritePointer,
            Aic300RegisterConstants.WritePointerHigh => (byte)(WritePointer >> Aic300BufferConstants.HighByteShift),
            Aic300RegisterConstants.StopPointerLow => (byte)StopPointer,
            Aic300RegisterConstants.StopPointerHigh => (byte)(StopPointer >> Aic300BufferConstants.HighByteShift),
            Aic300RegisterConstants.CpuBuffer when !ResetAsserted => buffer[CpuPointer & physicalMask],
            _ => 0
        };
        return CanRead(register) && (register != Aic300RegisterConstants.CpuBuffer || !ResetAsserted);
    }

    public bool TryWrite(byte register, byte value)
    {
        if (!CanWrite(register)) return false;
        if (register == Aic300RegisterConstants.ResetControl)
        {
            ReadPointer = WritePointer = StopPointer = 0;
            done = false;
            hostPending = hostLast = false;
            CancelHostCycle();
            CancelBufferTransfers();
            ResetAsserted = (value & Aic300RegisterConstants.HoldReset) != 0;
            if (ResetAsserted)
            {
                dmaControl = 0;
                SetBufferSize(0);
                ResetHostInterface();
            }
            PublishHostOutputs();
            return true;
        }
        if (ResetAsserted) return true;
        switch (register)
        {
            case Aic300RegisterConstants.HostInterfaceControl: WriteHostInterface(value); break;
            case Aic300RegisterConstants.DmaControl: dmaControl = (byte)(value & Aic300RegisterConstants.WritableDmaControl); break;
            case Aic300RegisterConstants.BufferSize: SetBufferSize(value); break;
            case Aic300RegisterConstants.ReadPointerLow: ReadPointer = Low(ReadPointer, value); break;
            case Aic300RegisterConstants.ReadPointerHigh: ReadPointer = High(ReadPointer, value); break;
            case Aic300RegisterConstants.WritePointerLow: WritePointer = Low(WritePointer, value); break;
            case Aic300RegisterConstants.WritePointerHigh: WritePointer = High(WritePointer, value); break;
            case Aic300RegisterConstants.StopPointerLow: StopPointer = Low(StopPointer, value); done = false; break;
            case Aic300RegisterConstants.StopPointerHigh: StopPointer = High(StopPointer, value); done = false; break;
            case Aic300RegisterConstants.CpuBuffer: buffer[CpuPointer & physicalMask] = value; break;
        }
        PublishHostOutputs();
        return true;
    }

}
