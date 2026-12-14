using System.Diagnostics;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V8Bis;
public sealed partial class V8BisProtocol : IModemInStream, IModemOutStream
{
    private void SendCl()
    {
        _dataMode = true;
        byte[] cl = [0x12, 0xc3, 0x80, 0x80, 0x01, 0x80, 0x0f, 0x30, 0xff, 0x09, 0xb5, 0x02, 0x00, 0x94, 0x81, 0x83, 0x43, 0x47, 0xc4];
        _encoder.SendFlag();
        _encoder.SendFrame(cl);
        _encoder.SendFlag();
        _encoder.SendFlag();
    }

    private void SendAck(int number = 1)
    {
        _encoder.SendFlag();
        _encoder.SendFrame([unchecked((byte)(0x13 + number))]);
        _encoder.SendFlag();
        _encoder.SendFlag();
    }

    private void SendNak(int number = 1)
    {
        _encoder.SendFlag();
        _encoder.SendFrame([unchecked((byte)(7 + number))]);
        _encoder.SendFlag();
        _encoder.SendFlag();
    }

    private static int ParameterSize(IReadOnlyList<byte> frame, int begin, int end, uint delimiterMask = 0x80)
    {
        int index = begin;
        while (index < end && (frame[index] & delimiterMask) == 0)
            index++;
        return index - begin + 1;
    }

    public void Write(byte value)
    {
        if (!_dataMode)
            return;
        _decoder.Write(value);
        if (!_decoder.FrameAvailable())
            return;
        List<byte> frame = _decoder.GetFrame();
        byte frameType = (byte)(frame[0] & 0xf);
        switch (frameType)
        {
            case 1:
                int index = 1;
                bool v8 = (frame[index] & 1) != 0;
                bool shortV8 = (frame[index] & 2) != 0;
                bool transmitAck = (frame[index] & 8) != 0;
                bool hasNonStandardField = (frame[index] & 0x40) != 0;
                int size = ParameterSize(frame, index, frame.Count);
                index += size;
                size = ParameterSize(frame, index, frame.Count);
                if ((frame[index] & 0x7f) != 0)
                {
                    index += size;
                    index += ParameterSize(frame, index, frame.Count);
                }
                else
                    index += size;
                index += ParameterSize(frame, index, frame.Count);
                size = ParameterSize(frame, index, frame.Count);
                byte spar1 = frame[index];
                if ((spar1 & 1) == 0)
                {
                    Trace.TraceWarning(ModemProtocolDiagnostics.WriteMessage57);
                    SendNak();
                    break;
                }

                index += size;
                bool v42 = (frame[index] & 2) != 0;
                bool v42bis = (frame[index] & 4) != 0;
                bool v14 = (frame[index] & 8) != 0;
                int speed = 0;
                if ((frame[index] & 0xc0) == 0)
                {
                    ++index;
                    if ((frame[index] & 0x10) != 0)
                        speed = 33600;
                    else if ((frame[index] & 0x20) != 0)
                        speed = 14400;
                    if (speed == 0 && (frame[index] & 0xc0) == 0)
                    {
                        ++index;
                        if ((frame[index] & 1) != 0)
                            speed = 9600;
                        else if ((frame[index] & 2) != 0)
                            speed = 2400;
                        else if ((frame[index] & 4) != 0)
                            speed = 1200;
                        else if ((frame[index] & 8) != 0)
                            speed = 300;
                    }
                }

                index += ParameterSize(frame, index, frame.Count);
                if (hasNonStandardField && frame[index] >= 5 && frame[index + 2] == 2)
                {
                    if (frame[index + 3] == 0 && frame[index + 4] == 0x94)
                        speed = 56000;
                }

                index += frame[index];
                if (transmitAck)
                    SendAck(1);
                Debug.WriteLine($"{ModemProtocolDiagnostics.WriteMessage58}{(v8 ? 1 : 0)}{ModemProtocolDiagnostics.WriteMessage59}{(shortV8 ? 1 : 0)}{ModemProtocolDiagnostics.WriteMessage60}{(v14 ? 1 : 0)}{ModemProtocolDiagnostics.WriteMessage61}{(v42 ? 1 : 0)}{ModemProtocolDiagnostics.WriteMessage62}{(v42bis ? 1 : 0)}{ModemProtocolDiagnostics.WriteMessage63}{speed}");
                break;
            default:
                Trace.TraceWarning($"{ModemProtocolDiagnostics.WriteMessage64}{frameType}");
                break;
        }

        _done = true;
    }
}
