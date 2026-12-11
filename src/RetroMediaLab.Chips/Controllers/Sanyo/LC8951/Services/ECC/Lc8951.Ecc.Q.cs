namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static (int Corrected, bool Valid) CorrectEccQPlane(
        Span<byte> sector, Span<byte> erasures, int plane, bool mode2, bool detection, bool useErasures, bool validateOnly = false)
    {
        Span<int> positions = stackalloc int[EccQCodewordSize];
        const int sourceSize = EccQMajorCount * EccQMinorCount;
        int corrected = 0;
        bool valid = true;
        for (int major = plane; major < EccQMajorCount; major += HostWordBytes)
        {
            int index = (major >> 1) * EccQMajorMultiplier + (major & 1);
            for (int minor = 0; minor < EccQMinorCount; minor++)
            {
                positions[minor] = EccDataOffset + index;
                index += EccQMinorIncrement;
                if (index >= sourceSize) index -= sourceSize;
            }
            positions[EccQMinorCount] = EccQOffset + major;
            positions[EccQMinorCount + 1] = EccQOffset + EccQMajorCount + major;
            var result = CorrectEccWord(sector, erasures, positions, mode2, detection, useErasures, validateOnly);
            corrected += result.Corrected;
            valid &= result.Valid;
        }
        return (corrected, valid);
    }
}
