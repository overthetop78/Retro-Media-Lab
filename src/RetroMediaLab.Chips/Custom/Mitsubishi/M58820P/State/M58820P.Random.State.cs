using System.IO;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services;

/// <summary>Générateur privé du modèle, avec état sauvegardable.</summary>
internal sealed partial class M58820PRandom
{
    private readonly int[] _seed = new int[StateSize];
    private int _next, _nextPrevious = 21;

}
