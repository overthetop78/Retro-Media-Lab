namespace RetroMediaLab.Chips.Controllers.Sanyo.LC8951;

public sealed partial class Lc8951
{
    private static Lc8951DecoderMode GetDecoderMode(byte control)
    {
        if ((control & Control0Decode) == 0) return Lc8951DecoderMode.Disabled;
        bool write = (control & Control0BufferWrite) != 0;
        bool correction = (control & (Control0CorrectionP | Control0CorrectionQ)) != 0;
        if (correction)
            return write ? Lc8951DecoderMode.RealTimeCorrection : Lc8951DecoderMode.RepeatedCorrection;
        return write ? Lc8951DecoderMode.WriteOnly : Lc8951DecoderMode.Monitor;
    }
}
