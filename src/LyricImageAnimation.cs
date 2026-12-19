using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AdofaiEventStudio
{
    internal sealed class LyricImageComment
    {
        public int Floor;
        public string Comment;
    }

    /// <summary>One parsed editor note line of the form /tx [text] [types] [amplitude].</summary>
    internal sealed class LyricImageLine
    {
        public int Floor;
        public int LineNumber;
        public string RawLine;
        public string Text;
        public int TypeMask;
        public int DirectionMode;
        public float Amplitude;
    }

    /// <summary>Glyph placement produced by the font renderer, in tile units.</summary>
    internal sealed class LyricImageGlyph
    {
        public string Character;
        public string FileName;
        public float X;
        public float Y;
    }

    internal sealed class LyricImageSentence
    {
        public int Floor;
        public float Bpm;
        public int TypeMask;
        public int DirectionMode;
        public float Amplitude;
        public readonly List<LyricImageGlyph> Glyphs = new List<LyricImageGlyph>();
    }

    /// <summary>
    /// Pure parsing and naming rules for image-based lyric animation. Kept free
    /// of Unity and System.Drawing so they can be tested independently.
    /// </summary>
    internal static class LyricImageAnimation
    {
        private static readonly Regex WordRegex = new Regex(@"\S+");
        private const float MaxAmplitude = float.MaxValue / 4f;

        internal static List<LyricImageLine> ParseComments(
            IList<LyricImageComment> comments,
            Random random)
        {
            if (comments == null)
                throw new ArgumentNullException("comments");
            if (random == null)
                throw new ArgumentNullException("random");
            List<LyricImageLine> result = new List<LyricImageLine>();
            foreach (LyricImageComment comment in comments)
            {
                if (comment == null || string.IsNullOrEmpty(comment.Comment))
                    continue;
                string[] lines = comment.Comment.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                {
                    LyricImageLine parsed = ParseLine(
                        comment.Floor, lineIndex + 1, lines[lineIndex], random);
                    if (parsed != null)
                        result.Add(parsed);
                }
            }
            return result;
        }

        internal static LyricImageLine ParseLine(int floor, int lineNumber, string rawLine, Random random)
        {
            string line = rawLine == null ? string.Empty : rawLine.Trim();
            if (!line.StartsWith("/tx", StringComparison.Ordinal))
                return null;
            if (line.Length > 3 && !char.IsWhiteSpace(line[3]))
                return null;
            string body = line.Substring(3).Trim();
            if (body.Length == 0)
                throw new FormatException("图片歌词附录格式应为 /tx [歌词内容] [动画类型] [幅度]（第 " +
                    lineNumber + " 行）。");

            MatchCollection words = WordRegex.Matches(body);
            if (words.Count < 2)
                throw new FormatException("图片歌词附录缺少动画类型（第 " +
                    lineNumber + " 行）：" + line);

            int typeIndex = words.Count - 1;
            float amplitude = 1f;
            Match last = words[words.Count - 1];
            float parsedLast;
            if (words.Count >= 3 && TryParseAmplitude(last.Value, out parsedLast))
            {
                amplitude = parsedLast;
                typeIndex = words.Count - 2;
            }

            string typeText = words[typeIndex].Value;
            int textEnd = words[typeIndex].Index;
            string text = body.Substring(0, textEnd).TrimEnd();
            if (text.Length == 0)
                throw new FormatException("图片歌词附录缺少歌词内容（第 " +
                    lineNumber + " 行）：" + line);

            LyricAnimation.Directive directive = new LyricAnimation.Directive
            {
                Amplitude = amplitude,
                DirectionMode = 0,
                TypeMask = 0
            };
            if (IsRandomKeyword(typeText))
                directive.TypeMask = random.Next(1, 8);
            else
                LyricAnimation.ParseTypes(line, typeText, directive);

            return new LyricImageLine
            {
                Floor = floor,
                LineNumber = lineNumber,
                RawLine = line,
                Text = text,
                TypeMask = directive.TypeMask,
                DirectionMode = directive.DirectionMode,
                Amplitude = directive.Amplitude
            };
        }

        private static bool TryParseAmplitude(string token, out float amplitude)
        {
            amplitude = 0f;
            double value;
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                double.IsNaN(value) || double.IsInfinity(value) ||
                value <= 0 || value > MaxAmplitude)
                return false;
            amplitude = (float)value;
            return true;
        }

        private static bool IsRandomKeyword(string text)
        {
            return string.Equals(text, "random", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "rand", StringComparison.OrdinalIgnoreCase) ||
                text == "随机";
        }

        /// <summary>
        /// Names generated images for one floor. nextIndex is retained across
        /// successive lines on that floor and reset by the caller on a new floor.
        /// </summary>
        internal static List<string> AssignNames(
            string prefix, int floor, int count, ref int nextIndex)
        {
            if (nextIndex < 1)
                throw new ArgumentOutOfRangeException("nextIndex");
            if (count < 0)
                throw new ArgumentOutOfRangeException("count");
            List<string> names = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                names.Add(prefix + "-floor" +
                    floor.ToString(CultureInfo.InvariantCulture) + "-" +
                    nextIndex.ToString(CultureInfo.InvariantCulture));
                nextIndex++;
            }
            return names;
        }

        internal static string FolderName(string prefix)
        {
            return prefix.Trim() + "-AESlyrics";
        }
    }
}
