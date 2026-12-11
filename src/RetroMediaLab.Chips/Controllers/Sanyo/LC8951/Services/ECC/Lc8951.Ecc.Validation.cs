namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private bool ValidateSectorEcc(Span<byte> sector)
    {
        Span<byte> errors = stackalloc byte[SerialErrorBytes];
        errors.Clear();
        bool mode2 = _decoder.Format != Lc8951SectorFormat.Mode1;
        bool valid = true;
        for (int plane = 0; plane < HostWordBytes; plane++)
        {
            if ((_decoder.Control0 & Control0CorrectionQ) != 0)
                valid &= CorrectEccQPlane(sector, errors, plane, mode2, false, false, validateOnly: true).Valid;
            if ((_decoder.Control0 & Control0CorrectionP) != 0)
                valid &= CorrectEccPPlane(sector, errors, plane, mode2, false, false, validateOnly: true).Valid;
        }
        return valid;
    }
}
