using RetroMediaLab.Emulation;

namespace RetroMediaLab.App.Contracts.Input.Emulation;

internal sealed record EmulationHostInputState(
    IReadOnlySet<EmulationKey> Keys,
    EmulationPointerState Pointer,
    IReadOnlyList<EmulationControllerState> Controllers)
{
    internal IReadOnlyList<EmulationPointerState> Pointers
        { get; init; } = [];
}
