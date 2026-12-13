namespace RetroMediaLab.Emulation.Contracts;

public sealed record EmulationControllerBindingProfile(
    string ControllerId,
    string? VisualId,
    IReadOnlyDictionary<string, string> Values);
