namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Services;

public sealed partial class Upc82C711
{
    /// <summary>Fixed PUMP/PREN input: high selects the alternate values of datasheet table 5.8.</summary>
    public bool AlternatePrecompensation { get; }

    /// <summary>Nominal write precompensation in nanoseconds (82C711/712 table 5.8).</summary>
    public int WritePrecompensationNanoseconds => _rateControl switch
    {
        0 => 125,
        1 when _driveTypeHigh => 208,
        1 or 2 => AlternatePrecompensation ? 250 : 125,
        _ => AlternatePrecompensation || _driveTypeHigh ? 83 : 63
    };
}
