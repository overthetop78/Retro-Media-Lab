using RetroMediaLab.Chips.Controllers.Common.Interfaces;
using RetroMediaLab.MediaEngine.Contracts;

namespace RetroMediaLab.Emulation.Services;

/// <summary>Raccordement matériel au secteur canonique : aucune donnée ni aucun diagnostic recopié.</summary>
internal sealed class EmulationDiskSectorView(MediaDiskSector sector) : IDiskSector
{
    internal MediaDiskSector Source => sector;

    internal static MediaDiskSector Materialize(IDiskSector value) => value is EmulationDiskSectorView view ? view.Source
        : new MediaDiskSector(value.Index, value.Data, value.Cylinder, value.Head, value.Number, value.IntegrityValid, value.DiagnosticCode)
        {
            RecordedErrorCheckCode = value.RecordedErrorCheckCode,
            RecordedDataPrefix = value.RecordedDataPrefix,
            HeaderIntegrityValid = value.HeaderIntegrityValid,
            DataIntegrityValid = value.DataIntegrityValid,
            DeletedDataMark = value.DeletedDataMark,
            RecordedSizeCode = value.RecordedSizeCode
        };

    public long Index => sector.Index;
    public ReadOnlyMemory<byte> Data => sector.Data;
    public int Cylinder => sector.Cylinder;
    public int Head => sector.Head;
    public int Number => sector.Number;
    public bool? IntegrityValid => sector.IntegrityValid;
    public byte? DiagnosticCode => sector.DiagnosticCode;
    public ReadOnlyMemory<byte> RecordedErrorCheckCode => sector.RecordedErrorCheckCode;
    public ReadOnlyMemory<byte> RecordedDataPrefix => sector.RecordedDataPrefix;
    public bool? HeaderIntegrityValid => sector.HeaderIntegrityValid;
    public bool? DataIntegrityValid => sector.DataIntegrityValid;
    public bool? DeletedDataMark => sector.DeletedDataMark;
    public byte? RecordedSizeCode => sector.RecordedSizeCode;
}
