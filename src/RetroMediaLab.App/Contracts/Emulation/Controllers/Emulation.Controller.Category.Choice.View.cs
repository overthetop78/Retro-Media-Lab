using RetroMediaLab.Emulation.Enums;
using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Contracts.Emulation.Controllers;

internal sealed record EmulationControllerCategoryChoiceView(PeripheralHardwareCategory Category, string DisplayName, IReadOnlyList<EmulationControllerChoice> Choices);
