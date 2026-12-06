using RetroMediaLab.Chips.Audio.YueXin.YX5200.Contracts;
using RetroMediaLab.Chips.Audio.YueXin.YX5200.Enums;

namespace RetroMediaLab.Chips.Audio.YueXin.YX5200.Interfaces;

public interface IYx5200MediaProvider
{
    // Catalog order is the physical order supplied by the host, not a chip-side filename sort.
    IReadOnlyList<Yx5200MediaDevice> AvailableDevices { get; }
    ushort? FirmwareVersion { get; }
    IReadOnlyList<ushort> GetTracks(Yx5200MediaDevice device, Yx5200MediaKind kind, ushort folder);
    // A found track that cannot be decoded returns true and a null playback object.
    bool OpenTrack(Yx5200MediaAddress address, CancellationToken cancellation, out IYx5200AudioPlayback? playback);
}
