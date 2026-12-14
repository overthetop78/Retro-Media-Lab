using System.Windows;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralBitmapAnalogStick(
    string AxisXControlId,
    string AxisYControlId,
    string? ClickControlId,
    Rect Bounds);
