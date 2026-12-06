using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Interfaces;
using C = RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants.Aic300RegisterConstants;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Constants;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC300.Services;

public sealed partial class Aic300
{
    public static bool CanRead(byte register) => register is C.HostInterfaceControl or C.DmaControl
        || register is >= C.ReadPointerLow and <= C.StopPointerHigh || register == C.CpuBuffer;

    public static bool CanWrite(byte register) => register is C.HostInterfaceControl or C.DmaControl or C.BufferSize or C.ResetControl
        || register is >= C.ReadPointerLow and <= C.StopPointerHigh || register == C.CpuBuffer;

    public bool TryRead(byte register, out byte value)
    {
        value = register switch
        {
            C.HostInterfaceControl => ReadHostInterface(),
            C.DmaControl => (byte)(dmaControl | (done ? C.DmaDone : 0)),
            C.ReadPointerLow => (byte)ReadPointer,
            C.ReadPointerHigh => (byte)(ReadPointer >> Aic300BufferConstants.HighByteShift),
            C.WritePointerLow => (byte)WritePointer,
            C.WritePointerHigh => (byte)(WritePointer >> Aic300BufferConstants.HighByteShift),
            C.StopPointerLow => (byte)StopPointer,
            C.StopPointerHigh => (byte)(StopPointer >> Aic300BufferConstants.HighByteShift),
            C.CpuBuffer when !ResetAsserted => buffer[CpuPointer & physicalMask],
            _ => 0
        };
        return CanRead(register) && (register != C.CpuBuffer || !ResetAsserted);
    }

    public bool TryWrite(byte register, byte value)
    {
        if (!CanWrite(register)) return false;
        if (register == C.ResetControl)
        {
            ReadPointer = WritePointer = StopPointer = 0;
            done = false;
            hostPending = hostLast = false;
            CancelHostCycle();
            CancelBufferTransfers();
            ResetAsserted = (value & C.HoldReset) != 0;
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
            case C.HostInterfaceControl: WriteHostInterface(value); break;
            case C.DmaControl: dmaControl = (byte)(value & C.WritableDmaControl); break;
            case C.BufferSize: SetBufferSize(value); break;
            case C.ReadPointerLow: ReadPointer = Low(ReadPointer, value); break;
            case C.ReadPointerHigh: ReadPointer = High(ReadPointer, value); break;
            case C.WritePointerLow: WritePointer = Low(WritePointer, value); break;
            case C.WritePointerHigh: WritePointer = High(WritePointer, value); break;
            case C.StopPointerLow: StopPointer = Low(StopPointer, value); done = false; break;
            case C.StopPointerHigh: StopPointer = High(StopPointer, value); done = false; break;
            case C.CpuBuffer: buffer[CpuPointer & physicalMask] = value; break;
        }
        PublishHostOutputs();
        return true;
    }

}
