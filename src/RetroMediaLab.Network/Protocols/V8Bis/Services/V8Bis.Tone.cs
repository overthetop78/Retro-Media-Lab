using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V14;
using RetroMediaLab.Network.Protocols.HDLC;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V42Bis;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Network.Protocols.V8Bis;
public sealed partial class V8BisProtocol : IModemInStream, IModemOutStream
{
    public byte DetectTone()
    {
        switch (_toneState)
        {
            case 0:
                if (_toneTime == 0)
                    _toneTime = _nowNanoseconds();
                else if (_nowNanoseconds() - _toneTime >= InitialToneDurationNanoseconds)
                {
                    _toneState++;
                    _toneTime = _nowNanoseconds();
                }

                break;
            case 1:
                if (_nowNanoseconds() - _toneTime >= SecondToneDurationNanoseconds)
                {
                    _toneState++;
                    _toneTime = _nowNanoseconds();
                }

                return 0xe0;
            case 2:
                return 0x20;
        }

        return 0;
    }

    public void EmitTone(byte tone)
    {
        if (_toneState == 2 && tone == 0x33)
            SendCl();
    }
}
