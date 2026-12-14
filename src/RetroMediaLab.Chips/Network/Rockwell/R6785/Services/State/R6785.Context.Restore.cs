using System.IO;
using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    public void RestoreContext(BinaryReader reader)
    {
        if (reader.ReadInt32() != ContextVersion || reader.ReadByte() != (byte)Revision)
            throw new ChipException(ChipError.InvalidContext, nameof(R6785));
        _statusDirty = true;
        reader.BaseStream.ReadExactly(Registers.Data);
        reader.BaseStream.ReadExactly(DspRam);
        reader.BaseStream.ReadExactly(_dspHighBytes);
        _state = (R6785OperatingState)reader.ReadInt32();
        _connectState = (R6785ConnectionState)reader.ReadInt32();
        _txFifoSize = reader.ReadSingle();
        int count = reader.ReadInt32();
        if ((uint)count > ReceiveFifoCapacity)
            throw new ChipException(ChipError.InvalidContext, nameof(R6785));
        RxFifo.Clear();
        for (int i = 0; i < count; i++)
            RxFifo.Enqueue(reader.ReadByte());
        _cyclesPerByte = reader.ReadInt32();
        _txRxRatio = reader.ReadSingle();
        _lastDialTime = reader.ReadUInt64();
        _moduleDownload = reader.ReadBoolean();
        _savedReg1b = reader.ReadUInt32();
        _downloadCrc = reader.ReadByte();
        _v8bisEnabled = reader.ReadBoolean();
        ConfigureStreams();
        UpdateInterrupt();
    }
}
