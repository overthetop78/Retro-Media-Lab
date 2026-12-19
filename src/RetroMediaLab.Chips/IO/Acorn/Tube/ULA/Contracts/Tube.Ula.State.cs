namespace RetroMediaLab.Chips.IO.Acorn.Tube.ULA.Contracts;

/// <summary>État des files, niveaux et transactions de bus du Tube ; aucun raccordement logiciel.</summary>
public sealed record TubeUlaState
{
    public required int Version { get; init; }
    public required byte[][] ToHost { get; init; }
    public required byte[][] ToParasite { get; init; }
    public required byte[] LastHost { get; init; }
    public required byte[] LastParasite { get; init; }
    public required byte Control { get; init; }
    public required bool HostReset { get; init; }
    public required bool ResetHeld { get; init; }
    public required bool HostIrq { get; init; }
    public required bool ParasiteIrq { get; init; }
    public required bool ParasiteNmi { get; init; }
    public required bool HostThreeAvailable { get; init; }
    public required bool ParasiteThreeAvailable { get; init; }
    public required bool HostThreeSpace { get; init; }
    public required bool ParasiteThreeSpace { get; init; }
    public required bool HostPhase2High { get; init; }
    public required bool HostTransferActive { get; init; }
    public required bool HostReading { get; init; }
    public required int HostRegister { get; init; }
    public required byte HostWriteData { get; init; }
    public required byte HostData { get; init; }
    public required bool ParasiteReadStrobeHigh { get; init; }
    public required bool ParasiteWriteStrobeHigh { get; init; }
    public required bool ParasiteSelected { get; init; }
    public required bool ParasiteDmaAcknowledged { get; init; }
    public required bool ParasiteReading { get; init; }
    public required bool ParasiteWriting { get; init; }
    public required bool ParasiteReadDma { get; init; }
    public required bool ParasiteWriteDma { get; init; }
    public required int ParasiteReadRegister { get; init; }
    public required int ParasiteWriteRegister { get; init; }
    public required byte ParasiteWriteData { get; init; }
    public required byte ParasiteData { get; init; }
}
