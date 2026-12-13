using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Windows.Media;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;
using RetroMediaLab.Emulation.Enums;
using Svg.Skia;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal sealed class PeripheralSvgAnimationComposer
{
    private readonly XDocument _original;

    internal PeripheralSvgAnimationComposer(string path)
    {
        using var stream = File.OpenRead(path);

        using var reader = XmlReader.Create(
            stream,
            new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });

        _original = XDocument.Load(reader);
    }

    internal PeripheralSvgComposition Compose(
        IReadOnlyList<PeripheralSvgAnimationValue> values)
    {
        var document = new XDocument(_original);

        var elements = document.Root!
            .DescendantsAndSelf()
            .Where(element =>
                element.Attribute(IdAttribute) is not null)
            .ToDictionary(
                element => element.Attribute(IdAttribute)!.Value,
                StringComparer.Ordinal);

        foreach (var group in values.GroupBy(
            value => value.Animation.ElementId,
            StringComparer.Ordinal))
        {
            if (!elements.TryGetValue(
                    group.Key,
                    out var element))
            {
                continue;
            }

            var transform = Matrix.Identity;

            double opacity = 1d;

            foreach (var value in group)
            {
                if (value.Animation.Kind
                    == PeripheralSvgAnimationKind.Opacity)
                {
                    opacity *=
                        PeripheralSvgAnimationFunctions
                            .EvaluateOpacity(
                                value.Animation,
                                value.Value);
                }
                else
                {
                    transform.Append(
                        PeripheralSvgAnimationFunctions
                            .CreateTransform(
                                value.Animation,
                                value.Value));
                }
            }

            ApplyTransform(element, transform);

            ApplyOpacity(element, opacity);
        }

        using var stream = new MemoryStream();

        document.Save(stream);

        stream.Position = 0;

        var svg = new SKSvg();

        try
        {
            svg.Load(stream);

            if (svg.Picture is null)
            {
                throw new InvalidDataException(
                    CompositionFailedDiagnostic);
            }

            return new PeripheralSvgComposition(document, svg);
        }
        catch
        {
            svg.Dispose();

            throw;
        }
    }

    private static void ApplyTransform(
        XElement element,
        Matrix transform)
    {
        if (transform.IsIdentity)
            return;

        var existing =
            element.Attribute(TransformAttribute)?.Value;

        var animated = string.Format(CultureInfo.InvariantCulture, MatrixValueFormat,
                transform.M11, transform.M12, transform.M21, transform.M22, transform.OffsetX, transform.OffsetY);

        element.SetAttributeValue(
            TransformAttribute,
            string.IsNullOrWhiteSpace(existing)
                ? animated
                : existing + TransformSeparator + animated);
    }

    private static void ApplyOpacity(
        XElement element,
        double opacity)
    {
        if (opacity == 1d)
            return;

        var original = 1d;

        if (double.TryParse(
                element.Attribute(OpacityAttribute)?.Value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var parsed))
        {
            original = parsed;
        }

        element.SetAttributeValue(
            OpacityAttribute,
            Math.Clamp(
                original * opacity,
                0d,
                1d)
            .ToString(
                RoundTripNumericFormat,
                CultureInfo.InvariantCulture));
    }
}
