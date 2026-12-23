using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.Diagnostics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private void ConfigureContentRegion()
    {
        ReadOnlySpan<byte> areas = Reios.IpMetadata.AreaSymbols;
        bool regionUsa = areas.Contains((byte)'U');
        bool regionEurope = areas.Contains((byte)'E');
        bool regionJapan = areas.Contains((byte)'J');
        if (regionUsa || regionEurope || regionJapan)
        {
            switch (Options.Region.Value)
            {
            case DreamcastConfigurationConstants.JapanRegion:
                if (!regionJapan)
                {
                    Trace.TraceInformation(ExceptionText.Get(regionUsa ? CoreErrorResourceKeys.GamePatchJapanToUsa : CoreErrorResourceKeys.GamePatchJapanToEurope));
                    Options.Region.Override(regionUsa ? DreamcastConfigurationConstants.UsaRegion : DreamcastConfigurationConstants.EuropeRegion);
                }
                break;
            case DreamcastConfigurationConstants.UsaRegion:
                if (!regionUsa)
                {
                    Trace.TraceInformation(ExceptionText.Get(regionEurope ? CoreErrorResourceKeys.GamePatchUsaToEurope : CoreErrorResourceKeys.GamePatchUsaToJapan));
                    Options.Region.Override(regionEurope ? DreamcastConfigurationConstants.EuropeRegion : DreamcastConfigurationConstants.JapanRegion);
                }
                break;
            case DreamcastConfigurationConstants.EuropeRegion:
                if (!regionEurope)
                {
                    Trace.TraceInformation(ExceptionText.Get(regionUsa ? CoreErrorResourceKeys.GamePatchEuropeToUsa : CoreErrorResourceKeys.GamePatchEuropeToJapan));
                    Options.Region.Override(regionUsa ? DreamcastConfigurationConstants.UsaRegion : DreamcastConfigurationConstants.JapanRegion);
                }
                break;
            case DreamcastConfigurationConstants.AutomaticRegion:
                if (regionUsa)
                    Options.Region.Override(DreamcastConfigurationConstants.UsaRegion);
                else if (regionEurope)
                    Options.Region.Override(DreamcastConfigurationConstants.EuropeRegion);
                else
                    Options.Region.Override(DreamcastConfigurationConstants.JapanRegion);
                break;
            }
        }
        else
            Trace.TraceWarning(ExceptionText.Get(CoreErrorResourceKeys.GamePatchMissingRegion));
        if (Options.Broadcast.Value == DreamcastConfigurationConstants.AutomaticBroadcast)
            Options.Broadcast.Override(Options.Region.Value == DreamcastConfigurationConstants.EuropeRegion
                ? DreamcastConfigurationConstants.PalBroadcast : DreamcastConfigurationConstants.NtscBroadcast);
    }

    private bool ConfigureContentCable()
    {
        if (Options.Cable.Value <= DreamcastConfigurationConstants.LastVgaCable &&
            !Reios.IpMetadata.SupportsVga())
        {
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.GamePatchVgaUnsupported));
            Options.Cable.Override(DreamcastConfigurationConstants.CompositeCable);
            return true;
        }
        return false;
    }
}
