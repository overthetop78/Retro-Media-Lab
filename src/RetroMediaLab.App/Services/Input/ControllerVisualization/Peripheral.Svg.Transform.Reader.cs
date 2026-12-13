using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static partial class PeripheralSvgTransformReader
{
    internal static Matrix Read(string? value)
    {
        var result = Matrix.Identity;

        if (string.IsNullOrWhiteSpace(value))
            return result;

        foreach (Match match in
            TransformRegex().Matches(value))
        {
            var name = match.Groups[1].Value;

            var values =
                PeripheralSvgGeometryReader.ParseNumbers(
                    match.Groups[2].Value);

            var matrix = CreateMatrix(
                name,
                values);

            result.Prepend(matrix);
        }

        return result;
    }

    private static Matrix CreateMatrix(
        string name,
        double[] values)
    {
        var matrix = Matrix.Identity;

        switch (name)
        {
            case MatrixTransformName when values.Length == 6:

                return new Matrix(
                    values[0],
                    values[1],
                    values[2],
                    values[3],
                    values[4],
                    values[5]);

            case TranslateTransformName
                when values.Length is 1 or 2:

                matrix.Translate(
                    values[0],
                    values.Length == 2
                        ? values[1]
                        : 0);

                break;

            case ScaleTransformName
                when values.Length is 1 or 2:

                matrix.Scale(
                    values[0],
                    values.Length == 2
                        ? values[1]
                        : values[0]);

                break;

            case RotateTransformName
                when values.Length == 1:

                matrix.Rotate(values[0]);

                break;

            case RotateTransformName
                when values.Length == 3:

                matrix.RotateAt(
                    values[0],
                    values[1],
                    values[2]);

                break;

            case SkewXTransformName
                when values.Length == 1:

                matrix.Skew(values[0], 0);

                break;

            case SkewYTransformName
                when values.Length == 1:

                matrix.Skew(0, values[0]);

                break;

            default:

                throw new FormatException(
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, UnsupportedTransformDiagnostic, name));
        }

        return matrix;
    }

    [GeneratedRegex(
        TransformPattern,
        RegexOptions.CultureInvariant)]
    private static partial Regex TransformRegex();
}
