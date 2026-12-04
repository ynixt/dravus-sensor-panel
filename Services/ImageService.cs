using System;
using System.IO;
using ImageMagick;
using ImageMagick.Configuration;

namespace DravusSensorPanel.Services;

public class ImageInfo {
    public string Name { get; set; }
    public string Path { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
}

public class ImageService {
    static ImageService() {
        var configuration = ConfigurationFiles.Default;
        configuration.Policy.Data = """
            <policymap>
              <policy domain="delegate" rights="none" pattern="*" />
              <policy domain="coder" rights="none" pattern="*" />
              <policy domain="coder" rights="read" pattern="{BMP,BMP2,BMP3,GIF,GIF87,PAM,PBM,PGM,PNM,PPM,QOI,TGA,TIFF,TIFF64,WEBP}" />
              <policy domain="coder" rights="read|write" pattern="{JPEG,PNG}" />
            </policymap>
            """;
        MagickNET.Initialize(configuration);
    }

    public ImageInfo CopyImage(string sourcePath, string destinationPath, string originalExt) {
        bool usePng = originalExt.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
                      originalExt.Equals(".webp", StringComparison.OrdinalIgnoreCase);
        string destPath = destinationPath.TrimEnd('/') + (usePng ? ".png" : ".jpg");
        using FileStream source = File.OpenRead(sourcePath);
        MagickFormat sourceFormat = originalExt.Equals(".tga", StringComparison.OrdinalIgnoreCase)
            ? MagickFormat.Tga
            : MagickFormat.Unknown;
        using var image = new MagickImage(source, sourceFormat);
        image.AutoOrient();
        image.RemoveProfile("exif");
        if ( !usePng ) {
            image.Quality = 75;
        }

        using FileStream destination = File.Create(destPath);
        image.Write(destination, usePng ? MagickFormat.Png : MagickFormat.Jpeg);

        return new ImageInfo {
            Name = Path.GetFileName(destPath),
            Path = destPath,
            Width = checked((int)image.Width),
            Height = checked((int)image.Height),
        };
    }
}
