namespace RetroMediaLab.Chips.CPU.Sharp.SM5A.Services;

public sealed partial class Sm5A
{
    /// <summary>Capture la RAM de données du MCU, sans exposer son tampon interne.</summary>
    public byte[] CaptureDataMemory() => _ram.ToArray();

    /// <summary>Restaure un contexte mémoire composé de quartets, sans modifier l'exécution.</summary>
    public void RestoreDataMemory(ReadOnlySpan<byte> memory)
    {
        if (memory.Length != _ram.Length) throw new ArgumentException(nameof(memory));
        foreach (var value in memory)
            if (value > 15) throw new ArgumentOutOfRangeException(nameof(memory));
        memory.CopyTo(_ram);
    }
}
