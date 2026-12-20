using System.Diagnostics;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    private static void ConfigureContentRegion()
    {
        ReadOnlySpan<byte> areas = DreamcastReios.IpMetadata.AreaSymbols;
        bool regionUsa = areas.Contains((byte)'U');
        bool regionEurope = areas.Contains((byte)'E');
        bool regionJapan = areas.Contains((byte)'J');
        if (regionUsa || regionEurope || regionJapan)
        {
            switch (DreamcastOptions.Region.Value)
            {
            case DreamcastConfigurationConstants.JapanRegion:
                if (!regionJapan)
                {
                    Trace.TraceInformation($"Japan region not supported. Using {(regionUsa ? "USA" : "Europe")} instead");
                    DreamcastOptions.Region.Override(regionUsa ? DreamcastConfigurationConstants.UsaRegion : DreamcastConfigurationConstants.EuropeRegion);
                }
                break;
            case DreamcastConfigurationConstants.UsaRegion:
                if (!regionUsa)
                {
                    Trace.TraceInformation($"USA region not supported. Using {(regionEurope ? "Europe" : "Japan")} instead");
                    DreamcastOptions.Region.Override(regionEurope ? DreamcastConfigurationConstants.EuropeRegion : DreamcastConfigurationConstants.JapanRegion);
                }
                break;
            case DreamcastConfigurationConstants.EuropeRegion:
                if (!regionEurope)
                {
                    Trace.TraceInformation($"Europe region not supported. Using {(regionUsa ? "USA" : "Japan")} instead");
                    DreamcastOptions.Region.Override(regionUsa ? DreamcastConfigurationConstants.UsaRegion : DreamcastConfigurationConstants.JapanRegion);
                }
                break;
            case DreamcastConfigurationConstants.AutomaticRegion:
                if (regionUsa)
                    DreamcastOptions.Region.Override(DreamcastConfigurationConstants.UsaRegion);
                else if (regionEurope)
                    DreamcastOptions.Region.Override(DreamcastConfigurationConstants.EuropeRegion);
                else
                    DreamcastOptions.Region.Override(DreamcastConfigurationConstants.JapanRegion);
                break;
            }
        }
        else
            Trace.TraceWarning("No region specified in IP.BIN");
        if (DreamcastOptions.Broadcast.Value == DreamcastConfigurationConstants.AutomaticBroadcast)
            DreamcastOptions.Broadcast.Override(DreamcastOptions.Region.Value == DreamcastConfigurationConstants.EuropeRegion
                ? DreamcastConfigurationConstants.PalBroadcast : DreamcastConfigurationConstants.NtscBroadcast);
    }

    private static bool ConfigureContentCable()
    {
        if (DreamcastOptions.Cable.Value <= DreamcastConfigurationConstants.LastVgaCable &&
            !DreamcastReios.IpMetadata.SupportsVga())
        {
            Trace.TraceInformation("Game doesn't support VGA. Using TV Composite instead");
            DreamcastOptions.Cable.Override(DreamcastConfigurationConstants.CompositeCable);
            return true;
        }
        return false;
    }
}
