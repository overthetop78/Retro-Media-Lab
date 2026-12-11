using RetroMediaLab.Chips.Common.Diagnostics;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Chips.Dreamcast.Holly;

internal static partial class HollyG1Port
{
    private static int _schedulerId = -1;
    internal static IHollyG1Device? Device { get; set; }
    internal static int SchedulerId => _schedulerId;
    internal static IHollyG1Device RequireDevice() => Device
        ?? throw new ChipException(ChipError.InvalidConfiguration, nameof(HollyG1Port), nameof(Device));

    internal static void Initialize()
    {
        _schedulerId = Sh4DreamcastRuntime.Scheduler.Register(0, Service);
        try { Device?.Initialize(); }
        catch
        {
            Sh4DreamcastRuntime.Scheduler.Unregister(_schedulerId);
            _schedulerId = -1;
            throw;
        }
    }

    private static int Service(int tag, int cycles, int jitter, nint argument) => ServiceDma();
    internal static void Reset(bool hard)
    {
        if (hard)
        {
            HollySystemBus.Registers.SetWriteHandler<uint>(HollySystemBus.SB_GDST_addr, StartDma);
            HollySystemBus.Registers.SetWriteHandler<uint>(HollySystemBus.SB_GDEN_addr, EnableDma);
        }
        if (_schedulerId >= 0)
            Sh4DreamcastRuntime.Scheduler.Request(_schedulerId, -1);
        HollySystemBus.SB_GDST = 0;
        HollySystemBus.SB_GDEN = 0;
        Device?.Reset(hard);
    }

    internal static void Terminate()
    {
        try { Device?.Terminate(); }
        finally
        {
            if (_schedulerId >= 0) Sh4DreamcastRuntime.Scheduler.Unregister(_schedulerId);
            _schedulerId = -1;
            Device = null;
        }
    }
}
