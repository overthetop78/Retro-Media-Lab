using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
namespace RetroMediaLab.Emulation.Functions;
/// <summary>Construction de descriptions de contrôles, sans accès à un périphérique physique.</summary>
public static class PeripheralControlDefinitionFunctions
{
    public static PeripheralControlDefinition
        CreateButton(
            string id,
            string name)
    {
        return new PeripheralControlDefinition(
            id,
            CreateControlName(name),
            PeripheralControlKind.Button);
    }

    public static PeripheralControlDefinition
        CreateDirectionalPad()
    {
        return new PeripheralControlDefinition(
            PeripheralControlIds.DirectionalPad,
            CreateControlName(PeripheralControlNames.DirectionalPad),
            PeripheralControlKind.Switch)
        {
            Positions =
            [
                new(
                    PeripheralControlIds.Up,
                    CreateControlName(PeripheralControlNames.Up)),

                new(
                    PeripheralControlIds.Down,
                    CreateControlName(PeripheralControlNames.Down)),

                new(
                    PeripheralControlIds.Left,
                    CreateControlName(PeripheralControlNames.Left)),

                new(
                    PeripheralControlIds.Right,
                    CreateControlName(PeripheralControlNames.Right))
            ]
        };
    }

    public static PeripheralControlDefinition
        CreateStickAxis(
            string id,
            string groupId,
            string name,
            string negativeDirection,
            string positiveDirection)
    {
        return new PeripheralControlDefinition(
            id,
            CreateControlName(name),
            PeripheralControlKind.Axis)
        {
            AxisRange = PeripheralAxisRange.Bipolar,

            Minimum = -1d,

            Maximum = 1d,

            Neutral = 0d,

            GroupId = groupId,

            NegativeDirectionId = negativeDirection,

            PositiveDirectionId = positiveDirection
        };
    }

    public static PeripheralControlDefinition
        CreateAnalogTrigger(
            string id,
            string name)
    {
        return new PeripheralControlDefinition(
            id,
            CreateControlName(name),
            PeripheralControlKind.Axis)
        {
            AxisRange = PeripheralAxisRange.Unipolar,

            Minimum = 0d,

            Maximum = 1d,

            Neutral = 0d
        };
    }
    public static PeripheralName CreateControlName(string value)
        => new(value, !(value.StartsWith(PeripheralControlNames.ResourcePrefix, StringComparison.Ordinal)
            || value.StartsWith(PeripheralControlNames.ControllerResourcePrefix, StringComparison.Ordinal)
            || value.StartsWith(PeripheralControlNames.EmulationResourcePrefix, StringComparison.Ordinal)));
}
