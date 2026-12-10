using System.Collections.ObjectModel;

namespace RetroMediaLab.MediaEngine.Contracts;

/// <summary>Contains the ordered neutral flux revolutions of one physical track.</summary>
public sealed record MediaFluxTrackData
{
    public MediaFluxTrackData(IReadOnlyList<MediaFluxRevolutionData> revolutions)
    {
        ArgumentNullException.ThrowIfNull(revolutions);
        if (revolutions.Count == 0 || revolutions.Any(revolution => revolution is null))
            throw new ArgumentException("A flux track requires at least one revolution.", nameof(revolutions));
        Revolutions = new ReadOnlyCollection<MediaFluxRevolutionData>(revolutions.ToArray());
    }

    public IReadOnlyList<MediaFluxRevolutionData> Revolutions { get; }
    /// <summary>Codage connu du média ; null lorsque le flux ne le décrit pas.</summary>
    public string? EncodingId { get; init; }
    /// <summary>Durée nominale connue de cellule en nanosecondes ; zéro si inconnue.</summary>
    public uint BitCellNanoseconds { get; init; }
}
