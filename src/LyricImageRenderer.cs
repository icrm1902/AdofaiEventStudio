using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace AdofaiEventStudio
{
    /// <summary>
    /// Renders white glyphs on transparent 400x400 PNGs. Each glyph is centered
    /// in its own PNG and is placed at the same pivot as every other glyph in
    /// the sentence; image lyrics deliberately do not add per-glyph spacing.
    /// </summary>
    internal sealed class LyricImageRenderer : IDisposable
    {
        internal const int CanvasSize = 400;
        internal const float EmSize = 240f;
        internal const float MaxGlyphExtent = 360f;
        private readonly PrivateFontCollection _fonts = new PrivateFontCollection();
        private readonly FontFamily _family;
        private readonly Font _font;
        private readonly StringFormat _format;
        private bool _disposed;

        internal LyricImageRenderer(string fontPath)
        {
            if (string.IsNullOrWhiteSpace(fontPath) || !File.Exists(fontPath))
                throw new FileNotFoundException("找不到字体文件。请重新选择字体文件，并确认关卡已经保存。", fontPath);
            _fonts.AddFontFile(fontPath);
            if (_fonts.Families.Length == 0)
                throw new InvalidOperationException("所选字体文件中没有可用字体。");
            _family = _fonts.Families[0];
            _font = new Font(_family, EmSize, FontStyle.Regular, GraphicsUnit.Pixel);
            _format = (StringFormat)StringFormat.GenericTypographic.Clone();
            _format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        }

        internal List<LyricImageGlyph> Render(
            string text,
            string outputDirectory,
            string prefix,
            int floor,
            ref int nextIndex)
        {
            if (_disposed)
                throw new ObjectDisposedException("LyricImageRenderer");
            List<string> characters = LyricAnimation.SplitCharacters(text);
            List<string> renderedCharacters = new List<string>();
            List<string> stems = new List<string>();
            List<float> boundsLeft = new List<float>();
            List<float> boundsRight = new List<float>();
            List<float> boundsTop = new List<float>();
            List<float> boundsBottom = new List<float>();
            List<float> scales = new List<float>();

            using (Bitmap scratch = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
            using (Graphics graphics = Graphics.FromImage(scratch))
            {
                graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
                foreach (string character in characters)
                {
                    using (GraphicsPath path = new GraphicsPath())
                    {
                        path.AddString(character, _family, (int)FontStyle.Regular, EmSize,
                            new PointF(0f, 0f), _format);
                        RectangleF bounds = path.GetBounds();
                        if (path.PointCount == 0 ||
                            float.IsNaN(bounds.Width) || float.IsInfinity(bounds.Width) ||
                            float.IsNaN(bounds.Height) || float.IsInfinity(bounds.Height) ||
                            bounds.Width <= 0.01f || bounds.Height <= 0.01f)
                        {
                            // Spaces, controls and zero-ink marks keep their advance
                            // but do not consume an image number.
                            continue;
                        }
                        float scale = Math.Min(1f, Math.Min(
                            MaxGlyphExtent / bounds.Width,
                            MaxGlyphExtent / bounds.Height));
                        renderedCharacters.Add(character);
                        boundsLeft.Add(bounds.Left);
                        boundsRight.Add(bounds.Right);
                        boundsTop.Add(bounds.Top);
                        boundsBottom.Add(bounds.Bottom);
                        scales.Add(scale);
                    }
                }
            }

            List<LyricImageGlyph> result = new List<LyricImageGlyph>();
            if (renderedCharacters.Count == 0)
                return result;
            stems = LyricImageAnimation.AssignNames(prefix, floor, renderedCharacters.Count, ref nextIndex);
            Directory.CreateDirectory(outputDirectory);
            for (int i = 0; i < renderedCharacters.Count; i++)
            {
                LyricImageGlyph glyph = new LyricImageGlyph
                {
                    Character = renderedCharacters[i],
                    FileName = stems[i],
                    // Every image glyph is anchored to the same point. The
                    // entrance animation supplies any displacement; generated
                    // decorations never pile up cumulative text advances.
                    X = 0f,
                    Y = 0f
                };
                string file = Path.Combine(outputDirectory, stems[i] + ".png");
                using (Bitmap bitmap = new Bitmap(CanvasSize, CanvasSize, PixelFormat.Format32bppArgb))
                using (Graphics drawing = Graphics.FromImage(bitmap))
                using (GraphicsPath path = new GraphicsPath())
                {
                    bitmap.SetResolution(96f, 96f);
                    drawing.Clear(Color.Transparent);
                    drawing.SmoothingMode = SmoothingMode.AntiAlias;
                    drawing.CompositingQuality = CompositingQuality.HighQuality;
                    drawing.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    path.AddString(renderedCharacters[i], _family, (int)FontStyle.Regular, EmSize,
                        new PointF(0f, 0f), _format);
                    float scale = scales[i];
                    float localCenterX = (boundsLeft[i] + boundsRight[i]) * 0.5f;
                    float localCenterY = (boundsTop[i] + boundsBottom[i]) * 0.5f;
                    drawing.TranslateTransform(
                        CanvasSize * 0.5f - localCenterX * scale,
                        CanvasSize * 0.5f - localCenterY * scale);
                    drawing.ScaleTransform(scale, scale);
                    drawing.FillPath(Brushes.White, path);
                    using (MemoryStream png = new MemoryStream())
                    {
                        bitmap.Save(png, ImageFormat.Png);
                        File.WriteAllBytes(file, png.ToArray());
                    }
                }
                result.Add(glyph);
            }
            return result;
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _format.Dispose();
            _font.Dispose();
            _family.Dispose();
            _fonts.Dispose();
        }
    }
}
