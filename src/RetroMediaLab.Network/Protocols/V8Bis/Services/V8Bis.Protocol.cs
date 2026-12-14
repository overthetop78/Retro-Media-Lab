using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V8Bis;
public sealed partial class V8BisProtocol : IModemInStream, IModemOutStream
{
    private readonly Func<ulong> _nowNanoseconds;
    public V8BisProtocol(Func<ulong> nowNanoseconds) => _nowNanoseconds = nowNanoseconds;
    public bool Completed() => Available() == 0 && _done;
    private readonly HdlcEncoder _encoder = new();
    private readonly HdlcDecoder _decoder = new();
    private int _toneState;
    private ulong _toneTime;
    private bool _dataMode;
    private bool _done;
    public int Read()
    {
        if (!_dataMode)
            return -1;
        return _encoder.Read();
    }

    public int Available()
    {
        if (!_dataMode)
            return 0;
        return _encoder.Available();
    }

    public void Reset()
    {
        _encoder.Reset();
        _decoder.Reset();
        _dataMode = false;
        _toneState = 0;
        _toneTime = 0;
        _done = false;
    }

    public void CaptureContext(BinaryWriter writer)
    {
        ModemContextFunctions.Header(writer);
        _encoder.CaptureContext(writer);
        _decoder.CaptureContext(writer);
        writer.Write(_toneState);
        writer.Write(_toneTime);
        writer.Write(_dataMode);
        writer.Write(_done);
    }

    public void RestoreContext(BinaryReader reader)
    {
        ModemContextFunctions.Header(reader);
        _encoder.RestoreContext(reader);
        _decoder.RestoreContext(reader);
        _toneState = reader.ReadInt32();
        _toneTime = reader.ReadUInt64();
        _dataMode = reader.ReadBoolean();
        _done = reader.ReadBoolean();
    }
}
