using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.Sega.Chip3156137;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem : IR6785Bus, ISega3156137Bus, IDisposable
{
    private readonly R6785 _chip;
    private readonly Sega3156137 _bridge;
    private readonly IDreamcastModemHost _host;
    private readonly V42Protocol _v42;
    private readonly V8BisProtocol _v8bis;
    private readonly NetworkInput _networkInput;
    private readonly NetworkOutput _networkOutput;
    private IModemInStream _input;
    private IModemOutStream _output;
    private int _schedulerId = -1;
    private byte _resetRegister;
    internal R6785 Chip => _chip;

    internal DreamcastModem(IDreamcastModemHost host, R6785Revision revision = R6785Revision.R6785_18)
    {
        _host = host;
        _networkInput = new(host);
        _networkOutput = new(host);
        _v42 = new(_networkInput, _networkOutput, NowNanoseconds);
        _v8bis = new(NowNanoseconds);
        _input = _networkInput;
        _output = _networkOutput;
        _bridge = new(this);
        _chip = new(this, revision);
    }

    public void Reset() => _chip.ResetConnection();
    public void Dispose() => Terminate();
    byte ISega3156137Bus.ReadModemRegister(byte address) => _chip.ReadRegister(address);
    void ISega3156137Bus.WriteModemRegister(byte address, byte value) => _chip.WriteRegister(address, value);
    void ISega3156137Bus.SetModemReset(bool asserted) => _chip.SetReset(asserted);
    void ISega3156137Bus.SetInterrupt(bool asserted) => _host.SetInterrupt(asserted);
}
