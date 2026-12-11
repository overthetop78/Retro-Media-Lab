namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    public Lc8951Profile Profile { get; }
    public string ComponentName => Profile == Lc8951Profile.Lc89515 ? Lc8951Diagnostics.Lc89515 : Lc8951Diagnostics.Lc8951;
    public byte Control2 => _hostState?.Control2 ?? 0;
    public bool BitClockInverted => Profile == Lc8951Profile.Lc89515 && (Control2 & Control2ClockInvert) != 0;
    public bool BufferStopPending => _hostState?.BufferStopPending == true;
}
