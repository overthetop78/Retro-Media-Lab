using RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Services;

namespace RetroMediaLab.Chips.Logic.TexasInstruments.SN74xx.SN74S163.Contracts;

/// <summary>Immutable repeating input levels supplied by the board.</summary>
/// <remarks>Each byte encodes CLR high in bit 0, LOAD high in bit 1,
/// ENP in bit 2, ENT in bit 3 and parallel input data in bits 4 through 7.
/// The motif advances once per source clock period. Construction snapshots
/// the motif into the existing internal precomputed table.</remarks>
public sealed class Sn74S163PeriodicInputPattern
{
    internal Sn74S163PeriodicInputs Table { get; }

    public Sn74S163PeriodicInputPattern(ReadOnlySpan<byte> levels, int maximumPeriods)
    {
        Table = new Sn74S163PeriodicInputs(levels, maximumPeriods);
    }
}
