using RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Interfaces;
using TubeConstants = RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Constants.TubeConstants;

namespace RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Services;

/// <summary>Interface Tube asynchrone : les transferts et fronts raccordés sont ses seuls événements.</summary>
public sealed partial class TubeUla : ITubeUla
{
    public static int RegisterAddressMask => TubeConstants.RegisterMask;

    private readonly Queue<byte>[] _toHost = CreateRegisters();
    private readonly Queue<byte>[] _toParasite = CreateRegisters();
    private readonly byte[] _lastHost = new byte[TubeConstants.Channels];
    private readonly byte[] _lastParasite = new byte[TubeConstants.Channels];
    private byte _control;
    private bool _hostReset;
    private bool _resetHeld;
    private bool _hostIrq;
    private bool _parasiteIrq;
    private bool _parasiteNmi;
    private bool _hostThreeAvailable;
    private bool _parasiteThreeAvailable;
    private bool _hostThreeSpace;
    private bool _parasiteThreeSpace;

    public Action? ResetParasite { get; set; }
    public Action<bool>? ParasiteResetChanged { get; set; }
    public Action<bool>? HostIrqChanged { get; set; }
    public Action<bool>? ParasiteIrqChanged { get; set; }
    public Action<bool>? ParasiteNmiChanged { get; set; }
    public Action<bool>? DmaRequestChanged { get; set; }
    public bool ResetHeld => _resetHeld;
    public bool HostIrq => _hostIrq;
    public bool HostInterruptEnabled => (_control & TubeConstants.HostInterrupt) != 0;
    public bool ParasiteIrq => _parasiteIrq;
    public bool ParasiteNmi => _parasiteNmi;
    public bool DmaRequest => _parasiteNmi;
    private bool RegistersHeld => _hostReset || (_control & TubeConstants.ResetRegisters) != 0;
    private int TransferBytes => (_control & TubeConstants.TwoByteTransfers) != 0 ? TubeConstants.TwoByteTransfer : TubeConstants.SingleByteTransfer;

    public TubeUla() => Reset();

    private static Queue<byte>[] CreateRegisters()
    {
        var registers = new Queue<byte>[TubeConstants.Channels];
        for (var channel = 0; channel < registers.Length; channel++)
            registers[channel] = new Queue<byte>(channel == 0 ? TubeConstants.ChannelOneCapacity : TubeConstants.ChannelThreeCapacity);
        return registers;
    }

    /// <summary>Réinitialisation de transaction ; SetHostReset expose le maintien de la broche HRST.</summary>
    public void Reset(bool clearControl = true)
    {
        if (clearControl) _control = 0;
        ResetRegisters();
        PublishInterrupts();
        PublishReset();
    }

    public void SetHostReset(bool asserted)
    {
        if (_hostReset == asserted) return;
        _hostReset = asserted;
        if (asserted)
        {
            _control = 0;
            ResetRegisters();
            CancelBusTransfers();
            PublishInterrupts();
        }
        PublishReset();
    }

    private void ResetRegisters()
    {
        for (var channel = 0; channel < TubeConstants.Channels; channel++)
        {
            _toHost[channel].Clear();
            _toParasite[channel].Clear();
        }
        _toHost[TubeConstants.ChannelThree].Enqueue(0);
        _hostThreeAvailable = _hostThreeSpace = true;
        _parasiteThreeAvailable = _parasiteThreeSpace = false;
    }

    private int Capacity(bool host, int channel) => channel == TubeConstants.ChannelThree ? TubeConstants.ChannelThreeCapacity
        : !host && channel == 0 ? TubeConstants.ChannelOneCapacity : TubeConstants.LatchCapacity;

    public byte HostRead(int register) => Read(true, register);
    public byte ParasiteRead(int register) => Read(false, register);

