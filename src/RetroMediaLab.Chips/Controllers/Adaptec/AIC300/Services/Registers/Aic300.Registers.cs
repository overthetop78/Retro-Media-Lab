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
        switch (register)
        {
            case Aic300RegisterConstants.HostInterfaceControl: value = ReadHostInterface(); return true;
            case Aic300RegisterConstants.DmaControl: value = (byte)(dmaControl | (done ? Aic300RegisterConstants.DmaDone : 0)); return true;
            case Aic300RegisterConstants.ReadPointerLow: value = (byte)ReadPointer; return true;
            case Aic300RegisterConstants.ReadPointerHigh: value = (byte)(ReadPointer >> Aic300BufferConstants.HighByteShift); return true;
            case Aic300RegisterConstants.WritePointerLow: value = (byte)WritePointer; return true;
            case Aic300RegisterConstants.WritePointerHigh: value = (byte)(WritePointer >> Aic300BufferConstants.HighByteShift); return true;
            case Aic300RegisterConstants.StopPointerLow: value = (byte)StopPointer; return true;
            case Aic300RegisterConstants.StopPointerHigh: value = (byte)(StopPointer >> Aic300BufferConstants.HighByteShift); return true;
            case Aic300RegisterConstants.CpuBuffer when !ResetAsserted: value = buffer[CpuPointer & physicalMask]; return true;
            default: value = 0; return false;
        }
    }

    public bool TryWrite(byte register, byte value)
    {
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
        if (ResetAsserted) return CanWrite(register);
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
            default: return false;
        }
        PublishHostOutputs();
        return true;
    }

}
