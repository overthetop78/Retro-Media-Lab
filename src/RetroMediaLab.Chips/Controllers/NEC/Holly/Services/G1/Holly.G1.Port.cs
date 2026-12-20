using RetroMediaLab.Chips.Common.Diagnostics;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly;

internal sealed unsafe partial class HollyG1Port
{
    private readonly Holly _holly;

    internal HollyG1Port(Holly holly) => _holly = holly;

    private int _schedulerId = -1;
    internal IHollyG1Device? Device { get; set; }
    internal int SchedulerId => _schedulerId;
    public IHollyG1Device RequireDevice() => Device
        ?? throw new ChipException(ChipError.InvalidConfiguration, nameof(HollyG1Port), nameof(Device));

    internal void Initialize()
    {
        _schedulerId = _holly.Host.Register(0, Service);
        try { Device?.Initialize(); }
        catch
        {
            _holly.Host.Unregister(_schedulerId);
            _schedulerId = -1;
            throw;
        }
    }

    private int Service(int tag, int cycles, int jitter, nint argument) => ServiceDma();
    public void Reset(bool hard)
    {
        if (hard)
        {
            _holly.Registers.SetWriteHandler<uint>(Holly.SB_GDST_addr, StartDma);
            _holly.Registers.SetWriteHandler<uint>(Holly.SB_GDEN_addr, EnableDma);
        }
        if (_schedulerId >= 0)
            _holly.Host.Request(_schedulerId, -1);
        _holly.SB_GDST = 0;
        _holly.SB_GDEN = 0;
        Device?.Reset(hard);
    }

    internal void Terminate()
    {
        try { Device?.Terminate(); }
        finally
        {
            if (_schedulerId >= 0) _holly.Host.Unregister(_schedulerId);
            _schedulerId = -1;
            Device = null;
        }
    }
}
