using RetroMediaLab.Emulation.Contracts;

namespace RetroMediaLab.App.Contracts.Emulation.Controllers;

internal sealed record EmulationControllerVisualChoiceView(
    string Key,
    string Value,
    EmulationControllerChoice ControllerChoice,
    string? VisualId);
