using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;
using System.IO;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void VerifySector()
    {
        if (!TryAddress(out var block)) { Finish(C.IdNotFound); return; }
        try
        {
            Position(block, writing: false);
            if (!ReadBlock(block, Current.Buffer.AsSpan(0, C.SectorBytes)))
            { Finish(C.Uncorrectable); return; }
            Current.Reads++;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Finish(C.Uncorrectable);
            return;
        }
        CompleteSector();
        if (_remaining == 0) Finish();
        else Schedule(AtaPhase.Verifying);
    }
}
