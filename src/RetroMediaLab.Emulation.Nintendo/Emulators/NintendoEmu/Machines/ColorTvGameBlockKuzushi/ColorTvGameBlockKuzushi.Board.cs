using RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Contracts;
using MitsubishiChip = RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Services.M58821P;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGameBlockKuzushi;

/// <summary>Carte CTG-BK6 : raccorde les commandes au circuit et expose ses sorties à NintendoEmu.</summary>
internal sealed partial class ColorTvGameBlockKuzushiBoard
{
    private readonly MitsubishiChip _chip = new();
    internal int Width => _chip.Width;
    internal int Height => _chip.Height;
    internal ReadOnlyMemory<byte> Video => _chip.Video;
    internal ReadOnlyMemory<short> Audio => _chip.Audio;
    internal M58821PStatus Status => _chip.Status;
    internal void SetInput(in M58821PInput input) => _chip.SetInput(input);
    internal void RunFrame() => _chip.RunFrame();
}
