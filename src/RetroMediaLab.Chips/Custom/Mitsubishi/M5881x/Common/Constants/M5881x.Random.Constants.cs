using System.IO;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

/// <summary>Générateur privé du modèle, avec état sauvegardable.</summary>
internal sealed partial class M5881xRandom
{
    private const int Modulus = int.MaxValue;
    private const int InitialSeed = 161803398;
    private const int StateSize = 56;
}
