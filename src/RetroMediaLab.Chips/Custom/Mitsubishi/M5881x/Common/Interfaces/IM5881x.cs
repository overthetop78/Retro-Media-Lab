using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Interfaces;

/// <summary>API fonctionnelle de la famille ; les modèles sélectionnés restent internes.</summary>
public interface IM5881x
{
    int Width { get; }
    int Height { get; }
    int FramesPerSecond { get; }
    int SampleRate { get; }
    /// <summary>Image BGRA à alpha opaque, empruntée jusqu'au prochain appel d'exécution.</summary>
    ReadOnlyMemory<byte> Video { get; }
    /// <summary>Échantillons mono de la dernière trame, dans un tampon réutilisé.</summary>
    ReadOnlyMemory<short> Audio { get; }
    void SetInput(in M5881xInput input);
    void Reset();
    void RunFrame();
    byte[] CaptureState();
    void RestoreState(ReadOnlySpan<byte> context);
}
