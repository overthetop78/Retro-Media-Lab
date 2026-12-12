namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Input;

internal sealed partial class SegaInput
{
    private readonly SegaInputState input = new();
    private readonly int[] old_system = [-1, -1];
    private readonly Activator[] activator = [new(), new()];
    private readonly Gamepad[] gamepad = [new(), new(), new(), new(), new(), new(), new(), new()];
    private readonly MasterTap[] flipflop = [new(), new()];
    private readonly WayPlay wayPlay = new();
    private readonly GraphicBoard[] boards = [new(), new()];
    private readonly LightPhaser[] phasers = [new(), new()];
    private readonly Justifier justifier = new();
    private readonly Mouse[] mice = [new(), new()];
    private readonly Paddle[] paddle = [new(), new()];
    private readonly SportsPad[] sportspad = [new(), new()];
    private readonly TeamPlayer[] teamplayer = [new(), new()];
    private readonly TerebiOekaki tablet = new();
    private readonly Xe1Ap[] xe_1ap = [new(), new()];
}