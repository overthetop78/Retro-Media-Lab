using System.IO;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services;

/// <summary>Générateur privé du modèle, avec état sauvegardable.</summary>
internal sealed partial class M58820PRandom
{
    private const int Modulus = int.MaxValue;
    private const int InitialSeed = 161803398;
    private const int StateSize = 56;
}
