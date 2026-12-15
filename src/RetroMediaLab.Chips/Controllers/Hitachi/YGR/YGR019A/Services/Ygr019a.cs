namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a(
    Action requestCommandInterrupt,
    Action requestCdInterrupt,
    Action<bool> setHostInterruptLine)
{
}
