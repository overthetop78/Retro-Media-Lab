namespace RetroMediaLab.Emulation.Enums;

[Flags]
public enum EmulationPeripheralDirection
{
    None = 0,
    Input = 1,
    Output = 2,
    Bidirectional = Input | Output
}
