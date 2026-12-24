using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

public interface IYx5200MediaProvider
{
    // Catalog order is the physical order supplied by the host, not a chip-side filename sort.
    IReadOnlyList<Yx5200MediaDevice> AvailableDevices { get; }
    ushort? FirmwareVersion { get; }
    IReadOnlyList<ushort> GetTracks(Yx5200MediaDevice device, Yx5200MediaKind kind, ushort folder);
    // False means no matching track. A found but undecodable track returns true with null.
    // Any non-null playback is transferred to the caller, which must dispose it, including on failure.
    bool OpenTrack(Yx5200MediaAddress address, CancellationToken cancellation, out IYx5200AudioPlayback? playback);
}
