using ConsoleApp1.Helpers;
using OpenCvSharp;

namespace ConsoleApp1;

public class Testers
{
    public static void CreateAreaCameraFieldOfViewOnGoldenDie(int xOffset, int yOffset)
    {
        const int areaImageWidth = 2048;
        const int areaImageHeight = 1500;
        const string goldenPath = @"D:\golden\golden";
        var (widthPxOfGoldenDie, heightPxOfGoldenDie) = GetGoldenDieImagePixel(goldenPath);
        var columnIndex = xOffset / widthPxOfGoldenDie;
        var rowIndex = yOffset / heightPxOfGoldenDie;
        const double areaPixelSize = 0.34465;
        const double linePixelSize = 0.248022;
        const double factor = areaPixelSize / linePixelSize;
        const int imageWidth = (int)(areaImageWidth * factor);
        const int imageHeight = (int)(areaImageHeight * factor);
        xOffset -= rowIndex * widthPxOfGoldenDie;
        yOffset -= columnIndex * heightPxOfGoldenDie;
        var rowSpan = imageHeight / heightPxOfGoldenDie + 1;
        var columnSpan = imageWidth / widthPxOfGoldenDie + 1;
        
        var tiles = Directory.GetFiles(goldenPath).Select(x =>
            {
                var parts = Path.GetFileNameWithoutExtension(x).Split('_');
                return new
                {
                    FileName = x,
                    RowIndex = int.Parse(parts[1]),
                    ColumnIndex = int.Parse(parts[2])
                };
            })
            .Where(f =>
            {
                if (f.RowIndex < rowIndex || f.RowIndex > rowIndex + rowSpan)
                {
                    return false;
                }

                return f.ColumnIndex >= columnIndex && f.ColumnIndex <= columnIndex + columnSpan;
            }).Select(t => new ImageHelper.Tile
            {
                Path = Path.Combine(goldenPath, t.FileName),
                OffsetX = widthPxOfGoldenDie * t.ColumnIndex,
                OffsetY = heightPxOfGoldenDie * t.RowIndex,
                Width = widthPxOfGoldenDie,
                Height = heightPxOfGoldenDie
            }).ToList();

        var imagePath = Path.Combine(goldenPath, $"x{xOffset}-y{yOffset}.png");
        ImageHelper.CropRegion(new Rect(xOffset, yOffset, imageWidth, imageHeight), tiles, imagePath);
    }
    
    private static (int WidthPixel, int HeightPixel) GetGoldenDieImagePixel(string goldenPath)
    {
        var source = Directory.GetFiles(goldenPath).First();
        var isGetPixelInfo = ImageHelper.TryGetSize(source, out var width, out var height);
        return !isGetPixelInfo ? throw new ArgumentException($"Failed to get {source} pixel size") : (width, height);
    }
}