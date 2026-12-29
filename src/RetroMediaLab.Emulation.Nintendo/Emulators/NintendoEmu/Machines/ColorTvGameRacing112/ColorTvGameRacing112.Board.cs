using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112.Contracts;
using MitsubishiChip = RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Services.M58820P;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameRacing112;

/// <summary>Carte CTG-CR112 : fournit les positions des commandes au M58820P et récupère ses sorties.</summary>
internal sealed partial class ColorTvGameRacing112Board
{
    private readonly MitsubishiChip _chip;

    internal ColorTvGameRacing112Board(int randomSeed) => _chip = new MitsubishiChip(randomSeed);
    internal int Width => _chip.Width;
    internal int Height => _chip.Height;
    internal ReadOnlyMemory<byte> Video => _chip.Video;
    internal ReadOnlyMemory<short> Audio => _chip.Audio;
    internal M58820PStatus Status => _chip.Status;

    internal void SetInput(in Racing112Settings settings, short left, short right, bool highGear, bool start)
    {
        _chip.SetInput(new((M58820PCourse)settings.Course, (M58820PSpeed)settings.Speed,
            settings.Zigzag, settings.GuardRailCollision, settings.BadRoad, settings.DenseTraffic,
            left, right, highGear, start));
    }

    internal void RunFrame() => _chip.RunFrame();
}
