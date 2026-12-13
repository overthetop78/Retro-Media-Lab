using RetroMediaLab.Emulation.Contracts;
using System.Windows.Media;

namespace RetroMediaLab.App.Contracts.Input.ControllerVisualization;

internal sealed record PeripheralSvgAnimationGeometry(
    PeripheralSvgAnimation Animation,
    Geometry Geometry);
