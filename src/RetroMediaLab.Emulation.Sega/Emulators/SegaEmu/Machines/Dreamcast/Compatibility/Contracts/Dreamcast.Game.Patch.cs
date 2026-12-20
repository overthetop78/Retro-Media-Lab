namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;

/// <summary>One ordered set of overrides associated with an exact product ID by the catalogue.</summary>
/// <remarks>Null fields leave the setting unchanged. Reasons remain absent when the source gives none.</remarks>
internal sealed record DreamcastGamePatch(
    bool? RenderToTextureBuffer = null,
    bool? TranslucentPolygonDepthMask = null,
    float? ExtraDepthScale = null,
    int? Region = null,
    int? Cable = null,
    bool? UseReios = null,
    int? Broadcast = null,
    bool? EmulateFramebuffer = null,
    int? Language = null,
    bool? NativeDepthInterpolation = null,
    int? PerPixelLayers = null,
    bool? UseDCNet = null,
    bool? WidescreenGameHacks = null,
    bool? ForceFreePlay = null,
    bool? MuteAudio = null,
    string? TraceMessage = null,
    string? Reason = null,
    bool RequireFourthDisc = false);
