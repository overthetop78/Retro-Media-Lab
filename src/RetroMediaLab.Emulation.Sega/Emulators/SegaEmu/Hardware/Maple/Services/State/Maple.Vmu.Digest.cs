using System.Security.Cryptography;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal static partial class MapleConfiguration
{

    private static void VmuDigest()
    {
        if (!MapleSettings.GgpoEnabled)
            return;
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        for (int bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (int port = 0; port < 6; port++)
        {
            if (MapleInterface.Devices[bus, port] is { } device)
            {
                ReadOnlyMemory<byte>? data = device.GetData();
                if (data is { } bytes)
                    digest.AppendData(bytes.Span);
            }
        }
        digest.GetHashAndReset().CopyTo(MapleSettings.VmuDigest, 0);
    }

}
