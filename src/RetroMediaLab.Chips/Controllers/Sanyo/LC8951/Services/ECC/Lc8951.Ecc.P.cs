namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static (int Corrected, bool Valid) CorrectEccPPlane(
        Span<byte> sector, Span<byte> erasures, int plane, bool mode2, bool detection, bool useErasures, bool validateOnly = false)
    {
        Span<int> positions = stackalloc int[EccPCodewordSize];
        int corrected = 0;
        bool valid = true;
        for (int major = plane; major < EccPMajorCount; major += HostWordBytes)
        {
            int index = (major >> 1) * EccPMajorMultiplier + (major & 1);
            for (int minor = 0; minor < EccPMinorCount; minor++)
            {
                positions[minor] = EccDataOffset + index;
                index += EccPMinorIncrement;
            }
            positions[EccPMinorCount] = EccPOffset + major;
            positions[EccPMinorCount + 1] = EccPOffset + EccPMajorCount + major;
            var result = CorrectEccWord(sector, erasures, positions, mode2, detection, useErasures, validateOnly);
            corrected += result.Corrected;
            valid &= result.Valid;
        }
        return (corrected, valid);
    }
}
