using System.Security.Cryptography;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;

internal sealed partial class MapleConfiguration
{

    private void VmuDigest()
    {
        if (!_owner.Settings.GgpoEnabled)
            return;
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        for (int bus = 0; bus < MapleBusConstants.PortCount; bus++)
        for (int port = 0; port < 6; port++)
        {
            if (_owner.Interface.Devices[bus, port] is { } device)
            {
                ReadOnlyMemory<byte>? data = device.GetData();
                if (data is { } bytes)
                    digest.AppendData(bytes.Span);
            }
        }
        digest.GetHashAndReset().CopyTo(_owner.Settings.VmuDigest, 0);
    }

}
