using RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Interfaces;

namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC250.Services;

/// <summary>Une seule puce partage ses voies lecture et ecriture entre les commandes de la carte.</summary>
public sealed class Aic250 : IAic250
{
    public Aic250ReadSynchronizer ReadSynchronizer { get; } = new();
    public Aic250ReadPipeline ReadPipeline { get; } = new();
    public Aic250WriteEncoder WriteEncoder { get; } = new();

    /// <summary>Rearmement de la seule recherche du preambule, sans reset des pipelines.</summary>
    public void ResetReadSynchronization() => ReadSynchronizer.Reset();

    /// <summary>RG inactif libere l’acquisition et AMD ; les pipelines ne sont pas un reset de commande.</summary>
    public void SetReadGate(bool active)
    {
        if (!active) ReadSynchronizer.Reset();
    }
}
