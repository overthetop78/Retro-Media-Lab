namespace RetroMediaLab.Chips.Video.VLSI.VL86C310.Interfaces;
/// <summary>Contrat matériel du composant Vl86C310Fifo ; aucune ressource hôte n'est possédée par ce contrat.</summary>
public interface IVl86C310Fifo
{
    int Count { get; }

    int Capacity { get; }

    void Clear();
    void Supply(ReadOnlySpan<uint> words);
    bool TryTake(out uint word);
}
