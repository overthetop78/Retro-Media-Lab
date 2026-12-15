namespace RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

public sealed partial class Smpc
{
    private readonly ISmpcBus _bus;
    private SmpcState _state = new();
    private bool _intbackWaitForLine;
    private byte _lastContinueInput;
    private uint _resetGeneration;

    public Smpc(ISmpcBus bus, SmpcRegion region, DateTime initialTime)
    {
        ArgumentNullException.ThrowIfNull(bus);
        _bus = bus;
        _state.RegionId = region;
        Span<byte> rtc = _state.Rtc.Data;
        rtc[0] = ToBcd(initialTime.Year / 100);
        rtc[1] = ToBcd(initialTime.Year % 100);
        rtc[2] = (byte)(((int)initialTime.DayOfWeek << 4) | initialTime.Month);
        rtc[3] = ToBcd(initialTime.Day);
        rtc[4] = ToBcd(initialTime.Hour);
        rtc[5] = ToBcd(initialTime.Minute);
        rtc[6] = ToBcd(initialTime.Second);
        _state.Rtc.Valid = true;
        _state.Ste = 1;
    }

    private static byte ToBcd(int value) => (byte)(((value / 10) << 4) | value % 10);
}
