using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4Mmu
{
    private ulong[] _publishedNativePages = [];
    private int[] _publishedNativeGroups = [];
    private int _publishedNativeGroupCount;

    private void TrackNativeTranslation(int page)
    {
        const int bitsPerGroup = sizeof(ulong) * 8;
        if (_publishedNativePages.Length == 0)
        {
            int groups = (_addressLookupTable.Length / 2 + bitsPerGroup - 1) / bitsPerGroup;
            _publishedNativePages = new ulong[groups];
            _publishedNativeGroups = new int[groups];
        }

        int group = page / bitsPerGroup;
        ulong bits = _publishedNativePages[group];
        if (bits == 0)
            _publishedNativeGroups[_publishedNativeGroupCount++] = group;
        _publishedNativePages[group] = bits | (1UL << (page % bitsPerGroup));
    }

    private void ClearPublishedNativeTranslations(bool full)
    {
        const int bitsPerGroup = sizeof(ulong) * 8;
        if (full)
            Array.Clear(_addressLookupTable, 0, _addressLookupTable.Length / 2);

        for (int i = 0; i < _publishedNativeGroupCount; i++)
        {
            int group = _publishedNativeGroups[i];
            if (!full)
            {
                for (ulong bits = _publishedNativePages[group]; bits != 0; bits &= bits - 1)
                    _addressLookupTable[group * bitsPerGroup + BitOperations.TrailingZeroCount(bits)] = 0;
            }
            _publishedNativePages[group] = 0;
        }
        _publishedNativeGroupCount = 0;
    }
}
