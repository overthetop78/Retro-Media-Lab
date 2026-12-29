using System.IO;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

/// <summary>Générateur privé du modèle, avec état sauvegardable.</summary>
internal sealed partial class M5881xRandom
{
    private readonly int[] _seed = new int[StateSize];
    private int _next, _nextPrevious = 21;

}
