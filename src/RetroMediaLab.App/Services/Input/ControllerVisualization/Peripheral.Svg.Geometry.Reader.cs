using static RetroMediaLab.App.Constants.Input.ControllerVisualization.PeripheralSvgConstants;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Xml;
using System.Xml.Linq;
using RetroMediaLab.App.Contracts.Input.ControllerVisualization;

namespace RetroMediaLab.App.Services.Input.ControllerVisualization;

internal static partial class PeripheralSvgGeometryReader
{
    internal static IReadOnlyDictionary<
        string,
        PeripheralSvgElement> Read(string path)
    {
        using var stream = File.OpenRead(path);

        using var reader = XmlReader.Create(
            stream,
            new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });

        return Read(XDocument.Load(reader));
    }

    internal static IReadOnlyDictionary<
        string,
        PeripheralSvgElement> Read(XDocument document)
    {
        var elements = new Dictionary<
            string,
            PeripheralSvgElement>(
                StringComparer.Ordinal);

        if (document.Root is { } root)
        {
            Visit(
                root,
                Matrix.Identity,
                elements);
        }

        return elements;
    }

    private static Geometry? Visit(
        XElement element,
        Matrix parentTransform,
        Dictionary<string, PeripheralSvgElement>
            elements)
    {
        var localTransform =
            PeripheralSvgTransformReader.Read(
                Attribute(element, TransformAttribute));

        localTransform.Append(parentTransform);

        var name = element.Name.LocalName;

        if (name is DefinitionsElement
            or ClipPathElement
            or MaskElement
            or MetadataElement
            or TitleElement
            or DescriptionElement)
        {
            return null;
        }

        Geometry? geometry = name switch
        {
            PathElement => CreatePath(element),

            RectangleElement => CreateRectangle(element),

            CircleElement => CreateCircle(element),

            EllipseElement => CreateEllipse(element),

            PolygonElement => CreatePolygon(
                element,
                closed: true),

            PolylineElement => CreatePolygon(
                element,
                closed: false),

            LineElement => CreateLine(element),

            _ => null
        };

        if (geometry is not null)
        {
            geometry.Transform =
                new MatrixTransform(localTransform);
        }
        else if (name is SvgElement or GroupElement)
        {
            var group = new GeometryGroup();

            foreach (var child in element.Elements())
            {
                var childGeometry = Visit(
                    child,
                    localTransform,
                    elements);

                if (childGeometry is not null)
                    group.Children.Add(childGeometry);
            }

            if (group.Children.Count != 0)
                geometry = group;
        }

        if (geometry is null)
            return null;

        if (geometry.CanFreeze)
            geometry.Freeze();

        var id = Attribute(element, IdAttribute);

        if (!string.IsNullOrWhiteSpace(id))
        {
            elements.Add(
                id,
                new PeripheralSvgElement(
                    id,
                    geometry));
        }

        return geometry;
    }

    private static Geometry? CreatePath(
        XElement element)
    {
        var data = Attribute(element, PathAttribute);

        return string.IsNullOrWhiteSpace(data)
            ? null
            : Geometry.Parse(data);
    }

    private static Geometry? CreateRectangle(
        XElement element)
    {
        var width = Number(element, WidthAttribute);
        var height = Number(element, HeightAttribute);

        if (width <= 0 || height <= 0)
            return null;

        var rx = Number(element, RadiusXAttribute);
        var ry = Number(element, RadiusYAttribute);

        if (element.Attribute(RadiusXAttribute) is null)
            rx = ry;

        if (element.Attribute(RadiusYAttribute) is null)
            ry = rx;

        return new RectangleGeometry(
            new Rect(
                Number(element, CoordinateXAttribute),
                Number(element, YAttribute),
                width,
                height),
            Math.Clamp(rx, 0, width / 2),
            Math.Clamp(ry, 0, height / 2));
    }

    private static Geometry? CreateCircle(
        XElement element)
    {
        var radius = Number(element, RadiusAttribute);

        if (radius <= 0)
            return null;

        return new EllipseGeometry(
            new Point(
                Number(element, CenterXAttribute),
                Number(element, CenterYAttribute)),
            radius,
            radius);
    }

    private static Geometry? CreateEllipse(
        XElement element)
    {
        var rx = Number(element, RadiusXAttribute);
        var ry = Number(element, RadiusYAttribute);

        if (rx <= 0 || ry <= 0)
            return null;

        return new EllipseGeometry(
            new Point(
                Number(element, CenterXAttribute),
                Number(element, CenterYAttribute)),
            rx,
            ry);
    }

    private static Geometry CreateLine(
        XElement element)
    {
        return new LineGeometry(
            new Point(
                Number(element, StartXAttribute),
                Number(element, StartYAttribute)),
            new Point(
                Number(element, EndXAttribute),
                Number(element, EndYAttribute)));
    }

    private static Geometry? CreatePolygon(
        XElement element,
        bool closed)
    {
        var values = ParseNumbers(
            Attribute(element, PointsAttribute));

        if (values.Length < 4
            || values.Length % 2 != 0)
        {
            return null;
        }

        var geometry = new StreamGeometry();

        using (var context = geometry.Open())
        {
            context.BeginFigure(
                new Point(
                    values[0],
                    values[1]),
                isFilled: closed,
                isClosed: closed);

            for (int index = 2;
                 index < values.Length;
                 index += 2)
            {
                context.LineTo(
                    new Point(
                        values[index],
                        values[index + 1]),
                    isStroked: true,
                    isSmoothJoin: false);
            }
        }

        return geometry;
    }

    internal static double[] ParseNumbers(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return [];

        return SvgNumberRegex()
            .Matches(value)
            .Select(match => double.Parse(
                match.Value,
                CultureInfo.InvariantCulture))
            .ToArray();
    }

    private static double Number(
        XElement element,
        string name)
    {
        var value = Attribute(element, name);

        return double.TryParse(
            value,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var result)
                ? result
                : 0;
    }

    private static string? Attribute(
        XElement element,
        string name)
    {
        return element.Attribute(name)?.Value;
    }

    [GeneratedRegex(
        NumberPattern,
        RegexOptions.CultureInvariant)]
    private static partial Regex SvgNumberRegex();
}
