using System.IO;

namespace RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services;

/// <summary>Générateur privé du modèle, avec état sauvegardable.</summary>
internal sealed partial class M5881xRandom
{
    internal M5881xRandom(int seed)
    {
        var subtraction = seed == int.MinValue ? int.MaxValue : Math.Abs(seed);
        var previous = InitialSeed - subtraction;
        _seed[55] = previous;
        var current = 1;
        for (var index = 1; index < 55; index++)
        {
            var destination = 21 * index % 55;
            _seed[destination] = current;
            current = previous - current;
            if (current < 0) current += Modulus;
            previous = _seed[destination];
        }
        for (var pass = 0; pass < 4; pass++)
        for (var index = 1; index < StateSize; index++)
        {
            _seed[index] -= _seed[1 + (index + 30) % 55];
            if (_seed[index] < 0) _seed[index] += Modulus;
        }
    }

    internal int Next(int maximum) => Next(0, maximum);
    internal int Next(int minimum, int maximum)
    {
        var range = (long)maximum - minimum;
        if (range < 0 || range > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximum));
        if (++_next == StateSize) _next = 1;
        if (++_nextPrevious == StateSize) _nextPrevious = 1;
        var value = _seed[_next] - _seed[_nextPrevious];
        if (value == Modulus) value--;
        if (value < 0) value += Modulus;
        _seed[_next] = value;
        return (int)(value * (1.0 / Modulus) * range) + minimum;
    }

}
