using System;
using System.Collections.Generic;
using System.Linq;

namespace AdofaiEventStudio
{
    internal static class LyricAnimationTest
    {
        private static int _checks;
        private static int _failures;

        private static int Main()
        {
            try
            {
                TestSourceDetection();
                TestSentenceAndCharacterDecorationPlan();
                TestLayoutModes();
                TestExplicitFourDirections();
                TestExplicitEightDirections();
                TestFlashTiming();
                TestScaleTimingAndAmplitude();
                TestCustomMultiSettings();
                TestCustomFlashSettings();
                TestCustomScaleSettings();
                TestCustomMixedDelays();
                TestInvalidSettings();
                TestCombinedOrderAndVisible();
                TestRandomDirectives();
                TestInvalidDirectives();
                TestEntranceEasingSelection();
                TestExitSettingsValidation();
                TestMultiExitReturnsAlongPath();
                TestFlashExitToggles();
                TestScaleExitShrinks();
                TestExitWaitTimingAndCombinedTypes();
                TestImageLyricsUseExitAnimation();
            }
            catch (Exception exception)
            {
                _failures++;
                Console.WriteLine("UNEXPECTED: " + exception);
            }

            Console.WriteLine(
                _failures == 0
                    ? "LyricAnimationTest: PASS (" + _checks + " checks)"
                    : "LyricAnimationTest: FAIL (" + _failures + " of " +
                      _checks + " checks)");
            return _failures == 0 ? 0 : 1;
        }

        private static void TestSourceDetection()
        {
            Check(LyricAnimation.IsSourceTag("/tx"), "/tx is a source tag");
            Check(LyricAnimation.IsSourceTag("/tx 2 1.5"), "/tx with options is a source tag");
            Check(!LyricAnimation.IsSourceTag("AESLyric-s1-1"), "generated tag is not a source");
            Check(!LyricAnimation.IsSourceTag(" tx 2"), "leading space is not /tx");
            Check(!LyricAnimation.IsSourceTag(null), "null is not a source tag");
        }

        private static void TestSentenceAndCharacterDecorationPlan()
        {
            LyricSource a = Source(3, "/tx 3", "A\uD83D\uDE00B", 1.25f, 50f, 100f, 120f);
            LyricSource b = Source(9, "/tx 2", "歌词", -2f, 75f, 80f, 90f);
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource> { a, b },
                new Random(1));

            Check(plan.SentenceCount == 2, "two sentences");
            Check(plan.Decorations.Count == 5, "three code points plus two Chinese characters");
            Check(plan.Decorations[0].Tag == "AESLyric-s1-1", "first sentence tag");
            Check(plan.Decorations[0].Text == "A", "first character");
            Check(plan.Decorations[1].Text == "\uD83D\uDE00", "surrogate pair kept together");
            Check(plan.Decorations[1].Tag == "AESLyric-s1-2", "second character tag");
            Check(plan.Decorations[2].Text == "B", "third character");
            Check(plan.Decorations[2].PivotX == 1f, "third character rests at x=1.0");
            Check(plan.Decorations[2].PivotY == 50f, "rest y comes from the source pivot");
            Check(plan.Decorations[3].Tag == "AESLyric-s2-1", "second sentence numbering restarts");
            Check(plan.Decorations[3].PivotX == 0f, "second sentence first character rest x");
            Check(plan.Decorations[3].PivotY == 75f, "second sentence rest y");
            Check(plan.Decorations[4].PivotX == 0.5f, "second sentence second character rest x");
            Check(plan.Decorations.All(x => x.SourceIndex >= 0), "decoration source indices");
            Check(plan.Marker != null, "one location marker is planned");
            Check(plan.Marker.Tag == "AESlyricmark" && plan.Marker.Text == "+", "marker tag and text");
            Check(plan.Marker.SourceIndex == 0 && plan.Marker.Floor == 3, "marker follows first source floor");
            Check(plan.Marker.Visible && plan.Marker.Opacity == 100f, "marker is visible at full opacity");
            Check(plan.Marker.PivotX == plan.Decorations[0].PivotX &&
                plan.Marker.PivotY == plan.Decorations[0].PivotY,
                "marker sits at the first generated character position");
        }

