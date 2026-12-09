using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;

public static class IllustratedBookLoop
{
    const int Size = 320;

    static Bitmap Tile(Bitmap atlas, int index)
    {
        int x = index % 4 * atlas.Width / 4;
        int y = index / 4 * atlas.Height / 4;
        int right = (index % 4 + 1) * atlas.Width / 4;
        int bottom = (index / 4 + 1) * atlas.Height / 4;
        var tile = new Bitmap(Size, Size, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(tile))
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.Clear(Color.White);
            graphics.DrawImage(atlas, new Rectangle(0, 0, 314, 314), new Rectangle(x, y, right - x, bottom - y), GraphicsUnit.Pixel);
        }
        return tile;
    }

    static void SwapBooks(Bitmap tile, int pose)
    {
        for (int y = 130; y < 224; y++)
        for (int x = 125; x < 281; x++)
        {
            var color = tile.GetPixel(x, y);
            bool heldArea = x < 234 && y < (pose >= 8 && pose <= 10 ? 217 : 201);
            bool stackArea = x >= 183 && y >= 198;
            bool red = color.R - color.B > 22 && color.R - color.G > 29 && color.B >= color.G - 6;
            bool navy = color.B - color.R > 15 && color.B - color.G > 6 && color.R < 85 && color.B < 126;
            if (red && y >= 149 && (heldArea || stackArea || pose >= 8 && x > 208))
                tile.SetPixel(x, y, Color.FromArgb(color.G, Math.Min(255, color.G + 9), Math.Min(255, color.G + 42)));
            bool heldNavy = pose < 8 && heldArea && y >= 153 && x >= (y >= 175 ? 136 : 149)
                || pose == 8 && x < 202 && y >= 174 && y < 198
                || pose == 9 && x < 192 && y >= 181 && y < 201
                || pose == 10 && x < 209 && y >= 197 && y < 217;
            if (navy && (heldNavy || (stackArea && pose >= 10 && y >= 200 && y < 222)))
                tile.SetPixel(x, y, Color.FromArgb(Math.Min(255, color.R + 60), Math.Max(0, color.G - 4), Math.Max(0, color.B - 35)));
        }
    }

    public static void Prepare(string atlasPath, string directory)
    {
        using (var atlas = new Bitmap(atlasPath))
        using (var anchor = Tile(atlas, 0))
        {
            for (int index = 0; index <= 32; index++)
            using (var tile = Tile(atlas, index == 32 ? 0 : index % 16))
            {
                if (index >= 16 && index < 32) SwapBooks(tile, index % 16);
                using (var graphics = Graphics.FromImage(tile))
                {
                    var head = new Rectangle(0, 0, Size, 123);
                    var feet = new Rectangle(0, 228, 174, Size - 228);
                    graphics.DrawImage(anchor, head, head, GraphicsUnit.Pixel);
                    graphics.DrawImage(anchor, feet, feet, GraphicsUnit.Pixel);
                    var stackBase = new Rectangle(180, 229, Size - 180, Size - 229);
                    graphics.DrawImage(anchor, stackBase, stackBase, GraphicsUnit.Pixel);
                }
                tile.Save(Path.Combine(directory, String.Format("{0:D3}.png", index)));
            }
        }
    }

    public static void Matte(string input, string output, int side)
    {
        using (var source = new Bitmap(input))
        using (var rgba = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb))
        {
            int width = source.Width, height = source.Height;
            using (var graphics = Graphics.FromImage(rgba)) graphics.DrawImageUnscaled(source, 0, 0);
            var visited = new bool[width * height];
            var queue = new Queue<int>();
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int seed = y * width + x;
                if (visited[seed]) continue;
                queue.Enqueue(seed);
                var white = new List<int>();
                bool border = false;
                int minX = width, minY = height, maxX = 0, maxY = 0;
                while (queue.Count > 0)
                {
                    int index = queue.Dequeue();
                    if (visited[index]) continue;
                    visited[index] = true;
                    int px = index % width, py = index / width;
                    Color color = source.GetPixel(px, py);
                    if (color.R < 226 || color.G < 226 || color.B < 226) continue;
                    white.Add(index);
                    border |= px == 0 || py == 0 || px == width - 1 || py == height - 1;
                    minX = Math.Min(minX, px); minY = Math.Min(minY, py);
                    maxX = Math.Max(maxX, px); maxY = Math.Max(maxY, py);
                    if (px > 0) queue.Enqueue(index - 1);
                    if (px + 1 < width) queue.Enqueue(index + 1);
                    if (py > 0) queue.Enqueue(index - width);
                    if (py + 1 < height) queue.Enqueue(index + width);
                }
                bool openGap = white.Count > 40 && minY > height * .49 && maxY < height * .75
                    && maxX - minX > 8 && maxY - minY > 6;
                if (border || openGap)
                    foreach (int index in white) rgba.SetPixel(index % width, index / width, Color.Transparent);
            }
            using (var matte = (Bitmap)rgba.Clone())
            {
                for (int y = 1; y < height - 1; y++)
                for (int x = 1; x < width - 1; x++)
                {
                    Color c = matte.GetPixel(x, y);
                    if (c.A == 0 || Math.Min(c.R, Math.Min(c.G, c.B)) < 151
                        || Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) > 40)
                        continue;
                    if (matte.GetPixel(x - 1, y).A == 0 || matte.GetPixel(x + 1, y).A == 0
                        || matte.GetPixel(x, y - 1).A == 0 || matte.GetPixel(x, y + 1).A == 0)
                        rgba.SetPixel(x, y, Color.Transparent);
                }
            }
            using (var canvas = new Bitmap(side, side, PixelFormat.Format32bppArgb))
            {
                using (var graphics = Graphics.FromImage(canvas))
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    int padding = side / 35;
                    graphics.DrawImage(rgba, new Rectangle(padding, padding, side - 2 * padding, side - 2 * padding));
                    var lowerPlate = source.GetPixel(157, 151);
                    bool visible = lowerPlate.B < 145 && lowerPlate.R < 180 && source.GetPixel(161, 147).B < 145;
                    if (visible)
                    {
                        float scale = (side - 2 * padding) / (float)Size;
                        graphics.TranslateTransform(padding, padding);
                        graphics.ScaleTransform(scale, scale);
                        using (var ink = new SolidBrush(Color.FromArgb(28, 31, 40)))
                        using (var font = new Font("Arial", 4.25f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (var format = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip })
                        {
                            graphics.FillRectangle(ink, 150.5f, 147.5f, 13.8f, 5.3f);
                            graphics.DrawString("060110", font, Brushes.White, new RectangleF(149.9f, 146.8f, 15f, 6.7f), format);
                        }
                    }
                }
                canvas.Save(output, ImageFormat.Png);
            }
        }
    }
}
