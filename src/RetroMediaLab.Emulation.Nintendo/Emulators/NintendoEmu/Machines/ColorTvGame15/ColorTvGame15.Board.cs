using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Enums;
using RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Contracts;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Enums;
using RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Interfaces;
using MitsubishiFamily = RetroMediaLab.Chips.Custom.Mitsubishi.M5881x.Common.Services.M5881x;

namespace RetroMediaLab.Emulation.Nintendo.Emulators.NintendoEmu.Machines.ColorTvGame15;

/// <summary>Carte commune aux révisions CTG-15S et CTG-15V de la Color TV-Game 15.</summary>
/// <remarks>
/// La carte possède un seul point d'entrée Mitsubishi. Les modèles internes ne sont
/// ni importés, ni instanciés, ni accessibles ici. La famille ne conserve aucune référence vers cette carte.
/// </remarks>
internal sealed partial class ColorTvGame15Board
{
    private readonly IM5881x _chip;

    internal ColorTvGame15Board(ColorTvGame15Revision revision, int randomSeed)
    {
        var variant = revision switch
        {
            ColorTvGame15Revision.Ctg15S => M5881xVariant.M58815P,
            ColorTvGame15Revision.Ctg15V => M5881xVariant.M58816P,
            _ => throw new ArgumentOutOfRangeException(nameof(revision), revision, null)
        };
        _chip = new MitsubishiFamily(variant, randomSeed);
        Revision = revision;
    }

    internal ColorTvGame15Revision Revision { get; }
    internal int Width => _chip.Width;
    internal int Height => _chip.Height;
    internal int FramesPerSecond => _chip.FramesPerSecond;
    internal int SampleRate => _chip.SampleRate;
    internal ReadOnlyMemory<byte> Video => _chip.Video;
    internal ReadOnlyMemory<short> Audio => _chip.Audio;

    internal void SetInput(in ColorTvGame15Input input)
    {
        var pins = new M5881xInput(input.Switches, input.ResetPressed, input.LeftDirection,
            input.RightDirection, input.LeftPosition, input.RightPosition, input.FirePressed);
        _chip.SetInput(pins);
    }

    internal void RunFrame() => _chip.RunFrame();
    internal void Reset() => _chip.Reset();
}
