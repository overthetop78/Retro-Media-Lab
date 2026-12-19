namespace RetroMediaLab.Chips.CPU.ARM.ARM250.Modules.VLSI.VIDC.Common.Interfaces;
/// <summary>Contrat matériel du composant VidcFifo ; aucune ressource hôte n'est possédée par ce contrat.</summary>
public interface IVidcFifo
{
    int Count { get; }

    int Capacity { get; }

    void Clear();
    void Supply(ReadOnlySpan<uint> words);
    bool TryTake(out uint word);
}
