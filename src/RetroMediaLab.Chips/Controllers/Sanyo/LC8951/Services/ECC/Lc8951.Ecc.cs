namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    // Sanyo §12.5: QDL, QDH, PDL, PDH, QEL, QEH, PEL, PEH, then EDC.
    private static (int Corrected, bool Valid) RunEccPhase(
        int phase, Span<byte> sector, Span<byte> erasures, bool mode2, byte control0, byte control1)
    {
        bool detection = (phase & EccErasurePhaseMask) == 0;
        bool q = (phase & EccPPhaseMask) == 0;
        byte requested = q ? Control0CorrectionQ : Control0CorrectionP;
        bool useErasures = (control0 & Control0ErasureRam) != 0;
        if ((control1 & Control1CorrectionWrite) == 0 || (control0 & requested) == 0
            || (detection ? (control0 & Control0CorrectionMode) == 0 : !useErasures))
            return (0, true);
        int plane = phase & EccPlaneMask;
        return q
            ? CorrectEccQPlane(sector, erasures, plane, mode2, detection, useErasures)
            : CorrectEccPPlane(sector, erasures, plane, mode2, detection, useErasures);
    }

    private static bool IsVirtualEccHeader(int position, bool mode2)
        => mode2 && position >= EccDataOffset && position < EccDataOffset + SectorHeaderSize;

    private static bool GetEccErasure(ReadOnlySpan<byte> erasures, int position)
        => (erasures[position >> ByteIndexShift] & (1 << (position & ByteBitMask))) != 0;

    private static void ClearEccErasure(Span<byte> erasures, int position)
        => erasures[position >> ByteIndexShift] &= unchecked((byte)~(1 << (position & ByteBitMask)));

    private static (int Corrected, bool Valid) CorrectEccWord(
        Span<byte> sector, Span<byte> erasures, ReadOnlySpan<int> positions,
        bool mode2, bool detection, bool useErasures, bool validateOnly = false)
    {
        Span<byte> storage = stackalloc byte[EccQCodewordSize];
        Span<byte> word = storage[..positions.Length];
        int first = -1, second = -1, erasureCount = 0;
        for (int i = 0; i < positions.Length; i++)
        {
            int position = positions[i];
            bool virtualHeader = IsVirtualEccHeader(position, mode2);
            word[i] = virtualHeader ? (byte)0 : sector[position];
            if (useErasures && !virtualHeader && GetEccErasure(erasures, position))
            {
                if (erasureCount == 0) first = i;
                else if (erasureCount == 1) second = i;
                erasureCount++;
            }
        }
        if (validateOnly)
        {
            CalculateSyndromes(word, out byte check0, out byte check1);
            return (0, (check0 | check1) == 0);
        }
        if (detection)
        {
            if (!TryCorrectSingleSymbol(word, out int corrected)) return (0, false);
            if (corrected < 0) return (0, true);
            int target = positions[corrected];
            if (IsVirtualEccHeader(target, mode2)) return (0, false);
            // Sanyo §11.11: a conflicting C2 location must not validate a detected correction.
            if (erasureCount != 0 && !GetEccErasure(erasures, target)) return (0, false);
            sector[target] = word[corrected];
            if (useErasures) ClearEccErasure(erasures, target);
            return (1, true);
        }
        if (!useErasures) return (0, true);
        if (erasureCount == 0)
        {
            CalculateSyndromes(word, out byte check0, out byte check1);
            return (0, (check0 | check1) == 0);
        }
        if (erasureCount > EccParitySymbols) return (0, false);
        bool valid = erasureCount == 1
            ? TryCorrectOneErasure(word, first)
            : TryCorrectTwoErasures(word, first, second);
        if (!valid) return (0, false);
        int changed = CommitEccErasure(sector, erasures, positions[first], word[first]);
        if (erasureCount == EccParitySymbols)
            changed += CommitEccErasure(sector, erasures, positions[second], word[second]);
        return (changed, true);
    }

    private static int CommitEccErasure(Span<byte> sector, Span<byte> erasures, int position, byte value)
    {
        int changed = sector[position] == value ? 0 : 1;
        sector[position] = value;
        ClearEccErasure(erasures, position);
        return changed;
    }
}
