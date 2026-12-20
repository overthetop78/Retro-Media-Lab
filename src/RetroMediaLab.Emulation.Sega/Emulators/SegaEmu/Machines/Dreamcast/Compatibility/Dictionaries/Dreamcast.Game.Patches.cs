using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

internal static class DreamcastGamePatches
{
    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> ConsoleBeforeContent =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T13008D 05"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T13006N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T40205N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T40204D 50"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-51052"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0076"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-51007"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0013"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["6108099"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T2106M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T18702M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T40401N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T-45001D05"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-51058"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0078"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-5105850"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T22904N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T7016D  50"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-51059"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["MK-5105950"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0016"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T46902M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0115"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T17716N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T17715D"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T4503M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20108M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T47101M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T16801M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T18704M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20133M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0072"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0152"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0124"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T23203M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T27802M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20128M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20104M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20105M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20130M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20112M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T36901M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T46901M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T9507N"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T9505D"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T9513M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T30701D 50"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T9507M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T20109M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["T38701M"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["HDR-0176"] = [new(TranslucentPolygonDepthMask: true, TraceMessage: "Enabling translucent depth multipass for game {0}")],
            ["RDC-0057"] = [new(TranslucentPolygonDepthMask: true, TraceMessage: "Enabling translucent depth multipass for game {0}")],
            ["MK-51182"] = [new(ExtraDepthScale: 1e8f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T-8109N"] = [new(ExtraDepthScale: 100f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T8107D  50"] = [new(ExtraDepthScale: 100f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T-8101M"] = [new(ExtraDepthScale: 100f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["DR001"] = [new(ExtraDepthScale: 100f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T15110N"] = [new(ExtraDepthScale: 0.1f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T15105D 50"] = [new(ExtraDepthScale: 0.1f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T-8116N"] = [new(ExtraDepthScale: 1000f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T-8112D-50"] = [new(ExtraDepthScale: 1000f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["T1247M"] = [new(ExtraDepthScale: 10000f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Vga =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T-12504N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support VGA. Using TV Composite instead")],
            ["12502D-50"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support VGA. Using TV Composite instead")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Rgb =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T40602N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T9710N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["MK-51152"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T-9701N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1203N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1203M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T13002N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T13003N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1209N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1208M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T1235M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T22901N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T28202M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
            ["T9512N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessage: "Game doesn't support RGB. Using TV Composite instead")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> RealBios =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T7001D  50"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T40505D 50"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T18702M"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T0019M"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T0020M"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["HDR-0187"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["T15104D 50"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
            ["MK-51152"] = [new(UseReios: false, TraceMessage: "Forcing real BIOS")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> HleBios =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T17708N"] = [new(UseReios: true, TraceMessage: "Forcing HLE BIOS")],
            ["T17711D"] = [new(UseReios: true, TraceMessage: "Forcing HLE BIOS")],
            ["T46509M"] = [new(UseReios: true, TraceMessage: "Forcing HLE BIOS")],
            ["T36901M"] = [new(UseReios: true, TraceMessage: "Forcing HLE BIOS")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Broadcast =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T-9707N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["MK-51146"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T-9702D-50"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T41601N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T-8116N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T1206N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessage: "Forcing NTSC broadcasting")],
            ["T-9709D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["T-8112D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["T7014D  50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["T10001D 50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["MK-5101050"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["12502D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
            ["T46605D 80"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessage: "Forcing PAL broadcasting")],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> ConsoleAfterBroadcast =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T1102M"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T00000A"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T15124N 00"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T9503M"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T5202M"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T5301M"] = [new(EmulateFramebuffer: true, TraceMessage: "Forcing Full Framebuffer Emulation")],
            ["T-8102N"] = [new(Language: DreamcastConfigurationConstants.EnglishLanguage, TraceMessage: "Forcing English Language")],
            ["T-9701N"] = [new(NativeDepthInterpolation: false, TraceMessage: "Disabling Native Depth Interpolation")],
            ["T9701D"] = [new(NativeDepthInterpolation: false, TraceMessage: "Disabling Native Depth Interpolation")],
            ["MK-51011"] = [new(PerPixelLayers: 72, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-5101153"] = [new(PerPixelLayers: 72, TraceMessage: "Forcing {0} transparent layers")],
            ["T13001N"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["HDR-0003"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["T13001D-05"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["T13001D 18"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["T2102M"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T-8118N"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T-8117D-50"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T13002N"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T13002D"] = [new(PerPixelLayers: 64, TraceMessage: "Forcing {0} transparent layers")],
            ["T2106M"] = [new(PerPixelLayers: 48, TraceMessage: "Forcing {0} transparent layers")],
            ["T1212M"] = [new(PerPixelLayers: 96, TraceMessage: "Forcing {0} transparent layers")],
            ["T-9707N"] = [new(PerPixelLayers: 152, TraceMessage: "Forcing {0} transparent layers")],
            ["T-9709D-50"] = [new(PerPixelLayers: 152, TraceMessage: "Forcing {0} transparent layers")],
            ["T17721N"] = [new(PerPixelLayers: 152, TraceMessage: "Forcing {0} transparent layers")],
            ["T46604D"] = [new(PerPixelLayers: 152, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-51033"] = [new(PerPixelLayers: 96, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-5103350"] = [new(PerPixelLayers: 96, TraceMessage: "Forcing {0} transparent layers")],
            ["HDR-0103"] = [new(PerPixelLayers: 96, TraceMessage: "Forcing {0} transparent layers")],
            ["T40203N"] = [new(PerPixelLayers: 80, TraceMessage: "Forcing {0} transparent layers")],
            ["T40212N"] = [new(PerPixelLayers: 86, TraceMessage: "Forcing {0} transparent layers")],
            ["T17726D 50"] = [new(PerPixelLayers: 86, TraceMessage: "Forcing {0} transparent layers")],
            ["T44102N"] = [new(PerPixelLayers: 100, TraceMessage: "Forcing {0} transparent layers")],
            ["T12502N"] = [new(PerPixelLayers: 200, TraceMessage: "Forcing {0} transparent layers")],
            ["T12501D 50"] = [new(PerPixelLayers: 200, TraceMessage: "Forcing {0} transparent layers")],
            ["T9708D  50"] = [new(PerPixelLayers: 173, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-51038"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["MK-5103850"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["HDR-0026"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["36801N"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["36802D 80"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["36802D 18"] = [new(PerPixelLayers: 116, TraceMessage: "Forcing {0} transparent layers")],
            ["T15112N"] = [new(PerPixelLayers: 44, TraceMessage: "Forcing {0} transparent layers")],
            ["T1208N"] = [new(PerPixelLayers: 56, TraceMessage: "Forcing {0} transparent layers")],
            ["T7009D50"] = [new(PerPixelLayers: 56, TraceMessage: "Forcing {0} transparent layers")],
            ["HDR-0113"] = [new(UseDCNet: true, TraceMessage: "Forcing DCNet use")],
            ["HDR-0091"] = [new(UseDCNet: true, TraceMessage: "Forcing DCNet use")],
            ["HDR-0164"] = [new(WidescreenGameHacks: false, RequireFourthDisc: true)],
            ["MK-5118450"] = [new(WidescreenGameHacks: false, RequireFourthDisc: true)],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Arcade =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["COSMIC SMASH IN JAPAN"] = [new(TranslucentPolygonDepthMask: true, TraceMessage: "Enabling translucent depth multipass for game {0}")],
            ["MONKEY BALL JAPAN VERSION"] = [new(TranslucentPolygonDepthMask: true, TraceMessage: "Enabling translucent depth multipass for game {0}")],
            ["BEACH SPIKERS JAPAN"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["CHOCO MARKER"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["LOVE AND BERRY USA VER1.003"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["LOVE AND BERRY USA VER2.000"] = [new(RenderToTextureBuffer: true, TraceMessage: "Enabling RTT Copy to VRAM for game {0}")],
            ["RADIRGY NOA"] = [new(ForceFreePlay: false, TraceMessage: "Disabling Free Play for game {0}")],
            ["VIRTUAL-ON ORATORIO TANGRAM"] = [new(Region: DreamcastConfigurationConstants.JapanRegion, TraceMessage: "Forcing Japan region for game {0}")],
            ["CAPCOM VS SNK PRO  JAPAN"] = [new(ExtraDepthScale: 10000f, TraceMessage: "Enabling Extra depth scaling for game {0}")],
            ["SEGA STRIKE FIGHTER IN JPN-SLAVE"] = [new(MuteAudio: true)],
        };

    internal const string TouchScreenProductId = "HDR-0094";
}
