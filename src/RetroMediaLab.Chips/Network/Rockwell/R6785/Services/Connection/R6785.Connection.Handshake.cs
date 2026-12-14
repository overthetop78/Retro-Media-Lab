using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void CheckStartHandshake()
    {
        if (Registers.DTR != 0 && (Registers.DATA != 0 || Registers.AUTO != 0) && (_connectState is R6785ConnectionState.Ringing or R6785ConnectionState.NegotiationComplete))
        {
            Debug.WriteLine(CheckStartHandshakeMessage1);
            _statusDirty = true;
            _connectState = R6785ConnectionState.Handshaking;
            ScheduleCallback(HandshakeStartDelayMilliseconds);
        }
    }
}
