namespace RetroMediaLab.Chips.Controllers.Common.Interfaces;

/// <summary>Vue matérielle empruntée, sans représentation de conteneur ni copie de données.</summary>
public interface IDiskSector
{
    long Index { get; }
    ReadOnlyMemory<byte> Data { get; }
    int Cylinder { get; }
    int Head { get; }
    int Number { get; }
    bool? IntegrityValid { get; }
    byte? DiagnosticCode { get; }
    ReadOnlyMemory<byte> RecordedErrorCheckCode { get; }
    ReadOnlyMemory<byte> RecordedDataPrefix { get; }
    bool? HeaderIntegrityValid { get; }
    bool? DataIntegrityValid { get; }
    bool? DeletedDataMark { get; }
    byte? RecordedSizeCode { get; }
}
