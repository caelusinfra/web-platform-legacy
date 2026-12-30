using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

namespace Aisaka.Libraries;

public enum ImagerFormat
{
    Undefined = 0,
    PNG = 1,
    JPEG,
    GIF,
    BMP,
}

public class UnsupportedImageFormatException : Exception { }

public class InvalidImageException : Exception { }

public class Imager
{
    private readonly Stream content;

    public int height { get; private set; }
    public int width { get; private set; }
    public ImagerFormat imageFormat { get; private set; } = ImagerFormat.Undefined;

    private Image image { get; set; }
    private IImageFormat format { get; set; }

    private Imager(Stream content)
    {
        this.content = content;
    }

    private async Task InitializeAsync()
    {
        try
        {
            Stream source = content;
            if (!source.CanSeek)
            {
                var buffer = new MemoryStream();
                await source.CopyToAsync(buffer);
                source = buffer;
            }

            source.Position = 0;
            image = await Image.LoadAsync(source);

            format = image.Metadata.DecodedImageFormat
                ?? throw new UnknownImageFormatException("");

            height = image.Height;
            width = image.Width;

            imageFormat = format.Name switch
            {
                "PNG" => ImagerFormat.PNG,
                "JPEG" => ImagerFormat.JPEG,
                "GIF" => ImagerFormat.GIF,
                "BMP" => ImagerFormat.BMP,
                _ => throw new UnsupportedImageFormatException()
            };
        }
        catch (Exception e) when (e is UnknownImageFormatException or InvalidImageContentException)
        {
            throw new InvalidImageException();
        }
    }

    public static async Task<Imager> ReadAsync(Stream content)
    {
        var img = new Imager(content);
        await img.InitializeAsync();
        return img;
    }
}