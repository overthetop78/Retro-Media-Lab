using Aic250WriteEncoder = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Write.Services.Aic250WriteEncoder;
using Aic250ReadSynchronizer = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services.Aic250ReadSynchronizer;
using Aic250ReadPipeline = RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Modules.Read.Services.Aic250ReadPipeline;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;

/// <summary>Une seule puce partage ses voies lecture et ecriture entre les commandes de la carte.</summary>
public sealed partial class Aic250
{
    private Aic250ReadSynchronizer ReadSynchronizer { get; } = new();
    private Aic250ReadPipeline ReadPipeline { get; } = new();
    private Aic250WriteEncoder WriteEncoder { get; } = new();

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