    private byte Read(bool host, int register, bool consume = true)
    {
        register &= TubeConstants.RegisterMask;
        var channel = register >> 1;
        var receive = host ? _toHost[channel] : _toParasite[channel];
        var send = host ? _toParasite[channel] : _toHost[channel];
        if ((register & TubeConstants.DataRegisterMask) == 0)
        {
            if (channel == TubeConstants.ChannelThree)
                return (byte)(TubeConstants.ControlMask | (host
                    ? (_hostThreeAvailable ? TubeConstants.Available : 0) | (_hostThreeSpace ? TubeConstants.Space : 0)
                    : (ThreeActionRequired ? TubeConstants.Available : 0) | (_parasiteThreeSpace ? TubeConstants.Space : 0)));
            return (byte)((channel == 0 ? _control & TubeConstants.ControlMask : TubeConstants.ControlMask)
                | (receive.Count != 0 ? TubeConstants.Available : 0)
                | (send.Count < Capacity(host, channel) ? TubeConstants.Space : 0));
        }

        var last = host ? _lastHost : _lastParasite;
        if (!consume) return receive.TryPeek(out var head) ? head : last[channel];
        if (RegistersHeld || !receive.TryDequeue(out var value)) return last[channel];
        last[channel] = value;
        if (channel == TubeConstants.ChannelThree && receive.Count == 0)
        {
            if (host) { _hostThreeAvailable = false; _parasiteThreeSpace = true; }
            else { _parasiteThreeAvailable = false; _hostThreeSpace = true; }
        }
        PublishChannelInterrupts(channel);
        return value;
    }

    public void HostWrite(int register, byte value)
    {
        register &= TubeConstants.RegisterMask;
        if (register != 0) { Write(true, register, value); return; }
        if (_hostReset) return;
        var previous = _control;
        _control = (value & TubeConstants.SetFlags) != 0
            ? (byte)(_control | (value & TubeConstants.WritableControlMask))
            : (byte)(_control & ~(value & TubeConstants.WritableControlMask));
        if (_control == previous) return;
        if ((_control & TubeConstants.ResetRegisters) != 0)
        {
            ResetRegisters();
            CancelBusTransfers();
        }
        else if (((_control ^ previous) & TubeConstants.TwoByteTransfers) != 0)
        {
            _hostThreeAvailable = _toHost[TubeConstants.ChannelThree].Count >= TransferBytes;
            _parasiteThreeAvailable = _toParasite[TubeConstants.ChannelThree].Count >= TransferBytes;
            _hostThreeSpace = _toParasite[TubeConstants.ChannelThree].Count < TransferBytes;
            _parasiteThreeSpace = _toHost[TubeConstants.ChannelThree].Count < TransferBytes;
        }
        PublishInterrupts();
        PublishReset();
    }

    public void ParasiteWrite(int register, byte value) => Write(false, register & TubeConstants.RegisterMask, value);

    private void Write(bool host, int register, byte value)
    {
        if (RegistersHeld || (register & TubeConstants.DataRegisterMask) == 0) return;
        var channel = register >> 1;
        var send = host ? _toParasite[channel] : _toHost[channel];
        if (send.Count >= Capacity(host, channel)) return;
        send.Enqueue(value);
        if (channel == TubeConstants.ChannelThree && send.Count >= TransferBytes)
        {
            if (host) { _parasiteThreeAvailable = true; _hostThreeSpace = false; }
            else { _hostThreeAvailable = true; _parasiteThreeSpace = false; }
        }
        PublishChannelInterrupts(channel);
    }

    private bool ThreeActionRequired => _parasiteThreeAvailable || _toHost[TubeConstants.ChannelThree].Count == 0;

    private void PublishChannelInterrupts(int channel)
    {
        if (channel == 0 || channel == TubeConstants.ChannelFour) PublishIrq();
        else if (channel == TubeConstants.ChannelThree) PublishNmi();
    }

    private void PublishInterrupts() { PublishIrq(); PublishNmi(); }

    private void PublishIrq()
    {
        var host = HostInterruptEnabled && _toHost[TubeConstants.ChannelFour].Count != 0;
        var parasite = (_control & TubeConstants.ParasiteInterruptOne) != 0 && _toParasite[0].Count != 0
            || (_control & TubeConstants.ParasiteInterruptFour) != 0 && _toParasite[TubeConstants.ChannelFour].Count != 0;
        if (_hostIrq != host) { _hostIrq = host; HostIrqChanged?.Invoke(host); }
        if (_parasiteIrq != parasite) { _parasiteIrq = parasite; ParasiteIrqChanged?.Invoke(parasite); }
    }

    private void PublishNmi()
    {
        var nmi = (_control & TubeConstants.ParasiteNmi) != 0 && ThreeActionRequired;
        if (_parasiteNmi == nmi) return;
        _parasiteNmi = nmi;
        ParasiteNmiChanged?.Invoke(nmi);
        DmaRequestChanged?.Invoke(nmi);
    }

    private void PublishReset()
    {
        var reset = _hostReset || (_control & TubeConstants.ParasiteReset) != 0;
        if (_resetHeld == reset) return;
        _resetHeld = reset;
        ParasiteResetChanged?.Invoke(reset);
        if (reset) ResetParasite?.Invoke();
    }
}