        private static void TestExplicitFourDirections()
        {
            List<LyricSource> sources = new List<LyricSource>();
            for (int i = 0; i < 12; i++)
                sources.Add(Source(0, "/tx 1/4 1", "A", 0f, 0f, 100f, 100f, 100f));
            LyricAnimationPlan plan = LyricAnimation.Generate(sources, new Random(7));
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < sources.Count; i++)
            {
                LyricMovePlan start = plan.Events[i * 2];
                LyricMovePlan settle = plan.Events[i * 2 + 1];
                float dx = start.PivotX - 0f;
                float dy = start.PivotY - 0f;
                bool xMoves = !float.IsNaN(start.PivotX);
                bool yMoves = !float.IsNaN(start.PivotY);
                Check(xMoves ^ yMoves, "1/4 moves on exactly one axis");
                Check(Math.Abs(Math.Abs(xMoves ? dx : dy) - 2f) < 1e-5f,
                    "1/4 amplitude 1 moves two units");
                Check(xMoves ? float.IsNaN(settle.PivotY) && settle.PivotX == 0f
                             : float.IsNaN(settle.PivotX) && settle.PivotY == 0f,
                    "1/4 settle returns the moving axis and leaves the other untouched");
                seen.Add((xMoves ? Math.Sign(dx) : 0) + "," + (yMoves ? Math.Sign(dy) : 0));
                Check(start.Duration == 0f && start.Ease == "Linear", "1/4 start timing");
                Check(start.Visible == true && start.Opacity == 0f, "1/4 start state");
                Check(settle.Duration == 2f && settle.Ease == "OutCirc", "1/4 settle timing");
                Check(settle.Opacity == 100f && !settle.Visible.HasValue, "1/4 settle state");
            }
            Check(seen.SetEquals(new[] { "1,0", "-1,0", "0,1", "0,-1" }), "1/4 covers exactly four cardinal directions");
        }

        private static void TestLayoutModes()
        {
            float[] widths = { 0f, 0.17f, 0.63f, 1f };
            float[] heights = { 0f, -0.12f, 0.08f, 0.035f };
            LyricAnimationSettings natural = new LyricAnimationSettings
            {
                ExitEnabled = false,
                LayoutMode = LyricLayoutMode.GlyphWidth
            };
            LyricSource source = Source(0, "/tx 1/8 2", "iW A", 3f, 4f, 100f, 100f);
            source.GlyphOffsets = widths;
            source.GlyphVerticalOffsets = heights;
            LyricAnimationPlan glyphPlan = LyricAnimation.Generate(
                new List<LyricSource> { source }, new Random(1), natural);
            Check(glyphPlan.Decorations.Count == 4, "glyph layout keeps code-point count");
            Check(glyphPlan.Decorations[0].PivotX == widths[0] &&
                glyphPlan.Decorations[1].PivotX == widths[1] &&
                glyphPlan.Decorations[2].PivotX == widths[2] &&
                glyphPlan.Decorations[3].PivotX == widths[3],
                "source glyph offsets become each character's resting x");
            Check(glyphPlan.Decorations[0].PivotY == 4f + heights[0] &&
                glyphPlan.Decorations[1].PivotY == 4f + heights[1] &&
                glyphPlan.Decorations[2].PivotY == 4f + heights[2] &&
                glyphPlan.Decorations[3].PivotY == 4f + heights[3],
                "glyph layout applies each glyph's native vertical centre from the source pivot");
            Check(glyphPlan.Decorations.All(d =>
                Math.Abs((d.PivotY - heights[d.CharacterIndex - 1]) - 4f) < 0.00001f),
                "after removing measured per-glyph offsets the text shares one flat line");
            Check(glyphPlan.Marker.PivotX == widths[0] &&
                glyphPlan.Marker.PivotY == glyphPlan.Decorations[0].PivotY,
                "glyph layout marker uses the first glyph's measured position");
            Check(glyphPlan.Events.Any(e => !float.IsNaN(e.PivotX) &&
                Math.Abs(e.PivotX - widths[1]) < 0.00001f),
                "glyph layout animation originates from measured resting positions");
            Check(glyphPlan.Events.Any(e => !float.IsNaN(e.PivotY) &&
                Math.Abs(e.PivotY - (4f + heights[2])) < 0.00001f),
                "glyph layout vertical motion originates from measured resting y");

            // The same source under the default mode must keep old spacing and
            // ignore any measurement data.
            LyricAnimationPlan equalPlan = LyricAnimation.Generate(
                new List<LyricSource> { source }, new Random(1));
            Check(equalPlan.Decorations[0].PivotX == 0f &&
                equalPlan.Decorations[1].PivotX == 0.5f &&
                equalPlan.Decorations[2].PivotX == 1f &&
                equalPlan.Decorations[3].PivotX == 1.5f,
                "default equal-spacing layout is backward compatible");
            Check(equalPlan.Decorations.All(d => d.PivotY == 4f),
                "default equal-spacing layout ignores measured vertical offsets");
            Check(equalPlan.Marker.PivotY == 4f,
                "default equal-spacing marker stays on the source pivot");

            LyricSource spaced = Source(0, "/tx 3", "中 \u3000文", 0f, 0f, 100f, 100f);
            spaced.GlyphOffsets = new[] { 0f, 0.9f, 0.9f, 1.8f };
            spaced.GlyphVerticalOffsets = new[] { 0f, 0f, 0f, -0.02f };
            LyricAnimationPlan spacedPlan = LyricAnimation.Generate(
                new List<LyricSource> { spaced }, new Random(2), natural);
            Check(spacedPlan.Decorations.Count == 4 &&
                spacedPlan.Decorations[1].PivotX == 0.9f &&
                spacedPlan.Decorations[2].PivotX == 0.9f &&
                spacedPlan.Decorations[3].PivotX == 1.8f,
                "zero-width spaces and repeated positions are preserved in glyph layout");
            Check(spacedPlan.Decorations[2].PivotY == 0f &&
                spacedPlan.Decorations[3].PivotY == -0.02f,
                "spaces and full-width punctuation may carry distinct native vertical centres");

            Func<float[], float[], bool> rejects = delegate(float[] xOffsets, float[] yOffsets)
            {
                LyricSource candidate = Source(0, "/tx 3", "AB", 0f, 0f, 100f, 100f);
                candidate.GlyphOffsets = xOffsets;
                candidate.GlyphVerticalOffsets = yOffsets;
                try
                {
                    LyricAnimation.Generate(
                        new List<LyricSource> { candidate }, new Random(1), natural);
                    return false;
                }
                catch (ArgumentException)
                {
                    return true;
                }
            };
            float[] goodX = { 0f, 0.3f };
            float[] goodY = { 0f, -0.04f };
            Check(rejects(null, goodY), "glyph layout rejects missing horizontal measurements");
            Check(rejects(new[] { 0f }, goodY), "glyph layout rejects a horizontal measurement count mismatch");
            Check(rejects(new[] { 0f, float.NaN }, goodY), "glyph layout rejects NaN horizontal measurements");
            Check(rejects(new[] { 0f, float.PositiveInfinity }, goodY), "glyph layout rejects infinite horizontal measurements");
            Check(rejects(goodX, null), "glyph layout rejects missing vertical measurements");
            Check(rejects(goodX, new[] { 0f }), "glyph layout rejects a vertical measurement count mismatch");
            Check(rejects(goodX, new[] { 0f, float.NaN }), "glyph layout rejects NaN vertical measurements");
            Check(rejects(goodX, new[] { 0f, float.NegativeInfinity }), "glyph layout rejects infinite vertical measurements");
        }

        private static void TestExplicitEightDirections()
        {
            List<LyricSource> sources = new List<LyricSource>();
            for (int i = 0; i < 90; i++)
                sources.Add(Source(0, "/tx 1/8 1", "A", 0f, 3f, 100f, 100f, 100f));
            LyricAnimationPlan plan = LyricAnimation.Generate(sources, new Random(19));
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < sources.Count; i++)
            {
                LyricMovePlan start = plan.Events[i * 2];
                LyricMovePlan settle = plan.Events[i * 2 + 1];
                bool xMoves = !float.IsNaN(start.PivotX);
                bool yMoves = !float.IsNaN(start.PivotY);
                Check(xMoves || yMoves, "1/8 moves on at least one axis");
                if (xMoves)
                    Check(Math.Abs(Math.Abs(start.PivotX) - 2f) < 1e-5f,
                        "1/8 active x axis has full distance");
                if (yMoves)
                    Check(Math.Abs(Math.Abs(start.PivotY - 3f) - 2f) < 1e-5f,
                        "1/8 active y axis has full distance");
                Check(xMoves ? settle.PivotX == 0f : float.IsNaN(settle.PivotX),
                    "1/8 settle x is rest for an active axis and null otherwise");
                Check(yMoves ? settle.PivotY == 3f : float.IsNaN(settle.PivotY),
                    "1/8 settle y is rest for an active axis and null otherwise");
                seen.Add((xMoves ? Math.Sign(start.PivotX) : 0) + "," +
                    (yMoves ? Math.Sign(start.PivotY - 3f) : 0));
            }
            Check(seen.Count == 8, "1/8 covers all eight directions");
        }

        private static void TestFlashTiming()
        {
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource> { Source(0, "/tx 2", "AB", 0f, 0f, 100f, 100f, 100f) },
                new Random(1), new LyricAnimationSettings());
            Check(plan.Events.Count == 20,
                "flash makes five entrance and five exit events per character");
            float[] firstAngles = { 0f, 15f, 30f, 45f, 60f };
            float[] secondAngles = { 30f, 45f, 60f, 75f, 90f };
            for (int i = 0; i < 5; i++)
            {
                LyricMovePlan first = plan.Events[i];
                Check(first.AngleOffset == firstAngles[i], "flash first-character angle " + i);
                Check(first.Visible == (i % 2 == 0), "flash first-character visibility " + i);
                Check(first.Duration == 1f && first.Ease == "Linear", "flash timing " + i);
                Check(!first.HasPivot && !first.HasScale && !first.Opacity.HasValue,
                    "flash only sets its own fields " + i);
                LyricMovePlan second = plan.Events[i + 5];
                Check(second.CharacterIndex == 2, "flash second-character event index");
                Check(second.AngleOffset == secondAngles[i], "flash second-character angle " + i);
                Check(second.Visible == (i % 2 == 0), "flash second-character visibility " + i);
            }

            LyricAnimationPlan fast = LyricAnimation.Generate(
                new List<LyricSource> { Source(0, "/tx 2", "AB", 0f, 0f, 100f, 100f, 500f) },
                new Random(1), new LyricAnimationSettings());
            float[] fastAngles = { 0f, 75f, 150f, 225f, 300f };
            for (int i = 0; i < 5; i++)
            {
                Check(fast.Events[i].AngleOffset == fastAngles[i], "500 BPM flash angle " + i);
                Check(fast.Events[i + 5].AngleOffset == fastAngles[i] + 150f,
                    "500 BPM second character angle " + i);
                Check(fast.Events[i].Duration == 5f && fast.Events[i + 5].Duration == 5f,
                    "flash duration scales with BPM at 500 BPM " + i);
            }

            LyricMovePlan fastExit = fast.Events[10];
            Check(fastExit.AngleOffset == 3750f && fastExit.Duration == 5f,
                "flash exit duration and interval follow BPM scaling");
        }

        private static void TestScaleTimingAndAmplitude()
        {
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource> { Source(20, "/tx 3 1", "AB", 0f, 0f, 100f, 100f, 100f) },
                new Random(1));
            Check(plan.Events.Count == 4, "scale makes two events per character");
            for (int c = 0; c < 2; c++)
            {
                LyricMovePlan grow = plan.Events[c * 2];
                LyricMovePlan restore = plan.Events[c * 2 + 1];
                Check(grow.Floor == 20 && restore.Floor == 20, "scale events use source floor");
                Check(grow.AngleOffset == 30f * c, "scale grow angle");
                Check(restore.AngleOffset == 30f * c + 30f, "scale restore angle");
                Check(grow.Duration == 0f && restore.Duration == 0f, "scale events are instant");
                Check(grow.Ease == "Linear" && restore.Ease == "Linear", "scale ease");
                Check(grow.Visible == true && !restore.Visible.HasValue, "only the grow event enables visibility");
                Check(grow.Opacity == 100f && !restore.Opacity.HasValue,
                    "only the grow event sets opacity to 100%");
                Check(grow.ScaleX == 200f && grow.ScaleY == 200f, "amplitude 1 doubles the source scale");
                Check(restore.ScaleX == 100f && restore.ScaleY == 100f, "restore uses original source scale");
                Check(!grow.HasPivot && !restore.HasPivot,
                    "scale leaves unrelated properties alone");
            }

            LyricAnimationPlan wide = LyricAnimation.Generate(
                new List<LyricSource> { Source(1, "/tx 3 2.5", "A", 0f, 0f, 80f, 120f, 200f) },
                new Random(1));
            Check(wide.Events[0].ScaleX == 400f && wide.Events[0].ScaleY == 600f,
                "scale amplification multiplies both source scale components");
            Check(wide.Events[1].AngleOffset == 60f, "restore angle also uses BPM-scaled delay");
        }

        private static void TestCombinedOrderAndVisible()
        {
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource> { Source(4, "/tx 1\uFF0B2+3 1", "A", 0f, 0f, 100f, 100f, 100f) },
                new Random(1));
            Check(plan.Events.Count == 9, "combined types emit 2 + 5 + 2 events per character");
            Check(plan.Events[0].Opacity == 0f && plan.Events[0].Duration == 0f, "movement events come first");
            Check(plan.Events[0].Ease == "Linear", "movement first event uses Linear");
            Check(plan.Events[1].Opacity == 100f && plan.Events[1].Duration == 2f && plan.Events[1].Ease == "OutCirc",
                "movement settle follows");
            for (int i = 2; i < 7; i++)
            {
                Check(plan.Events[i].Duration == 1f && plan.Events[i].Ease == "Linear",
                    "flash block follows movement");
                Check(plan.Events[i].Visible == ((i - 2) % 2 == 0), "flash visibility order");
            }
            Check(plan.Events[7].HasScale && plan.Events[7].Visible == true, "scale grow comes last");
            Check(plan.Events[7].Opacity == 100f, "scale grow enables full opacity");
            Check(plan.Events[8].HasScale && !plan.Events[8].Visible.HasValue, "scale restore does not overwrite visibility");
            Check(!plan.Events[8].Opacity.HasValue, "scale restore leaves opacity alone");
            Check(plan.Events[7].AngleOffset == 0f && plan.Events[8].AngleOffset == 30f, "combined scale timing");
        }

        private static void TestCustomMultiSettings()
        {
            LyricAnimationSettings settings = new LyricAnimationSettings
            {
                ExitEnabled = false,
                MultiAmplitude = 3f,
                MultiDuration = 4f,
                MultiCharDelay = 10f,
                MultiStartDelay = 5f
            };
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 1/4 2", "AB", 0f, 0f, 100f, 100f, 150f)
                },
                new Random(1),
                settings);
            Check(plan.Events.Count == 4, "custom multi still emits two events per character");
            for (int c = 0; c < 2; c++)
            {
                LyricMovePlan start = plan.Events[c * 2];
                LyricMovePlan settle = plan.Events[c * 2 + 1];
                CheckClose(start.AngleOffset, (5f + 10f * c) * 1.5f,
                    "custom multi start delay and char delay");
                CheckClose(settle.AngleOffset, (5f + 10f * c) * 1.5f,
                    "custom multi settle starts with its character");
                CheckClose(settle.Duration, 4f * 1.5f,
                    "custom multi duration scales with BPM");
                bool xMoves = !float.IsNaN(start.PivotX);
                float rest = c * 0.5f;
                float startOffset = xMoves
                    ? start.PivotX - rest
                    : start.PivotY;
                CheckClose(Math.Abs(startOffset), 2f * 3f * 2f,
                    "custom base amplitude and tag multiplier both apply");
                Check(xMoves ? settle.PivotX == rest && float.IsNaN(settle.PivotY)
                             : settle.PivotY == 0f && float.IsNaN(settle.PivotX),
                    "custom multi returns to the character rest position");
                Check(settle.Ease == "OutCirc" && settle.Opacity == 100f,
                    "custom multi keeps its easing and reveal");
            }
        }

        private static void TestCustomFlashSettings()
        {
            LyricAnimationSettings settings = new LyricAnimationSettings
            {
                ExitEnabled = false,
                FlashDuration = 2.5f,
                FlashInterval = 4f,
                FlashCharDelay = 10f,
                FlashStartDelay = 3f
            };
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 2", "AB", 0f, 0f, 100f, 100f, 150f)
                },
                new Random(1),
                settings);
            Check(plan.Events.Count == 10, "custom flash still toggles five times");
            for (int c = 0; c < 2; c++)
            {
                for (int i = 0; i < 5; i++)
                {
                    LyricMovePlan move = plan.Events[c * 5 + i];
                    CheckClose(move.AngleOffset,
                        (3f + 10f * c + 4f * i) * 1.5f,
                        "custom flash start, char delay and interval");
                    CheckClose(move.Duration, 3.75f,
                        "custom flash duration also scales with BPM");
                    Check(move.Ease == "Linear",
                        "custom flash duration");
                    Check(move.Visible == (i % 2 == 0), "custom flash visibility order");
                }
            }

            LyricAnimationSettings immediate = new LyricAnimationSettings
            {
                ExitEnabled = false,
                FlashDuration = 0.25f,
                FlashInterval = 0f,
                FlashCharDelay = 0f,
                FlashStartDelay = 0f
            };
            LyricAnimationPlan allAtOnce = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 2", "AB", 0f, 0f, 100f, 100f, 100f)
                },
                new Random(1),
                immediate);
            Check(allAtOnce.Events.All(e => e.AngleOffset == 0f && e.Duration == 0.25f),
                "zero flash interval and delays are accepted");
        }

        private static void TestCustomScaleSettings()
        {
            LyricAnimationSettings settings = new LyricAnimationSettings
            {
                ExitEnabled = false,
                ScaleAmplitude = 1.5f,
                ScaleRestoreDelay = 12f,
                ScaleCharDelay = 10f,
                ScaleStartDelay = 5f
            };
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 3 2", "AB", 0f, 0f, 80f, 120f, 200f)
                },
                new Random(1),
                settings);
            Check(plan.Events.Count == 4, "custom scale still emits grow and restore per character");
            for (int c = 0; c < 2; c++)
            {
                LyricMovePlan grow = plan.Events[c * 2];
                LyricMovePlan restore = plan.Events[c * 2 + 1];
                float growTime = (5f + 10f * c) * 2f;
                CheckClose(grow.AngleOffset, growTime, "custom scale start and char delay");
                CheckClose(restore.AngleOffset, growTime + 12f * 2f,
                    "custom scale restore delay");
                Check(grow.ScaleX == 480f && grow.ScaleY == 720f,
                    "custom scale amplitude multiplies source scale and tag multiplier");
                Check(grow.Visible == true && grow.Opacity == 100f,
                    "custom scale grow still reveals at full opacity");
                Check(restore.ScaleX == 80f && restore.ScaleY == 120f,
                    "custom scale restore uses original scale");
                Check(!restore.Visible.HasValue && !restore.Opacity.HasValue,
                    "custom scale restore only sets scale");
            }

            settings.ScaleRestoreDelay = 0f;
            settings.ScaleCharDelay = 0f;
            settings.ScaleStartDelay = 0f;
            LyricAnimationPlan instantRestore = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 3", "A", 0f, 0f, 100f, 100f, 100f)
                },
                new Random(1),
                settings);
            Check(instantRestore.Events[0].AngleOffset == 0f &&
                instantRestore.Events[1].AngleOffset == 0f,
                "zero restore delay is accepted and restores immediately");
        }

        private static void TestCustomMixedDelays()
        {
            LyricAnimationSettings settings = new LyricAnimationSettings
            {
                ExitEnabled = false,
                MultiAmplitude = 2f,
                MultiDuration = 3f,
                MultiCharDelay = 1f,
                MultiStartDelay = 2f,
                FlashDuration = 0.5f,
                FlashInterval = 1f,
                FlashCharDelay = 4f,
                FlashStartDelay = 5f,
                ScaleAmplitude = 3f,
                ScaleRestoreDelay = 6f,
                ScaleCharDelay = 7f,
                ScaleStartDelay = 8f
            };
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 1+2+3 2", "A", 0f, 0f, 100f, 100f, 100f)
                },
                new Random(1),
                settings);
            Check(plan.Events.Count == 9, "custom mixed types keep order and event count");
            Check(plan.Events[0].AngleOffset == 2f && plan.Events[0].Duration == 0f,
                "mixed multi uses its own start delay");
            bool movesX = !float.IsNaN(plan.Events[0].PivotX);
            bool movesY = !float.IsNaN(plan.Events[0].PivotY);
            Check((movesX || movesY) &&
                (!movesX || Math.Abs(Math.Abs(plan.Events[0].PivotX) - 8f) < 1e-5f) &&
                (!movesY || Math.Abs(Math.Abs(plan.Events[0].PivotY) - 8f) < 1e-5f),
                "mixed multi uses base amplitude times tag multiplier");
            Check(plan.Events[1].Duration == 3f && plan.Events[1].Ease == "OutCirc",
                "mixed multi uses its own duration");
            for (int i = 0; i < 5; i++)
            {
                Check(plan.Events[2 + i].AngleOffset == 5f + i,
                    "mixed flash keeps independent start and interval " + i);
                Check(plan.Events[2 + i].Duration == 0.5f,
                    "mixed flash keeps independent duration " + i);
            }
            Check(plan.Events[7].AngleOffset == 8f &&
                plan.Events[7].ScaleX == 1200f && plan.Events[7].ScaleY == 1200f &&
                plan.Events[7].Visible == true && plan.Events[7].Opacity == 100f,
                "mixed scale uses its own start and amplitude multiplier");
            Check(plan.Events[8].AngleOffset == 14f &&
                plan.Events[8].ScaleX == 100f,
                "mixed scale uses its own restore delay");
        }

        private static void TestInvalidSettings()
        {
            KeyValuePair<string, Action<LyricAnimationSettings>>[] invalid =
            {
                Pair("multi amplitude zero", s => s.MultiAmplitude = 0f),
                Pair("multi amplitude NaN", s => s.MultiAmplitude = float.NaN),
                Pair("multi amplitude infinity", s => s.MultiAmplitude = float.PositiveInfinity),
                Pair("multi duration zero", s => s.MultiDuration = 0f),
                Pair("multi duration negative", s => s.MultiDuration = -1f),
                Pair("multi char delay negative", s => s.MultiCharDelay = -0.1f),
                Pair("multi char delay NaN", s => s.MultiCharDelay = float.NaN),
                Pair("multi start delay negative", s => s.MultiStartDelay = -1f),
                Pair("flash duration zero", s => s.FlashDuration = 0f),
                Pair("flash duration infinity", s => s.FlashDuration = float.PositiveInfinity),
                Pair("flash interval negative", s => s.FlashInterval = -1f),
                Pair("flash char delay negative", s => s.FlashCharDelay = -1f),
                Pair("flash start delay NaN", s => s.FlashStartDelay = float.NaN),
                Pair("scale amplitude negative", s => s.ScaleAmplitude = -2f),
                Pair("scale amplitude zero", s => s.ScaleAmplitude = 0f),
                Pair("scale restore delay negative", s => s.ScaleRestoreDelay = -1f),
                Pair("scale restore delay infinity", s => s.ScaleRestoreDelay = float.PositiveInfinity),
                Pair("scale char delay negative", s => s.ScaleCharDelay = -1f),
                Pair("scale start delay NaN", s => s.ScaleStartDelay = float.NaN),
                Pair("unknown lyric layout mode", s => s.LayoutMode = (LyricLayoutMode)99)
            };
            foreach (KeyValuePair<string, Action<LyricAnimationSettings>> item in invalid)
            {
                LyricAnimationSettings settings = new LyricAnimationSettings { ExitEnabled = false };
                item.Value(settings);
                bool threw = false;
                try
                {
                    LyricAnimation.Generate(
                        new List<LyricSource>
                        {
                            Source(0, "/tx 1+2+3", "A", 0f, 0f, 100f, 100f, 100f)
                        },
                        new Random(1),
                        settings);
                }
                catch (ArgumentException)
                {
                    threw = true;
                }
                Check(threw, "invalid menu parameter rejected: " + item.Key);
            }

            LyricAnimationSettings huge = new LyricAnimationSettings
            {
                ExitEnabled = false,
                MultiAmplitude = float.MaxValue / 4f
            };
            Check(ThrowsArgumentException("/tx 1/4 4", huge),
                "overflowing effective multi amplitude is rejected");
            LyricAnimationSettings hugeScale = new LyricAnimationSettings
            {
                ExitEnabled = false,
                ScaleAmplitude = float.MaxValue / 4f
            };
            Check(ThrowsArgumentException("/tx 3 4", hugeScale),
                "overflowing effective scale factor is rejected");
        }

        private static KeyValuePair<string, Action<LyricAnimationSettings>> Pair(
            string name,
            Action<LyricAnimationSettings> apply)
        {
            return new KeyValuePair<string, Action<LyricAnimationSettings>>(name, apply);
        }

        private static bool ThrowsArgumentException(
            string tag,
            LyricAnimationSettings settings)
        {
            try
            {
                LyricAnimation.Generate(
                    new List<LyricSource>
                    {
                        Source(0, tag, "A", 0f, 0f, 100f, 100f, 100f)
                    },
                    new Random(1),
                    settings);
                return false;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }

        private static void CheckClose(float actual, float expected, string message)
        {
            Check(Math.Abs(actual - expected) < 1e-4f,
                message + " (expected " + expected + ", got " + actual + ")");
        }

        private static void TestRandomDirectives()
        {
            List<LyricSource> sources = new List<LyricSource>();
            for (int i = 0; i < 180; i++)
                sources.Add(Source(i, "/tx", "A", 0f, 0f, 100f, 100f, 100f));
            LyricAnimationPlan plan = LyricAnimation.Generate(sources, new Random(12345));
            HashSet<int> masks = new HashSet<int>();
            HashSet<int> directionCounts = new HashSet<int>();
            int cursor = 0;
            for (int i = 0; i < sources.Count; i++)
            {
                int end = cursor;
                while (end < plan.Events.Count && plan.Events[end].Floor == i)
                    end++;
                int groupSize = end - cursor;
                if (groupSize <= 0)
                    throw new InvalidOperationException("Random source has no events.");
                LyricMovePlan first = plan.Events[cursor];
                bool hasType1 = first.Opacity == 0f && first.Duration == 0f && first.HasPivot;
                bool hasFlash = plan.Events
                    .Skip(cursor).Take(groupSize)
                    .Any(e => e.Visible.HasValue && e.Duration == 1f);
                bool hasScale = plan.Events
                    .Skip(cursor).Take(groupSize)
                    .Any(e => e.HasScale);
                int mask = (hasType1 ? 1 : 0) | (hasFlash ? 2 : 0) | (hasScale ? 4 : 0);
                int expectedSize = (hasType1 ? 2 : 0) + (hasFlash ? 5 : 0) + (hasScale ? 2 : 0);
                Check(groupSize == expectedSize, "random source group size matches its mask");
                if (hasType1)
                {
                    int directionCount = (!float.IsNaN(first.PivotX) &&
                        !float.IsNaN(first.PivotY)) ? 8 : 4;
                    directionCounts.Add(directionCount);
                }
                masks.Add(mask);
                cursor = end;
            }
            Check(cursor == plan.Events.Count, "all random groups consumed");
            Check(masks.Count == 7 && masks.All(m => m >= 1 && m <= 7),
                "bare /tx covers all seven non-empty type combinations");
            Check(directionCounts.SetEquals(new[] { 4, 8 }),
                "type 1 randomly uses both four and eight directions");
        }

        private static void TestInvalidDirectives()
        {
            string[] invalid =
            {
                "/tx 9",
                "/tx 1/4+1/8",
                "/tx 1 0",
                "/tx 1 -1",
                "/tx 1 NaN",
                "/tx 1 Infinity",
                "/tx 2 abc",
                "/tx 1 2 3",
                "/tx 1/4++2"
            };
            foreach (string tag in invalid)
            {
                bool threw = false;
                try
                {
                    LyricAnimation.Generate(
                        new List<LyricSource> { Source(0, tag, "A", 0f, 0f, 100f, 100f, 100f) },
                        new Random(1));
                }
                catch (FormatException)
                {
                    threw = true;
                }
                Check(threw, "invalid directive rejected: " + tag);
            }
        }

        private static void TestEntranceEasingSelection()
        {
            LyricAnimationSettings defaults = new LyricAnimationSettings();
            Check(defaults.ExitEnabled && defaults.ExitWaitBeats == 2f,
                "default exit waits two beats");
            Check(defaults.MultiEase == "OutCirc" && defaults.FlashEase == "Linear" &&
                defaults.ScaleEase == "Linear" &&
                defaults.MultiExitEase == "InCirc" && defaults.FlashExitEase == "Linear" &&
                defaults.ScaleExitEase == "Linear" && defaults.ScaleExitDuration == 1f,
                "default entrance and exit easing keep their intended curves");
            Check(LyricAnimationSettings.ReverseEase("OutCirc") == "InCirc" &&
                LyricAnimationSettings.ReverseEase("InCubic") == "OutCubic" &&
                LyricAnimationSettings.ReverseEase("InOutSine") == "InOutSine" &&
                LyricAnimationSettings.ReverseEase("Flash") == "Flash",
                "return easing reverses In/Out variants");
            Check(LyricAnimationSettings.EaseNames.All(LyricAnimationSettings.IsValidEase) &&
                LyricAnimationSettings.EaseNames.All(name =>
                    LyricAnimationSettings.IsValidEase(LyricAnimationSettings.ReverseEase(name))),
                "every offered easing and its return counterpart are valid");

            LyricAnimationSettings settings = new LyricAnimationSettings
            {
                ExitEnabled = false,
                MultiEase = "InCubic",
                FlashEase = "OutQuad",
                ScaleEase = "InOutBack",
                ScaleExitEase = "InOutBack",
                MultiCharDelay = 0f,
                FlashCharDelay = 0f,
                ScaleCharDelay = 0f,
                ScaleRestoreDelay = 0f
            };
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 1/4+2+3", "A", 0f, 0f, 100f, 100f, 100f)
                },
                new Random(1),
                settings);
            Check(plan.Events.Count == 9, "easing selection keeps the entrance event count");
            Check(plan.Events[0].Ease == "Linear" && plan.Events[1].Ease == "InCubic",
                "multi uses its selected entrance easing on the settle move");
            for (int i = 2; i < 7; i++)
                Check(plan.Events[i].Ease == "OutQuad", "flash toggle uses selected easing " + i);
            Check(plan.Events[7].Ease == "Linear" && plan.Events[7].Duration == 0f,
                "instant scale pop remains instant and keeps its setup easing");
            Check(plan.Events[8].Ease == "InOutBack" && plan.Events[8].Duration == 0f,
                "scale restore exposes the selected entrance easing while staying instant");
        }

        private static void TestExitSettingsValidation()
        {
            string[] badEase = { "Unset", "INTERNAL_Zero", "NotAnEase", "" };
            foreach (string name in badEase)
            {
                LyricAnimationSettings a = new LyricAnimationSettings { MultiEase = name };
                LyricAnimationSettings b = new LyricAnimationSettings { FlashEase = name };
                LyricAnimationSettings c = new LyricAnimationSettings { ScaleExitEase = name };
                LyricAnimationSettings f = new LyricAnimationSettings { ScaleEase = name };
                LyricAnimationSettings d = new LyricAnimationSettings { MultiExitEase = name };
                LyricAnimationSettings e = new LyricAnimationSettings { FlashExitEase = name };
                string error;
                Check(!a.TryValidate(out error) && !b.TryValidate(out error) &&
                    !c.TryValidate(out error) && !f.TryValidate(out error) && !d.TryValidate(out error) &&
                    !e.TryValidate(out error), "invalid entrance or exit easing rejected: " + name);
            }
            LyricAnimationSettings negativeWait = new LyricAnimationSettings { ExitWaitBeats = -0.1f };
            LyricAnimationSettings nanWait = new LyricAnimationSettings { ExitWaitBeats = float.NaN };
            LyricAnimationSettings zeroShrink = new LyricAnimationSettings { ScaleExitDuration = 0f };
            LyricAnimationSettings infShrink = new LyricAnimationSettings
            {
                ScaleExitDuration = float.PositiveInfinity
            };
            string message;
            Check(!negativeWait.TryValidate(out message) && !nanWait.TryValidate(out message) &&
                !zeroShrink.TryValidate(out message) && !infShrink.TryValidate(out message),
                "invalid exit wait or shrink duration is rejected");

            LyricAnimationSettings[] invalidExitFields =
            {
                new LyricAnimationSettings { MultiExitAmplitude = 0f },
                new LyricAnimationSettings { MultiExitDuration = 0f },
                new LyricAnimationSettings { MultiExitCharDelay = -1f },
                new LyricAnimationSettings { MultiExitStartDelay = float.NaN },
                new LyricAnimationSettings { FlashExitDuration = 0f },
                new LyricAnimationSettings { FlashExitInterval = -1f },
                new LyricAnimationSettings { FlashExitCharDelay = float.PositiveInfinity },
                new LyricAnimationSettings { FlashExitStartDelay = float.NaN },
                new LyricAnimationSettings { ScaleExitAmplitude = 0f },
                new LyricAnimationSettings { ScaleExitAmplitude = 1.1f },
                new LyricAnimationSettings { ScaleExitDuration = 0f },
                new LyricAnimationSettings { ScaleExitCharDelay = -1f },
                new LyricAnimationSettings { ScaleExitStartDelay = float.PositiveInfinity }
            };
            foreach (LyricAnimationSettings invalidExit in invalidExitFields)
                Check(!invalidExit.TryValidate(out message),
                    "invalid independent exit parameter is rejected");

            Check(ThrowsArgumentExceptionForSettings(new LyricAnimationSettings
                {
                    ExitWaitBeats = float.MaxValue
                }, "/tx 1"),
                "overflowing exit wait in native angle degrees is rejected");
            Check(ThrowsArgumentExceptionForSettings(new LyricAnimationSettings
                {
                    ScaleExitDuration = float.MaxValue
                }, "/tx 3"),
                "overflowing scale exit duration after BPM scaling is rejected");
            Check(ThrowsArgumentExceptionForSettings(new LyricAnimationSettings
                {
                    MultiExitDuration = float.MaxValue
                }, "/tx 1"),
                "overflowing multi exit duration after BPM scaling is rejected");
            Check(ThrowsArgumentExceptionForSettings(new LyricAnimationSettings
                {
                    FlashExitInterval = float.MaxValue
                }, "/tx 2"),
                "overflowing flash exit interval after BPM scaling is rejected");
            Check(ThrowsArgumentExceptionForSettings(new LyricAnimationSettings
                {
                    ScaleExitStartDelay = float.MaxValue
                }, "/tx 3"),
                "overflowing scale exit delay after BPM scaling is rejected");
        }

        private static bool ThrowsArgumentExceptionForSettings(
            LyricAnimationSettings settings, string tag)
        {
            try
            {
                LyricAnimation.Generate(
                    new List<LyricSource>
                    {
                        Source(0, tag, "A", 0f, 0f, 100f, 100f, 500f)
                    },
                    new Random(1), settings);
            }
            catch (ArgumentException)
            {
                return true;
            }
            return false;
        }

        private static void TestMultiExitReturnsAlongPath()
        {
            LyricAnimationSettings settings = new LyricAnimationSettings
            {
                MultiDuration = 2f,
                MultiCharDelay = 30f,
                MultiStartDelay = 0f,
                MultiEase = "OutCirc"
            };
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 1/8 2", "A", 1.25f, -0.75f, 100f, 100f, 100f)
                },
                new Random(3), settings);
            Check(plan.Events.Count == 3, "multi exit adds one return move per character");
            LyricMovePlan start = plan.Events[0];
            LyricMovePlan settle = plan.Events[1];
            LyricMovePlan exit = plan.Events[2];
            Check(start.Opacity == 0f && settle.Opacity == 100f && exit.Opacity == 0f,
                "multi exit fades the visible word back to zero opacity");
            Check(exit.AngleOffset == 720f && exit.Duration == 2f,
                "multi exit starts after entrance (2 beats) and wait (2 beats), using its own duration");
            Check(exit.Ease == "InCirc", "multi return has an independent default exit easing");
            Check(exit.HasPivot && SameValue(exit.PivotX, start.PivotX) &&
                SameValue(exit.PivotY, start.PivotY),
                "multi exit returns to the exact pivot where the character started");
            Check(!exit.HasScale && !exit.Visible.HasValue,
                "multi exit only changes pivot and opacity");
            Check((!float.IsNaN(start.PivotX) || !float.IsNaN(start.PivotY)) &&
                (float.IsNaN(settle.PivotX) == float.IsNaN(start.PivotX)),
                "untouched axes stay null on both legs");

            settings.MultiExitAmplitude = 0.5f;
            settings.MultiExitDuration = 3f;
            settings.MultiExitCharDelay = 10f;
            settings.MultiExitStartDelay = 5f;
            settings.MultiExitEase = "InQuad";
            LyricAnimationPlan custom = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 1/8 2", "A", 1.25f, -0.75f, 100f, 100f, 100f)
                },
                new Random(3), settings);
            LyricMovePlan customStart = custom.Events[0];
            LyricMovePlan customSettle = custom.Events[1];
            LyricMovePlan customExit = custom.Events[2];
            CheckClose(customExit.AngleOffset, 725f,
                "multi exit start delay scales independently from entrance");
            CheckClose(customExit.Duration, 3f,
                "multi exit duration is independent from entrance duration");
            Check(customExit.Ease == "InQuad" && customExit.Opacity == 0f,
                "multi exit uses its own easing and fades out");
            if (!float.IsNaN(customStart.PivotX))
                CheckClose(customExit.PivotX, (customStart.PivotX + customSettle.PivotX) / 2f,
                    "half exit amplitude returns only halfway along the entrance path");
            else
                Check(float.IsNaN(customExit.PivotX), "untouched X stays null on custom return");
            if (!float.IsNaN(customStart.PivotY))
                CheckClose(customExit.PivotY, (customStart.PivotY + customSettle.PivotY) / 2f,
                    "half exit amplitude returns only halfway on Y");
            else
                Check(float.IsNaN(customExit.PivotY), "untouched Y stays null on custom return");
        }

        private static void TestFlashExitToggles()
        {
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 2", "AB", 0f, 0f, 100f, 100f, 100f)
                },
                new Random(1), new LyricAnimationSettings());
            Check(plan.Events.Count == 20, "flash adds five off/on exit toggles per character");
            bool[] expected = { false, true, false, true, false };
            float[] firstExitAngles = { 750f, 765f, 780f, 795f, 810f };
            float[] secondExitAngles = { 780f, 795f, 810f, 825f, 840f };
            for (int i = 0; i < 5; i++)
            {
                LyricMovePlan enter = plan.Events[i];
                LyricMovePlan exit = plan.Events[10 + i];
                Check(enter.Visible == (i % 2 == 0) && exit.Visible == expected[i],
                    "flash entrance is on/off; exit starts off and alternates " + i);
                Check(exit.AngleOffset == firstExitAngles[i] && exit.Duration == 1f &&
                    exit.Ease == "Linear", "flash exit timing " + i);
                Check(!exit.HasPivot && !exit.HasScale && !exit.Opacity.HasValue,
                    "flash exit only toggles visibility " + i);
                LyricMovePlan secondExit = plan.Events[15 + i];
                Check(secondExit.Visible == expected[i] &&
                    secondExit.AngleOffset == secondExitAngles[i],
                    "second character flash exit follows its own delay " + i);
            }

            LyricAnimationSettings custom = new LyricAnimationSettings
            {
                FlashExitDuration = 2f,
                FlashExitInterval = 10f,
                FlashExitCharDelay = 5f,
                FlashExitStartDelay = 7f,
                FlashExitEase = "OutQuad"
            };
            LyricAnimationPlan tuned = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 2", "AB", 0f, 0f, 100f, 100f, 100f)
                },
                new Random(1), custom);
            float[] firstTuned = { 957f, 967f, 977f, 987f, 997f };
            float[] secondTuned = { 962f, 972f, 982f, 992f, 1002f };
            for (int i = 0; i < 5; i++)
            {
                LyricMovePlan exit = tuned.Events[10 + i];
                Check(exit.AngleOffset == firstTuned[i] && exit.Duration == 2f &&
                    exit.Ease == "OutQuad" && exit.Visible == expected[i],
                    "custom flash exit timing/easing/visibility " + i);
                LyricMovePlan secondExit = tuned.Events[15 + i];
                Check(secondExit.AngleOffset == secondTuned[i] &&
                    secondExit.Duration == 2f && secondExit.Ease == "OutQuad" &&
                    secondExit.Visible == expected[i],
                    "custom flash exit char/start delays for second character " + i);
            }
        }

        private static void TestScaleExitShrinks()
        {
            LyricAnimationSettings settings = new LyricAnimationSettings
            {
                ScaleExitDuration = 1.5f,
                ScaleExitEase = "OutBounce"
            };
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 3", "A", 0f, 0f, 80f, 120f, 100f)
                },
                new Random(1), settings);
            Check(plan.Events.Count == 3, "scale adds one exit shrink event per character");
            LyricMovePlan exit = plan.Events[2];
            Check(exit.AngleOffset == 390f && exit.Duration == 1.5f && exit.Ease == "OutBounce",
                "scale exit starts after entrance and wait, with independent easing/duration");
            Check(exit.HasScale && exit.ScaleX == 0f && exit.ScaleY == 0f,
                "scale exit shrinks both axes to zero");
            Check(!exit.HasPivot && !exit.Visible.HasValue && !exit.Opacity.HasValue,
                "scale exit leaves unrelated properties alone");

            settings.ScaleExitAmplitude = 0.25f;
            settings.ScaleExitCharDelay = 10f;
            settings.ScaleExitStartDelay = 5f;
            LyricAnimationPlan partial = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(0, "/tx 3", "AB", 0f, 0f, 80f, 120f, 100f)
                },
                new Random(1), settings);
            Check(partial.Events.Count == 6, "two scale glyphs retain two exit moves");
            LyricMovePlan firstShrink = partial.Events[4];
            LyricMovePlan secondShrink = partial.Events[5];
            CheckClose(firstShrink.AngleOffset, 425f, "first custom scale exit start");
            CheckClose(secondShrink.AngleOffset, 435f, "second custom scale exit start");
            CheckClose(firstShrink.ScaleX, 60f, "partial scale exit keeps a fraction on X");
            CheckClose(firstShrink.ScaleY, 90f, "partial scale exit keeps a fraction on Y");
            Check(secondShrink.ScaleX == 60f && secondShrink.ScaleY == 90f &&
                secondShrink.Duration == 1.5f && secondShrink.Ease == "OutBounce",
                "custom scale exit amplitude, char delay, duration and easing all apply");
        }

        private static void TestExitWaitTimingAndCombinedTypes()
        {
            LyricAnimationSettings settings = new LyricAnimationSettings
            {
                ExitWaitBeats = 5f,
                MultiEase = "InOutCubic",
                FlashEase = "InSine",
                ScaleExitEase = "OutBack",
                MultiDuration = 2f,
                MultiCharDelay = 10f,
                FlashDuration = 1f,
                FlashInterval = 10f,
                FlashCharDelay = 10f,
                ScaleRestoreDelay = 10f,
                ScaleCharDelay = 10f,
                ScaleExitDuration = 1.5f
            };
            LyricAnimationPlan plan = LyricAnimation.Generate(
                new List<LyricSource>
                {
                    Source(5, "/tx 1/4+2+3", "A", 0f, 0f, 100f, 100f, 150f)
                },
                new Random(1), settings);
            Check(plan.Events.Count == 16, "combined entrance and exit emit 9 + 7 events");
            Check(plan.Events[1].Ease == "InOutCubic" && plan.Events[2].Ease == "InSine",
                "custom multi/flash easing reaches their entrance moves");
            Check(plan.Events[7].Ease == "Linear" && plan.Events[8].Ease == "Linear",
                "scale base pop remains instant even when exit easing is selected");
            // At 150 BPM the entrance finishes at angle offset 540 (the
            // multi entrance lasts 2 beats: 180 * 2 * 1.5). Waiting 5 beats
            // then adds 900 * 1.5 = 1350, so independent exits begin at 1890.
            LyricMovePlan multiExit = plan.Events[9];
            CheckClose(multiExit.AngleOffset, 1890f, "combined multi exit angle");
            CheckClose(multiExit.Duration, 3f, "combined multi exit duration");
            Check(multiExit.Ease == "InCirc" && multiExit.Opacity == 0f,
                "multi exit uses its own default easing, not the entrance easing");
            Check(multiExit.HasPivot && SameValue(multiExit.PivotX, plan.Events[0].PivotX) &&
                SameValue(multiExit.PivotY, plan.Events[0].PivotY),
                "multi exit retraces the original entrance direction and full amplitude");

            LyricMovePlan shrink = plan.Events[10];
            Check(shrink.AngleOffset == 1890f && shrink.Duration == 2.25f &&
                shrink.Ease == "OutBack" && shrink.ScaleX == 0f && shrink.ScaleY == 0f,
                "scale exit uses its selected easing/duration and starts after the shared wait");

            // Multi is the longest exit: 1890 + 180 * 3 = 2430. The first
            // character's exit delay is zero, so the flash toggles are
            // back-fitted from that tail and the latest starts at 2430.
            float[] flashAngles = { 2340f, 2362.5f, 2385f, 2407.5f, 2430f };
            bool[] flashVisible = { false, true, false, true, false };
            for (int i = 0; i < 5; i++)
            {
                LyricMovePlan exit = plan.Events[11 + i];
                Check(exit.AngleOffset == flashAngles[i] && exit.Duration == 1.5f &&
                    exit.Visible == flashVisible[i] && exit.Ease == "Linear",
                    "flash exit is back-fitted to the tail of the other exit animations " + i);
            }
        }

        private static void TestImageLyricsUseExitAnimation()
        {
            LyricImageSentence sentence = new LyricImageSentence
            {
                Floor = 7,
                Bpm = 100f,
                TypeMask = 7,
                DirectionMode = 4,
                Amplitude = 1f
            };
            sentence.Glyphs.Add(new LyricImageGlyph
            {
                Character = "歌", FileName = "words-floor7-1", X = 0.25f, Y = -0.125f
            });
            LyricAnimationPlan plan = LyricAnimation.GenerateImages(
                new List<LyricImageSentence> { sentence }, new Random(1),
                new LyricAnimationSettings());
            Check(plan.Events.Count == 16, "image glyphs receive the same full exit sequence");
            LyricMovePlan imageMulti = plan.Events[9];
            Check(imageMulti.Tag == "words-floor7-1" &&
                imageMulti.Opacity == 0f && imageMulti.HasPivot,
                "image multi exit targets the same decoration tag and fades out");
            Check(imageMulti.AngleOffset == 720f && imageMulti.Duration == 2f &&
                imageMulti.Ease == "InCirc" &&
                SameValue(imageMulti.PivotX, plan.Events[0].PivotX) &&
                SameValue(imageMulti.PivotY, plan.Events[0].PivotY),
                "image multi exit retraces its entrance and uses exit controls");
            LyricMovePlan imageShrink = plan.Events[10];
            Check(imageShrink.Tag == "words-floor7-1" && imageShrink.AngleOffset == 720f &&
                imageShrink.Duration == 1f && imageShrink.Ease == "Linear" &&
                imageShrink.HasScale && imageShrink.ScaleX == 0f &&
                imageShrink.ScaleY == 0f,
                "image scale exit shrinks the rendered sprite to zero");
            LyricMovePlan imageFlash = plan.Events[11];
            Check(imageFlash.Tag == "words-floor7-1" &&
                imageFlash.AngleOffset == 1020f && imageFlash.Visible == false &&
                imageFlash.Duration == 1f && imageFlash.Ease == "Linear",
                "image flash exit is fitted after the multi exit tail and starts off");
            Check(plan.Events[15].AngleOffset == 1080f && plan.Events[15].Visible == false,
                "image flash exit finishes with its latest off toggle at the tail");
        }

        private static bool SameValue(float a, float b)
        {
            return (float.IsNaN(a) && float.IsNaN(b)) || a == b;
        }

        private static LyricSource Source(
            int floor,
            string tag,
            string text,
            float px,
            float py,
            float sx,
            float sy,
            float bpm = 100f)
        {
            return new LyricSource
            {
                Floor = floor,
                Tag = tag,
                Text = text,
                PivotX = px,
                PivotY = py,
                ScaleX = sx,
                ScaleY = sy,
                Bpm = bpm
            };
        }

        private static void Check(bool condition, string message)
        {
            _checks++;
            if (condition)
                return;
            _failures++;
            Console.WriteLine("FAIL: " + message);
        }
    }
}
