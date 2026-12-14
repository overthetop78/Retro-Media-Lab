using System.Diagnostics;
using System.IO;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.HDLC;
public sealed partial class HdlcDecoder : IModemOutStream
{
    public bool FrameAvailable() => _frames.Count != 0;
    private readonly Queue<List<byte>> _frames = new();
    private List<byte> _rxFrame = [];
    private int _rxOnes;
    private int _rxPosition;
    private byte _rxCurByte;
    public void Write(byte value)
    {
        for (int bit = 0; bit < 8; bit++)
        {
            if (_rxOnes >= 5)
            {
                if ((value & 1) == 1)
                {
                    _rxCurByte = (byte)((_rxCurByte >> 1) | 0x80);
                    _rxPosition++;
                }
                else
                {
                    if (_rxOnes == 6)
                    {
                        if (_rxFrame.Count >= 2)
                        {
                            ushort crc = HdlcCrcFunctions.Calculate(_rxFrame, _rxFrame.Count - 2);
                            if (crc != (_rxFrame[^2] | (_rxFrame[^1] << 8)))
                                Trace.TraceWarning(ModemProtocolDiagnostics.WriteMessage0);
                            else
                            {
                                _rxFrame.RemoveAt(_rxFrame.Count - 1);
                                _rxFrame.RemoveAt(_rxFrame.Count - 1);
                                _frames.Enqueue(_rxFrame);
                                _rxFrame = [];
                            }

                            _rxFrame.Clear();
                        }

                        _rxFrame.Clear();
                        _rxCurByte = 0;
                        _rxPosition = 0;
                    }
                    else if (_rxOnes > 6)
                    {
                        Trace.TraceInformation(ModemProtocolDiagnostics.WriteMessage1);
                        _rxFrame.Clear();
                        _rxCurByte = 0;
                        _rxPosition = 1;
                        _rxFrame.Clear();
                    }

                    _rxOnes = 0;
                }
            }
            else
            {
                _rxCurByte = (byte)((_rxCurByte >> 1) | ((value & 1) << 7));
                _rxPosition++;
            }

            if (_rxPosition == 8)
            {
                _rxFrame.Add(_rxCurByte);
                _rxCurByte = 0;
                _rxPosition = 0;
            }

            if ((value & 1) == 1)
                _rxOnes++;
            else
                _rxOnes = 0;
            value >>= 1;
        }
    }

    public List<byte> GetFrame()
    {
        if (_frames.Count == 0)
            return[];
        return _frames.Dequeue();
    }

    public void Reset()
    {
        _frames.Clear();
        _rxFrame.Clear();
        _rxPosition = 0;
        _rxCurByte = 0;
        _rxOnes = 0;
    }

    public void CaptureContext(BinaryWriter writer)
    {
        ModemContextFunctions.Header(writer);
        writer.Write(_frames.Count);
        foreach (var frame in _frames)
            ModemContextFunctions.WriteBytes(writer, frame);
        ModemContextFunctions.WriteBytes(writer, _rxFrame);
        writer.Write(_rxOnes);
        writer.Write(_rxPosition);
        writer.Write(_rxCurByte);
    }

    public void RestoreContext(BinaryReader reader)
    {
        ModemContextFunctions.Header(reader);
        _frames.Clear();
        {
            int count = ModemContextFunctions.Count(reader);
            for (int i = 0; i < count; i++)
                _frames.Enqueue(new List<byte>(ModemContextFunctions.ReadBytes(reader)));
        }

        _rxFrame.Clear();
        _rxFrame.AddRange(ModemContextFunctions.ReadBytes(reader));
        _rxOnes = reader.ReadInt32();
        _rxPosition = reader.ReadInt32();
        _rxCurByte = reader.ReadByte();
    }
}
