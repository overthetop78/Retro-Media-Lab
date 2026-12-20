using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;

/// <summary>Une seule puce partage ses voies lecture et ecriture entre les commandes de la carte.</summary>
public sealed class Aic250 : IAic250
{
    internal Aic250ReadSynchronizer ReadSynchronizer { get; } = new();
    internal Aic250ReadPipeline ReadPipeline { get; } = new();
    internal Aic250WriteEncoder WriteEncoder { get; } = new();

    public bool ClockReadSynchronization(bool cell, bool readGate)
        => ReadSynchronizer.ClockCell(cell, readGate);
    public bool ClockReadPipeline(bool cell) => ReadPipeline.ClockCell(cell);
    public byte ClockWriteBit(bool data, bool writeAddressMark)
        => WriteEncoder.ClockBit(data, writeAddressMark);

    /// <summary>Rearmement de la seule recherche du preambule, sans reset des pipelines.</summary>
    public void ResetReadSynchronization() => ReadSynchronizer.Reset();

    /// <summary>RG inactif libere l’acquisition et AMD ; les pipelines ne sont pas un reset de commande.</summary>
    public void SetReadGate(bool active)
    {
        if (!active) ReadSynchronizer.Reset();
    }
}
