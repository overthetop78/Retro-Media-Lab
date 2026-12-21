using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void ApplyGamePatches()
    {
        string productId = Settings.Content.GameId;
        Trace.TraceInformation($"Game ID is [{productId}]");
        if (Sh4.Platform.IsConsole)
        {
            ApplyGamePatches(DreamcastGamePatches.ConsoleBeforeContent, productId);
            ConfigureContentRegion();
            if (!ConfigureContentCable() &&
                Options.Cable.Value <= DreamcastConfigurationConstants.LastVgaCable)
                ApplyGamePatches(DreamcastGamePatches.Vga, productId);
            if (Options.Cable.Value == DreamcastConfigurationConstants.RgbCable)
                ApplyGamePatches(DreamcastGamePatches.Rgb, productId);
            if (DreamcastGamePatches.RealBios.ContainsKey(productId))
                ApplyGamePatches(DreamcastGamePatches.RealBios, productId);
            else if (Reios.IpMetadata.IsMilCd())
                ApplyGamePatch(new(UseReios: false, TraceMessage: "Forcing real BIOS"), productId);
            else
                ApplyGamePatches(DreamcastGamePatches.HleBios, productId);
            ApplyGamePatches(DreamcastGamePatches.Broadcast, productId);
            ApplyGamePatches(DreamcastGamePatches.ConsoleAfterBroadcast, productId);
        }
        else if (Sh4.Platform.IsArcade)
            ApplyGamePatches(DreamcastGamePatches.Arcade, productId);
    }

    private void ApplyGamePatches(
        IReadOnlyDictionary<string, DreamcastGamePatch[]> catalogue, string productId)
    {
        if (!catalogue.TryGetValue(productId, out var patches))
            return;
        foreach (DreamcastGamePatch patch in patches)
            ApplyGamePatch(patch, productId);
    }

    private void ApplyGamePatch(DreamcastGamePatch patch, string productId)
    {
        if (patch.RequireFourthDisc &&
            !Reios.IpMetadata.DiscNumber[..5].SequenceEqual("4/4  "u8))
            return;
        if (patch.TraceMessage is { } message)
        {
            if (patch.PerPixelLayers is { } layers)
                Trace.TraceInformation(message, layers);
            else
                Trace.TraceInformation(message, productId);
        }
        if (patch.RenderToTextureBuffer is { } renderToTextureBuffer)
            Options.RenderToTextureBuffer.Override(renderToTextureBuffer);
        if (patch.TranslucentPolygonDepthMask is { } translucentPolygonDepthMask)
            Options.TranslucentPolygonDepthMask.Override(translucentPolygonDepthMask);
        if (patch.ExtraDepthScale is { } extraDepthScale)
            Options.ExtraDepthScale.Override(extraDepthScale);
        if (patch.Region is { } region)
            Options.Region.Override(region);
        if (patch.Cable is { } cable)
            Options.Cable.Override(cable);
        if (patch.UseReios is { } useReios)
            Options.UseReios.Override(useReios);
        if (patch.Broadcast is { } broadcast)
            Options.Broadcast.Override(broadcast);
        if (patch.EmulateFramebuffer is { } emulateFramebuffer)
            Options.EmulateFramebuffer.Override(emulateFramebuffer);
        if (patch.Language is { } language)
            Options.Language.Override(language);
        if (patch.NativeDepthInterpolation is { } nativeDepthInterpolation)
            Options.NativeDepthInterpolation.Override(nativeDepthInterpolation);
        if (patch.PerPixelLayers is { } perPixelLayers)
            Options.PerPixelLayers.Override(perPixelLayers);
        if (patch.UseDCNet is { } useDCNet)
            Options.UseDCNet.Override(useDCNet);
        if (patch.WidescreenGameHacks is { } widescreenGameHacks)
            Options.WidescreenGameHacks.Override(widescreenGameHacks);
        if (patch.ForceFreePlay is { } forceFreePlay)
            Options.ForceFreePlay.Override(forceFreePlay);
        if (patch.MuteAudio is { } muteAudio)
            Settings.Aica.MuteAudio = muteAudio;
    }
}
