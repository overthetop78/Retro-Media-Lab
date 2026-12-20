namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed partial class Sh4Machine
{
    public (string Path, string GameId, string FileName) Content => Runtime.Content;
}
