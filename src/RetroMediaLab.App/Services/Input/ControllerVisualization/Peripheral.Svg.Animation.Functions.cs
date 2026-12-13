using RetroMediaLab.Emulation.Contracts;
using RetroMediaLab.Emulation.Enums;
using System.Windows.Media;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static class PeripheralSvgAnimationFunctions
{
    internal static double Evaluate(
        PeripheralSvgAnimation animation,
        float value)
    {
        if (!float.IsFinite(value))
            value = 0f;

        double normalized =
            animation.IsBipolar

                ? (Math.Clamp(
                    value,
                    -1f,
                    1f) + 1d) / 2d

                : Math.Clamp(
                    value,
                    0f,
                    1f);

        return animation.Minimum
            + (animation.Maximum
                - animation.Minimum)
            * normalized;
    }

    internal static Matrix CreateTransform(
        PeripheralSvgAnimation animation,
        float value)
    {
        var matrix = Matrix.Identity;

        double amount =
            Evaluate(animation, value);

        switch (animation.Kind)
        {
            case PeripheralSvgAnimationKind.TranslationX:

                matrix.Translate(
                    amount,
                    0d);

                break;

            case PeripheralSvgAnimationKind.TranslationY:

                matrix.Translate(
                    0d,
                    amount);

                break;

            case PeripheralSvgAnimationKind.Rotation:

                matrix.RotateAt(
                    amount,
                    animation.OriginX,
                    animation.OriginY);

                break;

            case PeripheralSvgAnimationKind.ScaleX:

                matrix.ScaleAt(
                    amount,
                    1d,
                    animation.OriginX,
                    animation.OriginY);

                break;

            case PeripheralSvgAnimationKind.ScaleY:

                matrix.ScaleAt(
                    1d,
                    amount,
                    animation.OriginX,
                    animation.OriginY);

                break;
        }

        return matrix;
    }

    internal static double EvaluateOpacity(
        PeripheralSvgAnimation animation,
        float value)
    {
        return animation.Kind
            == PeripheralSvgAnimationKind.Opacity

                ? Math.Clamp(
                    Evaluate(animation, value),
                    0d,
                    1d)

                : 1d;
    }
}
