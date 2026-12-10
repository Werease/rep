using System.Globalization;
using System.Xml.Linq;
using SkiaSharp;

namespace Anybyte.EmailTemplates;

public static class EmailLogo
{
    public const string ContentId = "anybyte-logo@any-byte.ru";
    private static readonly Lazy<byte[]> Image = new(Render);
    public static ReadOnlyMemory<byte> Png => Image.Value;

    // Email clients have uneven SVG support. Rasterize the original embedded brand
    // asset once, then attach the PNG to the message instead of loading a remote URL.
    private static byte[] Render()
    {
        using var source = typeof(EmailLogo).Assembly.GetManifestResourceStream("Anybyte.EmailLogo.svg")
            ?? throw new InvalidOperationException("Embedded email logo is missing");
        var svg = XDocument.Load(source).Root!;
        var box = svg.Attribute("viewBox")!.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => float.Parse(value, CultureInfo.InvariantCulture)).ToArray();
        using var bitmap = new SKBitmap(144, 96);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale(bitmap.Width / box[2], bitmap.Height / box[3]);
        canvas.Translate(-box[0], -box[1]);
        foreach (var element in svg.Elements().Where(x => x.Name.LocalName == "path"))
        {
            using var path = SKPath.ParseSvgPathData(element.Attribute("d")!.Value);
            var fill = element.Attribute("fill")!.Value;
            using var paint = new SKPaint { Color = fill == "black" ? SKColors.Black : SKColor.Parse(fill), IsAntialias = true };
            canvas.DrawPath(path, paint);
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }
}
