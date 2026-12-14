namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class PlainJoystickState
{
    internal uint Keys = uint.MaxValue;

    internal readonly byte[] Joy = new byte[(int)PlainJoystickAxis.Count];

    internal readonly byte[] Trigger = new byte[(int)PlainJoystickTrigger.Count];


    internal PlainJoystickState() => Reset();

    internal void Reset()
    {
        Keys = uint.MaxValue;
        Joy.AsSpan().Fill(NeutralAxis);
        Trigger.AsSpan().Clear();
    }

}
