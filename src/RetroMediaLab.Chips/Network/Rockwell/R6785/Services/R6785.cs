using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private readonly IR6785Bus _bus;
    private readonly R6785Registers Registers = new();
    private readonly byte[] DspRam = new byte[DspAccessCodeCount];
    private readonly byte[] _dspHighBytes = new byte[DspAccessCodeCount];
    public R6785Revision Revision { get; }
    public int MaximumReceiveBitsPerSecond => Revision == R6785Revision.R6785_19 ? Maximum56KReceiveRate : Maximum336ReceiveRate;
    public R6785OperatingState OperatingState => _state;
    public R6785ConnectionState ConnectionState => _connectState;

    public R6785(IR6785Bus bus, R6785Revision revision)
    {
        ArgumentNullException.ThrowIfNull(bus);
        if (revision is not (R6785Revision.R6785_17 or R6785Revision.R6785_18 or R6785Revision.R6785_19))
            throw new ArgumentOutOfRangeException(nameof(revision));
        _bus = bus;
        Revision = revision;
    }

    public void ResetConnection() => _bus.SetLineState(false);
    private void ScheduleCallback(int milliseconds) => _bus.RequestCallback(_bus.ClockFrequency / MillisecondsPerSecond * milliseconds);
    private void ConfigureStreams() => _bus.ConfigureStreams(_v8bisEnabled, Registers.ASYN == 0);
    private bool _v8bisEnabled;
    private bool _statusDirty = true;
    public bool DiagnosticsEnabled { get; set; } = Debugger.IsAttached;
}
