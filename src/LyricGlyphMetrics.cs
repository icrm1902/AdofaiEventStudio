using System;
using System.Collections.Generic;
using ADOFAI;
using UnityEngine;
using UnityEngine.UI;

namespace AdofaiEventStudio
{
    /// <summary>
    /// Measures where each source character naturally sits using the same
    /// legacy Unity Text generator and settings as ADOFAI's text decoration.
    /// Both axes are expressed in tile units for MoveDecorations/AddText.
    /// </summary>
    internal static class LyricGlyphMetrics
    {
        internal sealed class Layout
        {
            internal readonly float[] X;
            internal readonly float[] Y;

            internal Layout(float[] x, float[] y)
            {
                X = x;
                Y = y;
            }
        }

        internal static Layout Measure(LevelEvent sourceEvent, string text)
        {
            if (sourceEvent == null)
                throw new ArgumentNullException("sourceEvent");
            List<string> pieces = LyricAnimation.SplitCharacters(text);
            if (pieces.Count == 0)
                return new Layout(new float[0], new float[0]);

            scrDecoration live = scrDecorationManager.GetDecoration(sourceEvent);
            scrTextDecoration textDecoration = live as scrTextDecoration;
            if (textDecoration == null || textDecoration.text == null)
            {
                throw new InvalidOperationException(
                    "找不到歌词源的原生文本装饰，无法按源字宽排列。");
            }
            Text uiText = textDecoration.text;
            Font font = uiText.font;
            if (font == null)
            {
                throw new InvalidOperationException(
                    "歌词源的原生文本没有可用字体，无法按源字宽排列。");
            }

            float tileSize = ADOBase.controller.tileSize;
            if (!IsFinitePositive(tileSize))
            {
                throw new InvalidOperationException(
                    "游戏没有提供有效的方块尺寸，无法换算字形间距。");
            }
            // TextGenerator works in UI pixels. The native Text transform
            // converts those pixels to world units, including the decoration's
            // own scale. Divide by tileSize to express the result in grid
            // units accepted by MoveDecorations.pivotOffset / AddText.pivotOffset.
            float pixelsToWorld = Math.Abs(uiText.transform.lossyScale.x);
            if (!IsFinitePositive(pixelsToWorld))
            {
                throw new InvalidOperationException(
                    "原生文本没有有效的世界缩放，无法换算字形间距。");
            }

            TextGenerator generator = new TextGenerator();
            TextGenerationSettings generationSettings =
                uiText.GetGenerationSettings(uiText.rectTransform.rect.size);
            // Populate the generator exactly as the native decoration does when
            // it sizes its text collider.
            generator.GetPreferredWidth(text, generationSettings);
            List<UICharInfo> glyphs = new List<UICharInfo>();
            generator.GetCharacters(glyphs);

            // TextGenerator appends an end-of-text terminator record with zero
            // width after the laid-out glyphs. It is not a character from the
            // source string, so exclude it before mapping characters.
            UICharInfo[] ordered = glyphs.ToArray();
            if (ordered.Length == pieces.Count + 1 &&
                ordered[ordered.Length - 1].charWidth == 0f)
            {
                Array.Resize(ref ordered, pieces.Count);
            }
            if (ordered.Length != pieces.Count)
                throw new InvalidOperationException(
                    "原生文本返回了 " + glyphs.Count + " 个字形记录，但歌词有 " +
                    pieces.Count + " 个字符，无法逐字对齐。");
            for (int i = 0; i < pieces.Count; i++)
            {
                UICharInfo info = ordered[i];
                if (!IsFinite(info.cursorPos.x) || !IsFinite(info.charWidth) ||
                    info.charWidth < 0f)
                {
                    throw new InvalidOperationException(
                        "原生文本返回了无效的字形宽度，无法按源字宽排列。");
                }
            }

            // Each generated decoration is centred on its own pivot. Measure
            // glyph centres instead of left edges for X. For Y, TextGenerator's
            // cursor Y is a common baseline and is identical for every glyph;
            // the native quad bounds are what distinguish an ascender (b), a
            // descender (g/p/q/y) and a short letter (a/c/e). Centre each glyph's
            // own quad on the source line's optical centre to keep one line flat.
            if (generator.verts.Count != ordered.Length * 4)
            {
                throw new InvalidOperationException(
                    "原生文本返回了 " + generator.verts.Count + " 个字形顶点，但歌词有 " +
                    ordered.Length + " 个字符，无法取得逐字垂直位置。");
            }

            float lineMinY = float.PositiveInfinity;
            float lineMaxY = float.NegativeInfinity;
            for (int i = 0; i < generator.verts.Count; i++)
            {
                float y = generator.verts[i].position.y;
                if (!IsFinite(y))
                {
                    throw new InvalidOperationException(
                        "原生文本返回了无效的字形顶点，无法按源字宽排列。");
                }
                if (y < lineMinY) lineMinY = y;
                if (y > lineMaxY) lineMaxY = y;
            }
            float lineCenterY = (lineMinY + lineMaxY) * 0.5f;

            float firstCenter = ordered[0].cursorPos.x + ordered[0].charWidth * 0.5f;
            float[] offsetsX = new float[ordered.Length];
            float[] offsetsY = new float[ordered.Length];
            for (int i = 0; i < ordered.Length; i++)
            {
                float center = ordered[i].cursorPos.x +
                    ordered[i].charWidth * 0.5f;
                offsetsX[i] = (center - firstCenter) * pixelsToWorld / tileSize;
                float minY = float.PositiveInfinity;
                float maxY = float.NegativeInfinity;
                for (int j = i * 4; j < i * 4 + 4; j++)
                {
                    float y = generator.verts[j].position.y;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
                float centerY = (minY + maxY) * 0.5f;
                offsetsY[i] = (centerY - lineCenterY) * pixelsToWorld / tileSize;
                if (!IsFinite(offsetsX[i]) || !IsFinite(offsetsY[i]))
                {
                    throw new InvalidOperationException(
                        "字形位置超出可表示范围，无法按源字宽排列。");
                }
            }
            offsetsX[0] = 0f;
            return new Layout(offsetsX, offsetsY);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinitePositive(float value)
        {
            return IsFinite(value) && value > 0f;
        }
    }
}
