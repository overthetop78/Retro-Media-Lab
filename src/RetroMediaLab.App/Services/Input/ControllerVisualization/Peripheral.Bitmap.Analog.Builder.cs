using RetroMediaLab.App.Contracts.Input;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input;
using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using System.Windows;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralBitmapAnalogBuilder
{
    internal static IReadOnlyList<PeripheralBitmapAnalogStick>
        Build(
            IReadOnlyList<ControllerVisualZone> zones,
            PeripheralHardwareDefinition? definition)
    {
        if (definition is null)
            return [];

        var result =
            new List<PeripheralBitmapAnalogStick>();

        AddStick(
            result,
            zones,
            definition,
            PeripheralControlIds.LeftStick,
            PeripheralControlIds.LeftStickClick,
            EmulationControllerVisualControl.StickUp);

        AddStick(
            result,
            zones,
            definition,
            PeripheralControlIds.RightStick,
            PeripheralControlIds.RightStickClick,
            EmulationControllerVisualControl.RightStickUp);

        return result.AsReadOnly();
    }

    private static void AddStick(
        List<PeripheralBitmapAnalogStick> destination,
        IReadOnlyList<ControllerVisualZone> zones,
        PeripheralHardwareDefinition definition,
        string groupId,
        string clickId,
        EmulationControllerVisualControl visualControl)
    {
        string? axisX = null;
        string? axisY = null;
        string? click = null;

        foreach (var control in definition.Controls)
        {
            if (control.Id == clickId
                && control.Kind == PeripheralControlKind.Button)
            {
                click = control.Id;
            }

            if (control.GroupId != groupId
                || control.Kind != PeripheralControlKind.Axis
                || control.AxisRange != PeripheralAxisRange.Bipolar)
            {
                continue;
            }

            if (control.NegativeDirectionId ==
                    PeripheralControlIds.Left
                && control.PositiveDirectionId ==
                    PeripheralControlIds.Right)
            {
                axisX = control.Id;
            }

            if (control.NegativeDirectionId ==
                    PeripheralControlIds.Down
                && control.PositiveDirectionId ==
                    PeripheralControlIds.Up)
            {
                axisY = control.Id;
            }
        }

        if (axisX is null || axisY is null)
            return;

        foreach (var zone in zones)
        {
            if (zone.Control != visualControl
                || zone.Shape !=
                    ControllerVisualZoneShape.JoystickDirection
                || zone.WidthPercent <= 0
                || zone.HeightPercent <= 0)
            {
                continue;
            }

            destination.Add(
                new PeripheralBitmapAnalogStick(
                    axisX,
                    axisY,
                    click,
                    new Rect(
                        zone.XPercent,
                        zone.YPercent,
                        zone.WidthPercent,
                        zone.HeightPercent)));

            return;
        }
    }
}
