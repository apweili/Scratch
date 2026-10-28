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
}