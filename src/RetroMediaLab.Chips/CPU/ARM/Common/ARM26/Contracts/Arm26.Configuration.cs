using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;
using RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Enums;

namespace RetroMediaLab.Chips.CPU.ARM.Common.ARM26.Contracts;

public sealed class Arm26Configuration
{
    private Arm26Configuration(Arm26Model model) => Model = model;
    internal Arm26Model Model { get; }
    public static Arm26Configuration Arm2 { get; } = new(Arm26Model.Arm2);
    public static Arm26Configuration Arm3 { get; } = new(Arm26Model.Arm3);
    public static Arm26Configuration Arm250 { get; } = new(Arm26Model.Arm250);
}
