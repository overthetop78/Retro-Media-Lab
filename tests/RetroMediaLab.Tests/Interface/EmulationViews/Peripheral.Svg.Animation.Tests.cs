using RetroMediaLab.App.Services.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using System.Windows;
using Xunit;

namespace RetroMediaLab.Tests.Interface.EmulationViews;

public sealed class PeripheralSvgAnimationTests
{
    [Theory]
    [InlineData(-1f, -20d)]
    [InlineData(0f, 0d)]
    [InlineData(1f, 20d)]
    public void BipolarTranslation(
        float value,
        double expected)
    {
        var animation = new PeripheralSvgAnimation(
            "stick",
            PeripheralSvgAnimationKind.TranslationX)
        {
            Minimum = -20d,

            Maximum = 20d,

            IsBipolar = true
        };

        var matrix =
            PeripheralSvgAnimationFunctions
                .CreateTransform(animation, value);

        Assert.Equal(
            expected,
            matrix.OffsetX,
            precision: 6);
    }

    [Fact]
    public void RotationPreservesOrigin()
    {
        var animation = new PeripheralSvgAnimation(
            "wheel",
            PeripheralSvgAnimationKind.Rotation)
        {
            Minimum = -180d,

            Maximum = 180d,

            OriginX = 100d,

            OriginY = 100d,

            IsBipolar = true
        };

        var matrix =
            PeripheralSvgAnimationFunctions
                .CreateTransform(animation, 1f);

        var origin = matrix.Transform(
            new Point(100d, 100d));

        Assert.Equal(
            100d,
            origin.X,
            precision: 6);

        Assert.Equal(
            100d,
            origin.Y,
            precision: 6);
    }

    [Theory]
    [InlineData(0f, 0d)]
    [InlineData(0.5f, 0.5d)]
    [InlineData(1f, 1d)]
    public void OpacityFollowsControlValue(
        float value,
        double expected)
    {
        var animation = new PeripheralSvgAnimation(
            "led",
            PeripheralSvgAnimationKind.Opacity);

        Assert.Equal(
            expected,

            PeripheralSvgAnimationFunctions
                .EvaluateOpacity(animation, value),

            precision: 6);
    }
}
