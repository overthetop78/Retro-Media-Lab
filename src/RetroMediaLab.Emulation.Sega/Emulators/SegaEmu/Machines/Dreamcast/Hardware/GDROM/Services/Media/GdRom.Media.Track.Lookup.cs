using System.Runtime.CompilerServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.GDROM;

public sealed unsafe partial class GdRomMedia
{
    private sealed class TrackLookup
    {
        private readonly record struct TrackRange(uint Start, uint EndExclusive, int TrackIndex);
        private readonly uint[] _boundaries;
        private readonly TrackRange[] _ranges;
        private readonly int _boundaryCount;
        private int _lastInterval = -1;

        internal TrackLookup(GdRomMediaTrack[] tracks)
        {
            _boundaries = new uint[checked(tracks.Length * 2 + 2)];
            _boundaries[^1] = uint.MaxValue;
            for (int index = 0; index < tracks.Length; index++)
            {
                _boundaries[index * 2] = tracks[index].StartFad;
                _boundaries[index * 2 + 1] = tracks[index].EndFadExclusive;
            }
            Array.Sort(_boundaries);
            int unique = 0;
            foreach (uint boundary in _boundaries)
            {
                if (unique == 0 || _boundaries[unique - 1] != boundary)
                    _boundaries[unique++] = boundary;
            }
            _boundaryCount = unique;
            _ranges = new TrackRange[Math.Max(0, unique - 1)];
            for (int interval = 0; interval < _ranges.Length; interval++)
            {
                int selected = -1;
                uint start = _boundaries[interval];
                // Preserve the original reverse scan priority, including overlaps.
                for (int index = tracks.Length - 1; index >= 0; index--)
                {
                    if (start >= tracks[index].StartFad && start < tracks[index].EndFadExclusive)
                    {
                        selected = index;
                        break;
                    }
                }
                _ranges[interval] = new TrackRange(start, _boundaries[interval + 1], selected);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int Find(uint fad)
        {
            int interval = _lastInterval;
            if (interval >= 0)
            {
                ref readonly TrackRange range = ref _ranges[interval];
                if (fad >= range.Start && fad < range.EndExclusive)
                    return range.TrackIndex;
            }
            return FindUncached(fad);
        }

        private int FindUncached(uint fad)
        {
            int interval = Array.BinarySearch(_boundaries, 0, _boundaryCount, fad);
            if (interval < 0)
                interval = ~interval - 1;
            if ((uint)interval >= (uint)_ranges.Length)
                return -1;
            _lastInterval = interval;
            return _ranges[interval].TrackIndex;
        }
    }
}
