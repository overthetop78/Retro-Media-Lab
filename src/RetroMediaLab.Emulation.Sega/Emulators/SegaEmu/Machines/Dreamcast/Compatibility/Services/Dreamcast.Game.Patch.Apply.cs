using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.Diagnostics;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Contracts;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Compatibility.Dictionaries;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void ApplyGamePatches()
    {
        string productId = Settings.Content.GameId;
        Trace.TraceInformation(ErrorMessages.GamePatchProductId(productId));
        ApplyGamePatches(DreamcastGamePatches.ConsoleBeforeContent, productId);
        ConfigureContentRegion();
        if (!ConfigureContentCable() &&
            Options.Cable.Value <= DreamcastConfigurationConstants.LastVgaCable)
            ApplyGamePatches(DreamcastGamePatches.Vga, productId);
        if (Options.Cable.Value == DreamcastConfigurationConstants.RgbCable)
            ApplyGamePatches(DreamcastGamePatches.Rgb, productId);
        if (!ApplyGamePatches(DreamcastGamePatches.RealBios, productId))
        {
            if (Reios.IpMetadata.IsMilCd())
                ApplyGamePatch(new(UseReios: false, TraceMessageKey: CoreErrorResourceKeys.GamePatchRealBios), productId);
            else
                ApplyGamePatches(DreamcastGamePatches.HleBios, productId);
        }
        ApplyGamePatches(DreamcastGamePatches.Broadcast, productId);
        ApplyGamePatches(DreamcastGamePatches.ConsoleAfterBroadcast, productId);
    }

    private bool ApplyGamePatches(
        IReadOnlyDictionary<string, DreamcastGamePatch[]> catalogue, string productId)
    {
        if (!catalogue.TryGetValue(productId, out var patches))
            return false;
        foreach (DreamcastGamePatch patch in patches)
            ApplyGamePatch(patch, productId);
        return true;
    }

    private void ApplyGamePatch(DreamcastGamePatch patch, string productId)
    {
        if (patch.TraceMessageKey is { } messageKey)
        {
            if (patch.PerPixelLayers is { } layers)
                Trace.TraceInformation(ExceptionText.Get(messageKey, layers));
            else
                Trace.TraceInformation(ExceptionText.Get(messageKey, productId));
        }
        if (patch.RenderToTextureBuffer is { } renderToTextureBuffer)
            Options.RenderToTextureBuffer.Override(renderToTextureBuffer);
        if (patch.TranslucentPolygonDepthMask is { } translucentPolygonDepthMask)
            Options.TranslucentPolygonDepthMask.Override(translucentPolygonDepthMask);
        if (patch.ExtraDepthScale is { } extraDepthScale)
            Options.ExtraDepthScale.Override(extraDepthScale);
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
    }
}
