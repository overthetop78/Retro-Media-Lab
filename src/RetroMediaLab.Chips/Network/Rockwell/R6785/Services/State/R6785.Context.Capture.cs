using System.IO;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    public void CaptureContext(BinaryWriter writer)
    {
        writer.Write(ContextVersion);
        writer.Write((byte)Revision);
        writer.Write(Registers.Data);
        writer.Write(DspRam);
        writer.Write(_dspHighBytes);
        writer.Write((int)_state);
        writer.Write((int)_connectState);
        writer.Write(_txFifoSize);
        writer.Write(RxFifo.Count);
        foreach (byte value in RxFifo)
            writer.Write(value);
        writer.Write(_cyclesPerByte);
        writer.Write(_txRxRatio);
        writer.Write(_lastDialTime);
        writer.Write(_moduleDownload);
        writer.Write(_savedReg1b);
        writer.Write(_downloadCrc);
        writer.Write(_v8bisEnabled);
    }
}
