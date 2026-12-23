using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

internal static class DreamcastGamePatches
{
    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> ConsoleBeforeContent =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T13008D 05"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T13006N"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T40205N"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T40204D 50"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["MK-51052"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0076"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["MK-51007"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0013"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["6108099"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T2106M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T18702M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T40401N"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T-45001D05"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["MK-51058"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0078"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["MK-5105850"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T22904N"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T7016D  50"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["MK-51059"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["MK-5105950"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0016"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T46902M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0115"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T17716N"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T17715D"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T4503M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T20108M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T47101M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T16801M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T18704M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T20133M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0072"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0152"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0124"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T23203M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T27802M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T20128M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T20104M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T20105M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T20130M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T20112M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T36901M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T46901M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T9507N"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T9505D"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T9513M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T30701D 50"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T9507M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T20109M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["T38701M"] = [new(RenderToTextureBuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchRenderToTexture)],
            ["HDR-0176"] = [new(TranslucentPolygonDepthMask: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchTranslucentDepth)],
            ["RDC-0057"] = [new(TranslucentPolygonDepthMask: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchTranslucentDepth)],
            ["MK-51182"] = [new(ExtraDepthScale: 1e8f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["T-8109N"] = [new(ExtraDepthScale: 100f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["T8107D  50"] = [new(ExtraDepthScale: 100f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["T-8101M"] = [new(ExtraDepthScale: 100f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["DR001"] = [new(ExtraDepthScale: 100f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["T15110N"] = [new(ExtraDepthScale: 0.1f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["T15105D 50"] = [new(ExtraDepthScale: 0.1f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["T-8116N"] = [new(ExtraDepthScale: 1000f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["T-8112D-50"] = [new(ExtraDepthScale: 1000f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
            ["T1247M"] = [new(ExtraDepthScale: 10000f, TraceMessageKey: CoreErrorResourceKeys.GamePatchExtraDepthScale)],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Vga =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T-12504N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchVgaUnsupported)],
            ["12502D-50"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchVgaUnsupported)],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Rgb =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T40602N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T9710N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["MK-51152"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T-9701N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T1203N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T1203M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T13002N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T13003N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T1209N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T1208M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T1235M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T22901N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T28202M"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
            ["T9512N"] = [new(Cable: DreamcastConfigurationConstants.CompositeCable, TraceMessageKey: CoreErrorResourceKeys.GamePatchRgbUnsupported)],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> RealBios =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T7001D  50"] = [new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios)],
            ["T40505D 50"] = [new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios)],
            ["T18702M"] = [new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios)],
            ["T0019M"] = [new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios)],
            ["T0020M"] = [new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios)],
            ["HDR-0187"] = [new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios)],
            ["T15104D 50"] = [new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios)],
            ["MK-51152"] = [new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios)],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> HleBios =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T17708N"] = [new(UseReios: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchHleBios)],
            ["T17711D"] = [new(UseReios: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchHleBios)],
            ["T46509M"] = [new(UseReios: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchHleBios)],
            ["T36901M"] = [new(UseReios: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchHleBios)],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> Broadcast =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T-9707N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchNtsc)],
            ["MK-51146"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchNtsc)],
            ["T-9702D-50"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchNtsc)],
            ["T41601N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchNtsc)],
            ["T-8116N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchNtsc)],
            ["T1206N"] = [new(Broadcast: DreamcastConfigurationConstants.NtscBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchNtsc)],
            ["T-9709D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchPal)],
            ["T-8112D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchPal)],
            ["T7014D  50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchPal)],
            ["T10001D 50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchPal)],
            ["MK-5101050"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchPal)],
            ["12502D-50"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchPal)],
            ["T46605D 80"] = [new(Broadcast: DreamcastConfigurationConstants.PalBroadcast, TraceMessageKey: CoreErrorResourceKeys.GamePatchPal)],
        };

    internal static readonly IReadOnlyDictionary<string, DreamcastGamePatch[]> ConsoleAfterBroadcast =
        new Dictionary<string, DreamcastGamePatch[]>(StringComparer.Ordinal)
        {
            ["T1102M"] = [new(EmulateFramebuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchFramebuffer)],
            ["T00000A"] = [new(EmulateFramebuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchFramebuffer)],
            ["T15124N 00"] = [new(EmulateFramebuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchFramebuffer)],
            ["T9503M"] = [new(EmulateFramebuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchFramebuffer)],
            ["T5202M"] = [new(EmulateFramebuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchFramebuffer)],
            ["T5301M"] = [new(EmulateFramebuffer: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchFramebuffer)],
            ["T-8102N"] = [new(Language: DreamcastConfigurationConstants.EnglishLanguage, TraceMessageKey: CoreErrorResourceKeys.GamePatchEnglish)],
            ["T-9701N"] = [new(NativeDepthInterpolation: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchDepthInterpolation)],
            ["T9701D"] = [new(NativeDepthInterpolation: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchDepthInterpolation)],
            ["MK-51011"] = [new(PerPixelLayers: 72, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["MK-5101153"] = [new(PerPixelLayers: 72, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T13001N"] = [new(PerPixelLayers: 80, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["HDR-0003"] = [new(PerPixelLayers: 80, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T13001D-05"] = [new(PerPixelLayers: 80, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T13001D 18"] = [new(PerPixelLayers: 80, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T2102M"] = [new(PerPixelLayers: 64, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T-8118N"] = [new(PerPixelLayers: 64, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T-8117D-50"] = [new(PerPixelLayers: 64, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T13002N"] = [new(PerPixelLayers: 64, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T13002D"] = [new(PerPixelLayers: 64, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T2106M"] = [new(PerPixelLayers: 48, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T1212M"] = [new(PerPixelLayers: 96, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T-9707N"] = [new(PerPixelLayers: 152, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T-9709D-50"] = [new(PerPixelLayers: 152, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T17721N"] = [new(PerPixelLayers: 152, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T46604D"] = [new(PerPixelLayers: 152, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["MK-51033"] = [new(PerPixelLayers: 96, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["MK-5103350"] = [new(PerPixelLayers: 96, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["HDR-0103"] = [new(PerPixelLayers: 96, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T40203N"] = [new(PerPixelLayers: 80, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T40212N"] = [new(PerPixelLayers: 86, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T17726D 50"] = [new(PerPixelLayers: 86, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T44102N"] = [new(PerPixelLayers: 100, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T12502N"] = [new(PerPixelLayers: 200, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T12501D 50"] = [new(PerPixelLayers: 200, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T9708D  50"] = [new(PerPixelLayers: 173, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["MK-51038"] = [new(PerPixelLayers: 116, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["MK-5103850"] = [new(PerPixelLayers: 116, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["HDR-0026"] = [new(PerPixelLayers: 116, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["36801N"] = [new(PerPixelLayers: 116, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["36802D 80"] = [new(PerPixelLayers: 116, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["36802D 18"] = [new(PerPixelLayers: 116, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T15112N"] = [new(PerPixelLayers: 44, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T1208N"] = [new(PerPixelLayers: 56, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["T7009D50"] = [new(PerPixelLayers: 56, TraceMessageKey: CoreErrorResourceKeys.GamePatchTransparentLayers)],
            ["HDR-0113"] = [new(UseDCNet: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchDcNet)],
            ["HDR-0091"] = [new(UseDCNet: true, TraceMessageKey: CoreErrorResourceKeys.GamePatchDcNet)],
        };
}
