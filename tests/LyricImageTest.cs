using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace AdofaiEventStudio
{
    internal static class LyricImageTest
    {
        private static int _checks;
        private static int _failures;

        private static void Check(bool condition, string label)
        {
            _checks++;
            if (condition) return;
            _failures++;
            Console.WriteLine("FAIL: " + label);
        }

        private static void Throws<T>(Action action, string label) where T : Exception
        {
            bool threw = false;
            try { action(); }
            catch (T) { threw = true; }
            Check(threw, label);
        }

        private static int Main()
        {
            string temp = Path.Combine(Path.GetTempPath(), "AESLyricImageTest-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                TestComments();
                TestNaming();
                TestImagePlan();
                TestRenderer(Path.Combine(temp, "arial"), @"C:\Windows\Fonts\arial.ttf");
                if (File.Exists(@"C:\Windows\Fonts\msyh.ttc"))
                    TestRenderer(Path.Combine(temp, "cjk"), @"C:\Windows\Fonts\msyh.ttc");
            }
            catch (Exception exception)
            {
                _failures++;
                Console.WriteLine("UNEXPECTED: " + exception);
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
            Console.WriteLine(_failures == 0
                ? "LyricImageTest: PASS (" + _checks + " checks)"
                : "LyricImageTest: FAIL (" + _failures + " of " + _checks + " checks)");
            return _failures == 0 ? 0 : 1;
        }

        private static void TestComments()
        {
            Random random = new Random(1234);
            List<LyricImageLine> lines = LyricImageAnimation.ParseComments(new[]
            {
                null,
                new LyricImageComment { Floor = 3, Comment = "说明文字\r\n /tx Hello world 1+2 1.5 \r\n/txnot a lyric\n/tx 你好 1/4\n/tx 星 随机\n/tx A B + 3 random 2\n" },
                new LyricImageComment { Floor = 7, Comment = "/tx 第二行 1/8+3 .25\n" },
                new LyricImageComment { Floor = 8, Comment = "" }
            }, random);
            Check(lines.Count == 5, "mixed comment lines parsed");
            Check(lines[0].Floor == 3 && lines[0].Text == "Hello world" && lines[0].TypeMask == 3 && Math.Abs(lines[0].Amplitude - 1.5f) < 1e-6, "multiword lyric, combined type and amplitude");
            Check(lines[1].Floor == 3 && lines[1].Text == "你好" && lines[1].TypeMask == 1 && lines[1].DirectionMode == 4 && lines[1].Amplitude == 1f, "explicit quarter direction and default amplitude");
            Check(lines[2].Text == "星" && lines[2].TypeMask >= 1 && lines[2].TypeMask <= 7 && lines[2].Amplitude == 1f, "random keyword expands to one of the supported masks");
            Check(lines[3].Text == "A B + 3" && lines[3].TypeMask == 7 && lines[3].Amplitude == 2f, "spaces and plus sign preserved in the lyric text");
            Check(lines[4].Floor == 7 && lines[4].Text == "第二行" && lines[4].TypeMask == 5 && lines[4].DirectionMode == 8 && Math.Abs(lines[4].Amplitude - .25f) < 1e-6, "eighth direction plus scale and decimal amplitude");
            Check(lines[4].Floor == 7 && lines[4].LineNumber == 1, "source line numbering retained");

            Throws<FormatException>(() => LyricImageAnimation.ParseLine(1, 1, "/tx", random), "empty directive rejected");
            Throws<FormatException>(() => LyricImageAnimation.ParseLine(1, 1, "/tx onlytext", random), "missing type rejected");
            Throws<FormatException>(() => LyricImageAnimation.ParseLine(1, 1, "/tx 文本 9", random), "unknown type rejected");
            Throws<FormatException>(() => LyricImageAnimation.ParseLine(1, 1, "/tx 文本 2 0", random), "zero amplitude is not treated as a numeric suffix and fails type parsing");
            Throws<FormatException>(() => LyricImageAnimation.ParseLine(1, 1, "/tx 文本 2 -3", random), "negative amplitude rejected as type token");
            Check(LyricImageAnimation.ParseLine(1, 1, "随便写 /tx 不是歌词", random) == null, "directive must begin the line");
        }

        private static void TestNaming()
        {
            int index = 1;
            List<string> first = LyricImageAnimation.AssignNames("words", 1, 3, ref index);
            Check(first.Count == 3 && first[0] == "words-floor1-1" && first[1] == "words-floor1-2" && first[2] == "words-floor1-3" && index == 4, "floor numbering starts at one and increments");
            List<string> second = LyricImageAnimation.AssignNames("words", 1, 2, ref index);
            Check(second[0] == "words-floor1-4" && index == 6, "same-floor lines continue numbering");
            index = 1;
            List<string> nextFloor = LyricImageAnimation.AssignNames("words", 42, 1, ref index);
            Check(nextFloor[0] == "words-floor42-1", "a new floor starts at one");
            Check(LyricImageAnimation.FolderName(" words ") == "words-AESlyrics", "output folder suffix");
        }

        private static LyricImageSentence Sentence(int floor, int mask)
        {
            LyricImageSentence sentence = new LyricImageSentence { Floor = floor, Bpm = 120f, TypeMask = mask, Amplitude = 1f };
            sentence.Glyphs.Add(new LyricImageGlyph { Character = "A", FileName = "words-floor" + floor + "-1", X = 0f, Y = 0f });
            sentence.Glyphs.Add(new LyricImageGlyph { Character = "B", FileName = "words-floor" + floor + "-2", X = .2f, Y = .04f });
            return sentence;
        }

        private static void TestImagePlan()
        {
            foreach (int mask in new[] { 1, 2, 4, 3, 5, 6, 7 })
            {
                LyricAnimationPlan plan = LyricAnimation.GenerateImages(
                    new[] { Sentence(2, mask), Sentence(9, mask) }, new Random(5), new LyricAnimationSettings());
                Check(plan.Decorations.Count == 4 && plan.Marker == null && plan.Events.Count > 0, "image plan mask " + mask + " emits four decoration actions without a text marker");
                Check(plan.Decorations[0].IsImage && plan.Decorations[0].ImageFile == "words-floor2-1.png" && plan.Decorations[0].Tag == "words-floor2-1", "image plan stores marker-free file references");
                bool sharedPivot = true;
                foreach (LyricDecorationPlan decoration in plan.Decorations)
                    if (decoration.PivotX != 0f || decoration.PivotY != 0f) sharedPivot = false;
                Check(sharedPivot, "image plan stacks every glyph at pivot (0, 0) without per-glyph offsets");
                bool tagsMatch = true;
                foreach (LyricMovePlan item in plan.Events)
                {
                    bool found = false;
                    foreach (LyricDecorationPlan decoration in plan.Decorations)
                        if (item.Tag == decoration.Tag && item.Floor == (decoration.SourceIndex == 0 ? 2 : 9))
                            found = true;
                    if (!found) tagsMatch = false;
                }
                Check(tagsMatch, "image plan move events reference generated glyph tags on the source floor");
            }
        }

        private static void TestRenderer(string directory, string fontPath)
        {
            string output = Path.Combine(directory, "pics");
            using (LyricImageRenderer renderer = new LyricImageRenderer(fontPath))
            {
                int index = 1;
                List<LyricImageGlyph> glyphs = renderer.Render("A B", output, "words", 4, ref index);
                Check(glyphs.Count == 2 && index == 3, "space keeps advance but produces no image or index");
                Check(glyphs[0].FileName == "words-floor4-1" && glyphs[1].FileName == "words-floor4-2", "rendered glyph filenames follow floor and index");
                Check(glyphs[0].X == 0f && glyphs[0].Y == 0f && glyphs[1].X == 0f && glyphs[1].Y == 0f, "image glyphs ignore text advances and share one stacking pivot");
                int before = index;
                List<LyricImageGlyph> continued = renderer.Render("ab", output, "words", 4, ref index);
                Check(continued.Count == 2 && continued[0].FileName == "words-floor4-3" && continued[1].FileName == "words-floor4-4" && index == before + 2, "next sentence on same floor continues numbering");
                Check(continued[0].X == 0f && continued[0].Y == 0f, "first visible glyph is the placement anchor");
                Check(continued[1].X == 0f && continued[1].Y == 0f, "second glyph shares the first glyph's pivot with no advance or baseline shift");

                int otherIndex = 1;
                List<LyricImageGlyph> descender = renderer.Render("ag", output, "words", 4, ref otherIndex);
                Check(descender[0].X == 0f && descender[0].Y == 0f && descender[1].X == 0f && descender[1].Y == 0f, "descender ink also stays at the shared pivot");

                int mixedIndex = 1;
                List<LyricImageGlyph> mixed = renderer.Render("你好A", output, "mix", 9, ref mixedIndex);
                Check(mixed.Count == 3 && mixedIndex == 4 && mixed[0].X == 0f && mixed[0].Y == 0f && mixed[1].X == 0f && mixed[1].Y == 0f && mixed[2].X == 0f && mixed[2].Y == 0f, "CJK and Latin render the same way and share one stacking pivot");

                foreach (LyricImageGlyph glyph in mixed)
                {
                    string file = Path.Combine(output, glyph.FileName + ".png");
                    Check(File.Exists(file), "PNG emitted: " + glyph.FileName);
                    using (Bitmap bitmap = new Bitmap(file))
                    {
                        Check(bitmap.Width == 400 && bitmap.Height == 400 && bitmap.PixelFormat == PixelFormat.Format32bppArgb, "400 square ARGB PNG " + glyph.Character);
                        int ink = 0;
                        int colored = 0;
                        int left = 400, top = 400, right = -1, bottom = -1;
                        for (int y = 0; y < bitmap.Height; y++)
                        for (int x = 0; x < bitmap.Width; x++)
                        {
                            Color p = bitmap.GetPixel(x, y);
                            if (p.A > 0)
                            {
                                ink++;
                                if (x < left) left = x;
                                if (x > right) right = x;
                                if (y < top) top = y;
                                if (y > bottom) bottom = y;
                                if (p.R != p.G || p.G != p.B || p.R < 240) colored++;
                            }
                        }
                        Check(ink > 300, "glyph contains visible ink: " + glyph.Character);
                        if (ink <= 300) Console.WriteLine("DEBUG " + file + " ink=" + ink + " box=" + left + "," + top + "," + right + "," + bottom + " mode=" + bitmap.PixelFormat + " sample=" + bitmap.GetPixel(200,200));
                        Check(colored == 0, "ink is white with transparency only: " + glyph.Character);
                        Check(bitmap.GetPixel(0, 0).A == 0 && bitmap.GetPixel(399, 399).A == 0, "corners are transparent: " + glyph.Character);
                        Check(left > 0 && top > 0 && right < 399 && bottom < 399, "glyph is inset inside canvas: " + glyph.Character);
                        Check(right - left + 1 <= 362 && bottom - top + 1 <= 362, "glyph fits within planned extent: " + glyph.Character);
                    }
                }
            }
            Throws<FileNotFoundException>(() => new LyricImageRenderer(Path.Combine(directory, "missing.ttf")), "missing font produces clear failure");
        }
    }
}
