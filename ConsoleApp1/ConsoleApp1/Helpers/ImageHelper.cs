using System.Buffers.Binary;

namespace ConsoleApp1.Helpers;

using OpenCvSharp;

public static class ImageHelper
{
    public static void TrimImageTo(string imageFilePath, string outputFolder,
        double x, double y, double width, double height)
    {
        using var src = Cv2.ImRead(imageFilePath, ImreadModes.Unchanged);
        if (src.Empty())
            throw new FileNotFoundException("源图像不存在或无法读取", imageFilePath);

        var rect = new Rect(
            (int)Math.Round(x),
            (int)Math.Round(y),
            (int)Math.Round(width),
            (int)Math.Round(height));

        // 必须手动夹紧，OpenCV 对越界 rect 会抛异常
        rect = ClampRect(rect, src.Width, src.Height);
        if (rect.Width <= 0 || rect.Height <= 0)
            throw new ArgumentException("裁剪区域无效");

        using var roi = new Mat(src, rect);
        using var dst = roi.Clone(); // 脱离源数据，避免生命周期问题

        var outputFile = Path.Combine(outputFolder, Path.GetFileName("test.bmp"));
        Cv2.ImWrite(outputFile, dst);
    }

    private static Rect ClampRect(Rect r, int maxW, int maxH)
    {
        int x = Math.Max(0, Math.Min(r.X, maxW));
        int y = Math.Max(0, Math.Min(r.Y, maxH));
        int w = Math.Min(r.Width, maxW - x);
        int h = Math.Min(r.Height, maxH - y);
        return new Rect(x, y, Math.Max(0, w), Math.Max(0, h));
    }

    public static bool TryGetSize(string path, out int width, out int height)
    {
        width = height = 0;

        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        Span<byte> header = stackalloc byte[26];

        if (fs.Read(header) < 26)
            return false;

        // "BM" 魔数校验
        if (header[0] != 0x42 || header[1] != 0x4D)
            return false;

        width = BinaryPrimitives.ReadInt32LittleEndian(header.Slice(18, 4));
        height = BinaryPrimitives.ReadInt32LittleEndian(header.Slice(22, 4));

        // height 为负 = top-down DIB（自顶向下存储），取绝对值
        if (height < 0)
            height = -height;

        return width > 0 && height > 0;
    }
    
    public static void CropRegion(Rect logical, IEnumerable<Tile> tiles, string imagePath)
    {
        // 目标画布
        using var result = new Mat(logical.Height, logical.Width, MatType.CV_8UC1, Scalar.All(0));

        foreach (var t in tiles)
        {
            // 该 tile 在逻辑坐标系中的矩形
            var tileRect = new Rect(t.OffsetX, t.OffsetY, t.Width, t.Height);
            var inter = logical.Intersect(tileRect);
            if (inter.Width <= 0 || inter.Height <= 0) continue;   // 无交集，跳过

            using var src = Cv2.ImRead(t.Path, ImreadModes.Grayscale);

            // 交集区域在该 tile 内的局部坐标
            var localRect = new Rect(
                inter.X - t.OffsetX,
                inter.Y - t.OffsetY,
                inter.Width,
                inter.Height);

            using var piece = new Mat(src, localRect);

            // 交集区域在结果画布内的位置
            var dstRect = new Rect(
                inter.X - logical.X,
                inter.Y - logical.Y,
                inter.Width,
                inter.Height);

            piece.CopyTo(result[new Rect(dstRect.X, dstRect.Y, dstRect.Width, dstRect.Height)]);
        }
        Cv2.ImWrite(imagePath, result);
    }
        
    public sealed class Tile
    {
        public required string Path { get; init; }
        // 这张图在逻辑坐标系中的左上角位置
        public required int OffsetX { get; init; }
        public required int OffsetY { get; init; }
        public int Width { get; init; }
        public int Height { get; init; }
    }
}