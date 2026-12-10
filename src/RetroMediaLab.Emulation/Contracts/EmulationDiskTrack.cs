namespace RetroMediaLab.Emulation.Contracts;

/// <summary>Piste physique d'un média, sans interprétation des registres d'un contrôleur.</summary>
public sealed record EmulationDiskTrack
{
    public EmulationDiskTrack(IReadOnlyList<EmulationDiskRevolution> revolutions)
    {
        ArgumentNullException.ThrowIfNull(revolutions);
        if (revolutions.Count == 0 || revolutions.Any(revolution => revolution is null))
            throw new ArgumentException(null, nameof(revolutions));
        Revolutions = Array.AsReadOnly(revolutions.ToArray());
    }

    public IReadOnlyList<EmulationDiskRevolution> Revolutions { get; }
    /// <summary>Codage connu du média ; null lorsque le flux ne le décrit pas.</summary>
    public string? EncodingId { get; init; }
    /// <summary>Durée nominale connue de cellule en nanosecondes ; zéro si inconnue.</summary>
    public uint BitCellNanoseconds { get; init; }
}
