using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.App.Enums.Input.ControllerVisualization;
using RetroMediaLab.App.Services.Input.ControllerVisualization;
using SkiaSharp;
using Svg.Skia;

namespace RetroMediaLab.App.Views.Controls.Options;

public sealed partial class ControllerVisualizer
{
    private PeripheralSvgAnimationComposer?
        _animationComposer;

    private PeripheralSvgComposition?
        _composition;

    private readonly PeripheralSvgAnimationState
        _animationState = new();

    private readonly List<PeripheralSvgAnimationValue>
        _animationValues = [];

    private SKSvg? CurrentArtwork =>
        _composition?.Artwork ?? _svg;

    private SKPicture? CurrentPicture =>
        CurrentArtwork?.Picture;

    private void InitializeAnimations()
    {
        ReleaseAnimations();

        bool hasAnimations = false;

        foreach (var command in _commands)
        {
            if (command.Interaction.Animations.Count > 0)
            {
                hasAnimations = true;
                break;
            }
        }

        if (!hasAnimations)
            return;

        if (_layout is null)
            return;

        _animationComposer =
            new PeripheralSvgAnimationComposer(
                _layout.ResourcePath);

        UpdateAnimations();

    }

    private float ReadCommandValue(
        PeripheralSvgCommand command)
    {
        return _mode ==
            PeripheralVisualizationMode.Physical

                ? _state.GetPhysicalValue(
                    command.Interaction.ControlId,
                    command.Interaction.PositionId)

                : _state.GetValue(
                    command.CommandId);
    }

    private void UpdateAnimations()
    {
        if (_animationComposer is null)
            return;

        _animationValues.Clear();

        foreach (var command in _commands)
        {
            var value = ReadCommandValue(command);

            foreach (var animation in
                command.Interaction.Animations)
            {
                _animationValues.Add(
                    new PeripheralSvgAnimationValue(
                        animation,
                        value));
            }
        }

        if (_composition is not null
            && !_animationState.HasChanged(
                _animationValues))
        {
            return;
        }

        var composition =
            _animationComposer.Compose(
                _animationValues);

        IReadOnlyList<PeripheralSvgCommandGeometry>
            geometries;

        try
        {
            var elements =
                PeripheralSvgGeometryReader.Read(
                    composition.Document);

            geometries =
                PeripheralSvgCommandGeometryBuilder.Build(
                    _commands,
                    elements);
        }
        catch
        {
            composition.Dispose();

            throw;
        }

        var previous = _composition;

        _composition = composition;

        _commandGeometries = geometries;

        _animationState.Update(
            _animationValues);

        previous?.Dispose();

        InvalidateArtwork();
    }

    private void ReleaseAnimations()
    {
        _composition?.Dispose();

        _composition = null;

        _animationComposer = null;

        _animationState.Clear();

        _animationValues.Clear();
    }
}
