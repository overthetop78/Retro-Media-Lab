using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void ApplyGamePatches()
    {
        string productId = DreamcastSettings.Content.GameId;
        Trace.TraceInformation($"Game ID is [{productId}]");
        if (Sh4.Platform.IsConsole)
        {
            ApplyGamePatches(DreamcastGamePatches.ConsoleBeforeContent, productId);
            ConfigureContentRegion();
            if (!ConfigureContentCable() &&
                DreamcastOptions.Cable.Value <= DreamcastConfigurationConstants.LastVgaCable)
                ApplyGamePatches(DreamcastGamePatches.Vga, productId);
            if (DreamcastOptions.Cable.Value == DreamcastConfigurationConstants.RgbCable)
                ApplyGamePatches(DreamcastGamePatches.Rgb, productId);
            if (DreamcastGamePatches.RealBios.ContainsKey(productId))
                ApplyGamePatches(DreamcastGamePatches.RealBios, productId);
            else if (DreamcastReios.IpMetadata.IsMilCd())
                ApplyGamePatch(new(UseReios: false, TraceMessage: "Forcing real BIOS"), productId);
            else
                ApplyGamePatches(DreamcastGamePatches.HleBios, productId);
            ApplyGamePatches(DreamcastGamePatches.Broadcast, productId);
            ApplyGamePatches(DreamcastGamePatches.ConsoleAfterBroadcast, productId);
        }
        else if (Sh4.Platform.IsArcade)
            ApplyGamePatches(DreamcastGamePatches.Arcade, productId);
    }

    private static void ApplyGamePatches(
        IReadOnlyDictionary<string, DreamcastGamePatch[]> catalogue, string productId)
    {
        if (!catalogue.TryGetValue(productId, out var patches))
            return;
        foreach (DreamcastGamePatch patch in patches)
            ApplyGamePatch(patch, productId);
    }

    private static void ApplyGamePatch(DreamcastGamePatch patch, string productId)
    {
        if (patch.RequireFourthDisc &&
            !DreamcastReios.IpMetadata.DiscNumber[..5].SequenceEqual("4/4  "u8))
            return;
        if (patch.TraceMessage is { } message)
        {
            if (patch.PerPixelLayers is { } layers)
                Trace.TraceInformation(message, layers);
            else
                Trace.TraceInformation(message, productId);
        }
        if (patch.RenderToTextureBuffer is { } renderToTextureBuffer)
            DreamcastOptions.RenderToTextureBuffer.Override(renderToTextureBuffer);
        if (patch.TranslucentPolygonDepthMask is { } translucentPolygonDepthMask)
            DreamcastOptions.TranslucentPolygonDepthMask.Override(translucentPolygonDepthMask);
        if (patch.ExtraDepthScale is { } extraDepthScale)
            DreamcastOptions.ExtraDepthScale.Override(extraDepthScale);
        if (patch.Region is { } region)
            DreamcastOptions.Region.Override(region);
        if (patch.Cable is { } cable)
            DreamcastOptions.Cable.Override(cable);
        if (patch.UseReios is { } useReios)
            DreamcastOptions.UseReios.Override(useReios);
        if (patch.Broadcast is { } broadcast)
            DreamcastOptions.Broadcast.Override(broadcast);
        if (patch.EmulateFramebuffer is { } emulateFramebuffer)
            DreamcastOptions.EmulateFramebuffer.Override(emulateFramebuffer);
        if (patch.Language is { } language)
            DreamcastOptions.Language.Override(language);
        if (patch.NativeDepthInterpolation is { } nativeDepthInterpolation)
            DreamcastOptions.NativeDepthInterpolation.Override(nativeDepthInterpolation);
        if (patch.PerPixelLayers is { } perPixelLayers)
            DreamcastOptions.PerPixelLayers.Override(perPixelLayers);
        if (patch.UseDCNet is { } useDCNet)
            DreamcastOptions.UseDCNet.Override(useDCNet);
        if (patch.WidescreenGameHacks is { } widescreenGameHacks)
            DreamcastOptions.WidescreenGameHacks.Override(widescreenGameHacks);
        if (patch.ForceFreePlay is { } forceFreePlay)
            DreamcastOptions.ForceFreePlay.Override(forceFreePlay);
        if (patch.MuteAudio is { } muteAudio)
            DreamcastSettings.Aica.MuteAudio = muteAudio;
    }
}
