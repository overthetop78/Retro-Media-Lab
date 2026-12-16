using System.Collections.ObjectModel;
using RetroMediaLab.MediaEngine.Enums;

namespace RetroMediaLab.MediaEngine.Contracts;

public sealed class OpticalCdAcquisitionResult
{
    public OpticalCdAcquisitionResult(IReadOnlyList<string> files,
        IReadOnlyList<OpticalMetadataAcquisition> metadata,
        IReadOnlyList<OpticalCdTextPack> cdTextPacks)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(cdTextPacks);
        Files = Array.AsReadOnly(files.ToArray());
        Metadata = Array.AsReadOnly(metadata.ToArray());
        CdTextPacks = Array.AsReadOnly(cdTextPacks.ToArray());
    }
    public IReadOnlyList<string> Files { get; }
    public IReadOnlyList<OpticalMetadataAcquisition> Metadata { get; }
    public IReadOnlyList<OpticalCdTextPack> CdTextPacks { get; }
    public bool HasCompleteMetadata => Metadata.All(item =>
        item.State is OpticalMetadataAcquisitionState.Acquired or OpticalMetadataAcquisitionState.Absent
        && item.Diagnostic is null
        && item.PreservationDiagnostic is null
        && item.VerificationState is null or OpticalMetadataAcquisitionState.Acquired or OpticalMetadataAcquisitionState.Absent
        && item.VerificationDiagnostic is null);
}
