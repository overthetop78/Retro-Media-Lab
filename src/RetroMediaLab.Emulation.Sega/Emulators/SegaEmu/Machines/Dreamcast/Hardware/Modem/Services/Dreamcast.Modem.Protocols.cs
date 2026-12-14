using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem
{
    public void ConfigureStreams(bool negotiation, bool synchronous)
    {
        if (negotiation)
        {
            _input = _v8bis;
            _output = _v8bis;
        }
        else if (synchronous)
        {
            _input = _v42;
            _output = _v42;
        }
        else
        {
            _input = _networkInput;
            _output = _networkOutput;
        }
    }

    public int Read() => _input.Read();
    public void Write(byte value) => _output.Write(value);
    public void ResetDataProtocol() => _v42.Reset();
    public bool NegotiationCompleted => _v8bis.Completed();

    public void ResetNegotiation() => _v8bis.Reset();
    public void EmitTone(byte value) => _v8bis.EmitTone(value);
    public byte DetectTone() => _v8bis.DetectTone();
}
