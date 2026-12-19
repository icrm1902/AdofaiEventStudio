using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AdofaiEventStudio
{
    /// <summary>
    /// A snapshot of one /tx AddText source. The classes in this file are
    /// deliberately independent of Unity and ADOFAI so the lyric rules can be
    /// compiled and tested as plain data.
    /// </summary>
    internal sealed class LyricSource
    {
        public int Floor;
        public string Tag;
        public string Text;
        public float PivotX;
        public float PivotY;
        public float ScaleX;
        public float ScaleY;
        public float Bpm;
        // Optional per-character rest offsets in pivot-grid units, captured
        // from the source's native font. GlyphOffsets are relative to the first
        // character horizontally; GlyphVerticalOffsets preserve each glyph's
        // vertical centre relative to the source line. Used by GlyphWidth.
        public float[] GlyphOffsets;
        public float[] GlyphVerticalOffsets;
    }

    internal sealed class LyricDecorationPlan
    {
        public int SourceIndex;
        public int SentenceNumber;
        public int CharacterIndex;
        public string Tag;
        public string Text;
        public bool IsImage;
        public string ImageFile;
        public float PivotX;
        public float PivotY;
    }

    internal sealed class LyricMovePlan
    {
        public int SourceIndex;
        public int SentenceNumber;
        public int CharacterIndex;
        public int Floor;
        public string Tag;
        public float Duration;
        public bool? Visible;
        public float? Opacity;
        public float AngleOffset;
        public string Ease;
        public bool HasPivot;
        // float.NaN is the native representation of a JSON null component.
        public float PivotX;
        public float PivotY;
        public bool HasScale;
        public float ScaleX;
        public float ScaleY;
    }

    internal sealed class LyricMarkerPlan
    {
        public int SourceIndex;
        public int Floor;
        public string Tag;
        public string Text;
        public bool Visible;
        public float Opacity;
        public float PivotX;
        public float PivotY;
    }

    internal sealed class LyricAnimationPlan
    {
        public readonly List<LyricDecorationPlan> Decorations =
            new List<LyricDecorationPlan>();
        public readonly List<LyricMovePlan> Events =
            new List<LyricMovePlan>();
        public LyricMarkerPlan Marker;
        public int SentenceCount;
    }

    internal static class LyricAnimation
    {
        internal const string MarkerTag = "AESlyricmark";
        internal const string MarkerText = "+";
        private const int TypeMulti = 1;
        private const int TypeFlash = 2;
        private const int TypeScale = 4;

        internal sealed class Directive
        {
            public int TypeMask;
            public int DirectionMode; // 0 random 4/8, 4 only four, 8 only eight.
            public float Amplitude;
        }

        internal static bool IsSourceTag(string tag)
        {
            return tag != null &&
                tag.StartsWith("/tx", StringComparison.Ordinal);
        }

        internal static LyricAnimationPlan Generate(
            IList<LyricSource> sources,
            Random random)
        {
            // The two-argument entry point is the legacy entrance-only API used
            // by existing callers and regression tests. The editor calls the
            // three-argument overload with the user's exit settings enabled.
            return Generate(sources, random, new LyricAnimationSettings
            {
                ExitEnabled = false
            });
        }

        internal static LyricAnimationPlan Generate(
            IList<LyricSource> sources,
            Random random,
            LyricAnimationSettings settings)
        {
            if (sources == null)
                throw new ArgumentNullException("sources");
            if (random == null)
                throw new ArgumentNullException("random");
            if (settings == null)
                throw new ArgumentNullException("settings");
            string settingsError;
            if (!settings.TryValidate(out settingsError))
                throw new ArgumentException(settingsError);

            LyricAnimationPlan plan = new LyricAnimationPlan();
            plan.SentenceCount = sources.Count;
            if (sources.Count > 0)
            {
                plan.Marker = new LyricMarkerPlan
                {
                    SourceIndex = 0,
                    Floor = sources[0].Floor,
                    Tag = MarkerTag,
                    Text = MarkerText,
                    Visible = true,
                    Opacity = 100f,
                    PivotX = 0f,
                    PivotY = sources[0].PivotY
                };
            }

            for (int sourceIndex = 0; sourceIndex < sources.Count; sourceIndex++)
            {
                LyricSource source = sources[sourceIndex];
                if (source == null)
                    throw new ArgumentException("歌词源不能为空。");
                if (source.Floor < 0)
                    throw new ArgumentException("歌词源楼层不能小于 0。");
                if (!IsFinitePositive(source.Bpm))
                    throw new ArgumentException("歌词源所在楼层的 BPM 必须大于 0。");

                Directive directive = ParseDirective(source.Tag, random);
                List<string> characters = SplitCharacters(source.Text);
                if (characters.Count == 0)
                    throw new ArgumentException("歌词源文本为空: " + source.Tag);
                if (settings.LayoutMode == LyricLayoutMode.GlyphWidth)
                    ValidateGlyphLayout(source, characters.Count);

                int sentence = sourceIndex + 1;
                List<LyricCharacterTiming> timing = new List<LyricCharacterTiming>();
                float sentenceEntranceEnd = float.NegativeInfinity;
                for (int characterIndex = 0;
                    characterIndex < characters.Count;
                    characterIndex++)
                {
                    int number = characterIndex + 1;
                    string tag = "AESLyric-s" + sentence.ToString(
                        CultureInfo.InvariantCulture) + "-" + number.ToString(
                        CultureInfo.InvariantCulture);
                    float restX = settings.LayoutMode == LyricLayoutMode.EqualSpacing
                        ? characterIndex * 0.5f
                        : source.GlyphOffsets[characterIndex];
                    float restY = settings.LayoutMode == LyricLayoutMode.EqualSpacing
                        ? source.PivotY
                        : source.PivotY + source.GlyphVerticalOffsets[characterIndex];
                    if (sourceIndex == 0 && characterIndex == 0)
                        plan.Marker.PivotY = restY;

                    plan.Decorations.Add(new LyricDecorationPlan
                    {
                        SourceIndex = sourceIndex,
                        SentenceNumber = sentence,
                        CharacterIndex = number,
                        Tag = tag,
                        Text = characters[characterIndex],
                        PivotX = restX,
                        PivotY = restY
                    });

                    float beatScale = source.Bpm / 100f;
                    MultiEntrance multi = default(MultiEntrance);
                    bool hasMulti = false;
                    bool hasFlash = false;
                    bool hasScale = false;
                    float characterEntranceEnd = float.NegativeInfinity;
                    if ((directive.TypeMask & TypeMulti) != 0)
                    {
                        multi = AppendMulti(
                            plan,
                            source,
                            directive,
                            random,
                            sourceIndex,
                            sentence,
                            number,
                            tag,
                            restX,
                            restY,
                            characterIndex,
                            settings,
                            beatScale);
                        hasMulti = true;
                        characterEntranceEnd = Math.Max(characterEntranceEnd, multi.End);
                    }
                    if ((directive.TypeMask & TypeFlash) != 0)
                    {
                        float flashEnd = AppendFlash(
                            plan,
                            source,
                            sourceIndex,
                            sentence,
                            number,
                            tag,
                            characterIndex,
                            settings,
                            beatScale);
                        hasFlash = true;
                        characterEntranceEnd = Math.Max(characterEntranceEnd, flashEnd);
                    }
                    if ((directive.TypeMask & TypeScale) != 0)
                    {
                        float scaleEnd = AppendScale(
                            plan,
                            source,
                            directive,
                            sourceIndex,
                            sentence,
                            number,
                            tag,
                            characterIndex,
                            settings,
                            beatScale);
                        hasScale = true;
                        characterEntranceEnd = Math.Max(characterEntranceEnd, scaleEnd);
                    }
                    sentenceEntranceEnd = Math.Max(sentenceEntranceEnd, characterEntranceEnd);
                    timing.Add(new LyricCharacterTiming
                    {
                        SourceIndex = sourceIndex,
                        Sentence = sentence,
                        CharacterIndex = characterIndex,
                        Number = number,
                        Tag = tag,
                        RestX = restX,
                        RestY = restY,
                        Multi = multi,
                        HasMulti = hasMulti,
                        HasFlash = hasFlash,
                        HasScale = hasScale
                    });
                }
                if (settings.ExitEnabled && timing.Count > 0)
                    AppendSentenceExits(plan, source, timing, settings, source.Bpm / 100f,
                        sentenceEntranceEnd);
            }

            return plan;
        }

        /// <summary>
        /// Builds movement plans for already rendered image glyphs. Image
        /// decorations are created separately by the runtime; each source is a
        /// parsed editor-comment sentence. Image glyphs all share pivot (0, 0).
        /// </summary>
        internal static LyricAnimationPlan GenerateImages(
            IList<LyricImageSentence> sentences,
            Random random,
            LyricAnimationSettings settings)
        {
            if (sentences == null)
                throw new ArgumentNullException("sentences");
            if (random == null)
                throw new ArgumentNullException("random");
            if (settings == null)
                throw new ArgumentNullException("settings");
            string settingsError;
            if (!settings.TryValidate(out settingsError))
                throw new ArgumentException(settingsError);

            LyricAnimationPlan plan = new LyricAnimationPlan();
            plan.SentenceCount = sentences.Count;
            for (int sentenceIndex = 0; sentenceIndex < sentences.Count; sentenceIndex++)
            {
                LyricImageSentence sentence = sentences[sentenceIndex];
                if (sentence == null)
                    throw new ArgumentException("图片歌词句不能为空。");
                if (sentence.Floor < 0)
                    throw new ArgumentException("图片歌词附录所在楼层不能小于 0。");
                if (!IsFinitePositive(sentence.Bpm))
                    throw new ArgumentException("图片歌词所在楼层的 BPM 必须大于 0。");
                if (sentence.Glyphs.Count == 0)
                    continue;

                LyricSource source = new LyricSource
                {
                    Floor = sentence.Floor,
                    Tag = "图片歌词第 " + (sentenceIndex + 1).ToString(CultureInfo.InvariantCulture) + " 句",
                    Bpm = sentence.Bpm,
                    // Native AddDecoration scale is in percent: 25% of a
                    // 400px/100PPU sprite is one track tile per side.
                    ScaleX = 25f,
                    ScaleY = 25f,
                    PivotX = 0f,
                    PivotY = 0f
                };
                Directive directive = new Directive
                {
                    TypeMask = sentence.TypeMask,
                    DirectionMode = sentence.DirectionMode,
                    Amplitude = sentence.Amplitude
                };
                int sentenceNumber = sentenceIndex + 1;
                List<LyricCharacterTiming> timing = new List<LyricCharacterTiming>();
                float sentenceEntranceEnd = float.NegativeInfinity;
                for (int glyphIndex = 0; glyphIndex < sentence.Glyphs.Count; glyphIndex++)
                {
                    LyricImageGlyph glyph = sentence.Glyphs[glyphIndex];
                    int number = glyphIndex + 1;
                    // Image lyrics are intentionally stacked at one pivot: do
                    // not convert font advances or baseline differences into
                    // per-glyph pivot offsets.
                    float restX = 0f;
                    float restY = 0f;
                    plan.Decorations.Add(new LyricDecorationPlan
                    {
                        SourceIndex = sentenceIndex,
                        SentenceNumber = sentenceNumber,
                        CharacterIndex = number,
                        Tag = glyph.FileName,
                        Text = glyph.Character,
                        IsImage = true,
                        ImageFile = glyph.FileName + ".png",
                        PivotX = restX,
                        PivotY = restY
                    });
                    float beatScale = source.Bpm / 100f;
                    MultiEntrance multi = default(MultiEntrance);
                    bool hasMulti = false;
                    bool hasFlash = false;
                    bool hasScale = false;
                    float characterEntranceEnd = float.NegativeInfinity;
                    if ((directive.TypeMask & TypeMulti) != 0)
                    {
                        multi = AppendMulti(plan, source, directive, random, sentenceIndex,
                            sentenceNumber, number, glyph.FileName, restX, restY,
                            glyphIndex, settings, beatScale);
                        hasMulti = true;
                        characterEntranceEnd = Math.Max(characterEntranceEnd, multi.End);
                    }
                    if ((directive.TypeMask & TypeFlash) != 0)
                    {
                        float flashEnd = AppendFlash(plan, source, sentenceIndex, sentenceNumber,
                            number, glyph.FileName, glyphIndex, settings, beatScale);
                        hasFlash = true;
                        characterEntranceEnd = Math.Max(characterEntranceEnd, flashEnd);
                    }
                    if ((directive.TypeMask & TypeScale) != 0)
                    {
                        float scaleEnd = AppendScale(plan, source, directive, sentenceIndex,
                            sentenceNumber, number, glyph.FileName, glyphIndex,
                            settings, beatScale);
                        hasScale = true;
                        characterEntranceEnd = Math.Max(characterEntranceEnd, scaleEnd);
                    }
                    sentenceEntranceEnd = Math.Max(sentenceEntranceEnd, characterEntranceEnd);
                    timing.Add(new LyricCharacterTiming
                    {
                        SourceIndex = sentenceIndex,
                        Sentence = sentenceNumber,
                        CharacterIndex = glyphIndex,
                        Number = number,
                        Tag = glyph.FileName,
                        RestX = restX,
                        RestY = restY,
                        Multi = multi,
                        HasMulti = hasMulti,
                        HasFlash = hasFlash,
                        HasScale = hasScale
                    });
                }
                if (settings.ExitEnabled && timing.Count > 0)
                    AppendSentenceExits(plan, source, timing, settings, source.Bpm / 100f,
                        sentenceEntranceEnd);
            }
            return plan;
        }

        private struct MultiEntrance
        {
            public int DX;
            public int DY;
            public float Distance;
            public float Duration;
            public float End;
        }

        private static MultiEntrance AppendMulti(
            LyricAnimationPlan plan,
            LyricSource source,
            Directive directive,
            Random random,
            int sourceIndex,
            int sentence,
            int number,
            string tag,
            float restX,
            float restY,
            int characterIndex,
            LyricAnimationSettings settings,
            float beatScale)
        {
            int dx;
            int dy;
            PickDirection(directive.DirectionMode, random, out dx, out dy);
            float distance = 2f * settings.MultiAmplitude * directive.Amplitude;
            float charDelay = (settings.MultiStartDelay +
                settings.MultiCharDelay * characterIndex) * beatScale;
            float duration = settings.MultiDuration * beatScale;
            if (!IsFinite(distance))
                throw new ArgumentException("多向切入的基础幅度与标签幅度的乘积过大。");
            if (!IsFinite(charDelay))
                throw new ArgumentException("多向切入的延迟数值过大。");
            if (!IsFinite(duration))
                throw new ArgumentException("多向切入的进入时长数值过大。");

            LyricMovePlan start = NewMove(
                sourceIndex, sentence, number, source.Floor, tag,
                charDelay, "Linear");
            start.Duration = 0f;
            start.Visible = true;
            start.Opacity = 0f;
            start.HasPivot = true;
            // An untouched axis is encoded as null, which is float.NaN in
            // ADOFAI's native Vector2 data.
            start.PivotX = dx == 0
                ? float.NaN
                : restX + dx * distance;
            start.PivotY = dy == 0
                ? float.NaN
                : restY + dy * distance;
            plan.Events.Add(start);

            LyricMovePlan settle = NewMove(
                sourceIndex, sentence, number, source.Floor, tag,
                charDelay, settings.MultiEase);
            settle.Duration = duration;
            settle.Opacity = 100f;
            settle.HasPivot = true;
            settle.PivotX = dx == 0 ? float.NaN : restX;
            settle.PivotY = dy == 0 ? float.NaN : restY;
            plan.Events.Add(settle);
            float end = charDelay + 180f * duration;
            if (!IsFinite(end))
                throw new ArgumentException("多向切入的进入时长数值过大。");
            return new MultiEntrance
            {
                DX = dx,
                DY = dy,
                Distance = distance,
                Duration = duration,
                End = end
            };
        }

        private static float AppendFlash(
            LyricAnimationPlan plan,
            LyricSource source,
            int sourceIndex,
            int sentence,
            int number,
            string tag,
            int characterIndex,
            LyricAnimationSettings settings,
            float beatScale)
        {
            float duration = settings.FlashDuration * beatScale;
            if (!IsFinite(duration))
                throw new ArgumentException("闪烁的单次时长数值过大。");
            bool visible = true;
            float lastOffset = 0f;
            for (int i = 0; i < 5; i++)
            {
                float angleOffset = (settings.FlashStartDelay +
                    settings.FlashCharDelay * characterIndex +
                    i * settings.FlashInterval) * beatScale;
                if (!IsFinite(angleOffset))
                    throw new ArgumentException("闪烁的间隔或延迟数值过大。");
                LyricMovePlan move = NewMove(
                    sourceIndex, sentence, number, source.Floor, tag,
                    angleOffset,
                    settings.FlashEase);
                move.Duration = duration;
                move.Visible = visible;
                plan.Events.Add(move);
                visible = !visible;
                lastOffset = angleOffset;
            }
            float end = lastOffset + 180f * duration;
            if (!IsFinite(end))
                throw new ArgumentException("闪烁的间隔或延迟数值过大。");
            return end;
        }

        private static float AppendScale(
            LyricAnimationPlan plan,
            LyricSource source,
            Directive directive,
            int sourceIndex,
            int sentence,
            int number,
            string tag,
            int characterIndex,
            LyricAnimationSettings settings,
            float beatScale)
        {
            // A base amplitude of 1 is a 2x pop. The tag's amplitude is an
            // additional multiplier for this sentence.
            float factor = 2f * settings.ScaleAmplitude * directive.Amplitude;
            float enlargeTime = (settings.ScaleStartDelay +
                settings.ScaleCharDelay * characterIndex) * beatScale;
            float restoreTime = enlargeTime +
                settings.ScaleRestoreDelay * beatScale;
            if (!IsFinite(factor))
                throw new ArgumentException("缩放的基础幅度与标签幅度的乘积过大。");
            if (!IsFinite(enlargeTime) || !IsFinite(restoreTime))
                throw new ArgumentException("缩放的延迟数值过大。");
            LyricMovePlan enlarge = NewMove(
                sourceIndex, sentence, number, source.Floor, tag,
                enlargeTime, "Linear");
            enlarge.Duration = 0f;
            enlarge.Visible = true;
            enlarge.Opacity = 100f;
            enlarge.HasScale = true;
            enlarge.ScaleX = source.ScaleX * factor;
            enlarge.ScaleY = source.ScaleY * factor;
            plan.Events.Add(enlarge);

            LyricMovePlan restore = NewMove(
                sourceIndex, sentence, number, source.Floor, tag,
                restoreTime,
                settings.ScaleEase);
            restore.Duration = 0f;
            restore.HasScale = true;
            restore.ScaleX = source.ScaleX;
            restore.ScaleY = source.ScaleY;
            plan.Events.Add(restore);
            return restoreTime;
        }

        private struct LyricCharacterTiming
        {
            public int SourceIndex;
            public int Sentence;
            public int CharacterIndex;
            public int Number;
            public string Tag;
            public float RestX;
            public float RestY;
            public MultiEntrance Multi;
            public bool HasMulti;
            public bool HasFlash;
            public bool HasScale;
        }

        private static void AppendSentenceExits(
            LyricAnimationPlan plan,
            LyricSource source,
            List<LyricCharacterTiming> timing,
            LyricAnimationSettings settings,
            float beatScale,
            float sentenceEntranceEnd)
        {
            float waitAngle = 180f * settings.ExitWaitBeats * beatScale;
            float exitBase = sentenceEntranceEnd + waitAngle;
            if (!IsFinite(waitAngle) || !IsFinite(exitBase))
                throw new ArgumentException("出场等待时长数值过大。");
            for (int i = 0; i < timing.Count; i++)
            {
                LyricCharacterTiming character = timing[i];
                float multiStart = 0f;
                float multiDuration = 0f;
                float multiEnd = float.NegativeInfinity;
                if (character.HasMulti)
                {
                    multiStart = exitBase +
                        (settings.MultiExitStartDelay +
                         settings.MultiExitCharDelay * character.CharacterIndex) * beatScale;
                    multiDuration = settings.MultiExitDuration * beatScale;
                    multiEnd = multiStart + 180f * multiDuration;
                    if (!IsFinite(multiStart) || !IsFinite(multiDuration) ||
                        !IsFinite(multiEnd))
                        throw new ArgumentException("多向返回的出场时长或延迟数值过大。");
                    AppendMultiExit(plan, source, character.Multi,
                        character.SourceIndex, character.Sentence,
                        character.Number, character.Tag,
                        character.RestX, character.RestY, settings,
                        multiStart, multiDuration);
                }

                float scaleStart = 0f;
                float scaleDuration = 0f;
                float scaleEnd = float.NegativeInfinity;
                if (character.HasScale)
                {
                    scaleStart = exitBase +
                        (settings.ScaleExitStartDelay +
                         settings.ScaleExitCharDelay * character.CharacterIndex) * beatScale;
                    scaleDuration = settings.ScaleExitDuration * beatScale;
                    scaleEnd = scaleStart + 180f * scaleDuration;
                    if (!IsFinite(scaleStart) || !IsFinite(scaleDuration) ||
                        !IsFinite(scaleEnd))
                        throw new ArgumentException("缩小退场的出场时长或延迟数值过大。");
                    AppendScaleExit(plan, source, character.SourceIndex,
                        character.Sentence, character.Number, character.Tag, settings,
                        scaleStart, scaleDuration);
                }

                if (character.HasFlash)
                {
                    float flashDuration = settings.FlashExitDuration * beatScale;
                    if (!IsFinite(flashDuration))
                        throw new ArgumentException("闪烁退场的单次时长数值过大。");
                    // Other exit animations define the timeline tail. Flash's
                    // own duration also participates, then its independent
                    // start/character delays push the flash sequence later.
                    float tail = exitBase;
                    if (character.HasMulti)
                        tail = Math.Max(tail, multiEnd);
                    if (character.HasScale)
                        tail = Math.Max(tail, scaleEnd);
                    tail = Math.Max(tail, exitBase + 180f * flashDuration);
                    float flashDelay = (settings.FlashExitStartDelay +
                        settings.FlashExitCharDelay * character.CharacterIndex) *
                        beatScale;
                    float flashTail = tail + flashDelay;
                    if (!IsFinite(flashTail))
                        throw new ArgumentException("闪烁退场的时长或延迟数值过大。");
                    AppendFlashExit(plan, source, character.SourceIndex,
                        character.Sentence, character.Number, character.Tag,
                        settings, beatScale,
                        flashTail, flashDuration);
                }
            }
        }

        private static void AppendMultiExit(
            LyricAnimationPlan plan,
            LyricSource source,
            MultiEntrance entrance,
            int sourceIndex,
            int sentence,
            int number,
            string tag,
            float restX,
            float restY,
            LyricAnimationSettings settings,
            float exitStart,
            float duration)
        {
            // Retrace the entrance direction back to the displaced pivot (by
            // default exactly the point where the entrance began) and fade to
            // transparent. The exit ease is independent of the entrance ease.
            float distance = entrance.Distance * settings.MultiExitAmplitude;
            if (!IsFinite(distance))
                throw new ArgumentException("多向返回的基础幅度与入场幅度的乘积过大。");
            LyricMovePlan exit = NewMove(
                sourceIndex, sentence, number, source.Floor, tag,
                exitStart, settings.MultiExitEase);
            exit.Duration = duration;
            exit.Opacity = 0f;
            exit.HasPivot = true;
            exit.PivotX = entrance.DX == 0
                ? float.NaN
                : restX + entrance.DX * distance;
            exit.PivotY = entrance.DY == 0
                ? float.NaN
                : restY + entrance.DY * distance;
            // NaN is the intentional "untouched axis" sentinel, not overflow.
            if ((!float.IsNaN(exit.PivotX) && !IsFinite(exit.PivotX)) ||
                (!float.IsNaN(exit.PivotY) && !IsFinite(exit.PivotY)))
                throw new ArgumentException("多向返回的轴心位置数值过大。");
            plan.Events.Add(exit);
        }

        private static void AppendFlashExit(
            LyricAnimationPlan plan,
            LyricSource source,
            int sourceIndex,
            int sentence,
            int number,
            string tag,
            LyricAnimationSettings settings,
            float beatScale,
            float flashTail,
            float duration)
        {
            // Five toggles are fitted backwards from the exit timeline's tail:
            // the maximum angleOffset equals flashTail. Emit them in playback
            // order so equal offsets (interval = 0) still finish with off:
            // off / on / off / on / off.
            float interval = settings.FlashExitInterval * beatScale;
            if (!IsFinite(interval))
                throw new ArgumentException("闪烁退场的间隔数值过大。");
            for (int order = 0; order < 5; order++)
            {
                int stepsBeforeTail = 4 - order;
                float angleOffset = flashTail - stepsBeforeTail * interval;
                if (!IsFinite(angleOffset))
                    throw new ArgumentException("闪烁退场的间隔或延迟数值过大。");
                LyricMovePlan move = NewMove(
                    sourceIndex, sentence, number, source.Floor, tag,
                    angleOffset, settings.FlashExitEase);
                move.Duration = duration;
                move.Visible = order % 2 == 1;
                plan.Events.Add(move);
            }
        }

        private static void AppendScaleExit(
            LyricAnimationPlan plan,
            LyricSource source,
            int sourceIndex,
            int sentence,
            int number,
            string tag,
            LyricAnimationSettings settings,
            float exitStart,
            float duration)
        {
            float remaining = 1f - settings.ScaleExitAmplitude;
            float targetX = source.ScaleX * remaining;
            float targetY = source.ScaleY * remaining;
            if (!IsFinite(targetX) || !IsFinite(targetY))
                throw new ArgumentException("缩小退场的缩放数值过大。");
            LyricMovePlan shrink = NewMove(
                sourceIndex, sentence, number, source.Floor, tag,
                exitStart, settings.ScaleExitEase);
            shrink.Duration = duration;
            shrink.HasScale = true;
            shrink.ScaleX = targetX;
            shrink.ScaleY = targetY;
            plan.Events.Add(shrink);
        }

        private static LyricMovePlan NewMove(
            int sourceIndex,
            int sentence,
            int number,
            int floor,
            string tag,
            float angleOffset,
            string ease)
        {
            return new LyricMovePlan
            {
                SourceIndex = sourceIndex,
                SentenceNumber = sentence,
                CharacterIndex = number,
                Floor = floor,
                Tag = tag,
                AngleOffset = angleOffset,
                Ease = ease
            };
        }

        private static void PickDirection(
            int mode,
            Random random,
            out int dx,
            out int dy)
        {
            int count = mode == 4 ? 4 : (mode == 8 ? 8 : (random.Next(2) == 0 ? 4 : 8));
            // Four directions are the cardinal axes. Eight directions add the
            // four diagonals, where both components move the full distance.
            int[] xs4 = { -1, 1, 0, 0 };
            int[] ys4 = { 0, 0, 1, -1 };
            int[] xs8 = { -1, 1, 0, 0, -1, 1, -1, 1 };
            int[] ys8 = { 0, 0, 1, -1, 1, 1, -1, -1 };
            int index = random.Next(count);
            dx = count == 4 ? xs4[index] : xs8[index];
            dy = count == 4 ? ys4[index] : ys8[index];
        }

        private static void ValidateGlyphLayout(LyricSource source, int count)
        {
            if (source.GlyphOffsets == null || source.GlyphOffsets.Length != count ||
                source.GlyphVerticalOffsets == null ||
                source.GlyphVerticalOffsets.Length != count)
            {
                throw new ArgumentException(
                    "按源字宽排列时，歌词源必须提供与字符数量一致的字形位置: " +
                    source.Tag);
            }
            for (int i = 0; i < source.GlyphOffsets.Length; i++)
            {
                if (!IsFinite(source.GlyphOffsets[i]))
                    throw new ArgumentException(
                        "按源字宽排列时，字形位置必须是有限数字: " + source.Tag);
                if (!IsFinite(source.GlyphVerticalOffsets[i]))
                    throw new ArgumentException(
                        "按源字宽排列时，字形位置必须是有限数字: " + source.Tag);
            }
        }

        internal static List<string> SplitCharacters(string text)
        {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(text))
                return result;
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsHighSurrogate(text[i]) &&
                    i + 1 < text.Length &&
                    char.IsLowSurrogate(text[i + 1]))
                {
                    result.Add(text.Substring(i, 2));
                    i++;
                }
                else
                {
                    result.Add(text.Substring(i, 1));
                }
            }
            return result;
        }

        private static Directive ParseDirective(string tag, Random random)
        {
            Directive result = new Directive { Amplitude = 1f };
            string rest = tag == null ? string.Empty : tag.Substring(3);
            rest = rest.Replace('\uFF0B', '+');
            rest = Regex.Replace(rest, @"\s*\+\s*", "+").Trim();
            if (rest.Length == 0)
            {
                result.TypeMask = random.Next(1, 8);
                return result;
            }

            string[] tokens = rest.Split(
                new char[] { ' ', '\t', '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length > 2)
                throw new FormatException(
                    "歌词标签格式应为 /tx [动画类型] [幅度]: " + tag);

            string typeText = tokens[0];
            if (IsRandomKeyword(typeText))
            {
                result.TypeMask = random.Next(1, 8);
            }
            else
            {
                ParseTypes(tag, typeText, result);
            }

            if (tokens.Length == 2)
            {
                double amplitude;
                if (!double.TryParse(
                    tokens[1],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out amplitude) ||
                    double.IsNaN(amplitude) ||
                    double.IsInfinity(amplitude) ||
                    amplitude <= 0 ||
                    amplitude > float.MaxValue / 4f)
                {
                    throw new FormatException(
                        "歌词幅度必须是大于 0 的数字: " + tag);
                }
                result.Amplitude = (float)amplitude;
            }
            return result;
        }

        private static bool IsRandomKeyword(string text)
        {
            return string.Equals(text, "random", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "rand", StringComparison.OrdinalIgnoreCase) ||
                text == "随机";
        }

        internal static void ParseTypes(
            string tag,
            string typeText,
            Directive result)
        {
            string[] parts = typeText.Split('+');
            bool four = false;
            bool eight = false;
            int mask = 0;
            foreach (string raw in parts)
            {
                string part = raw.Trim();
                if (part == "1")
                {
                    mask |= TypeMulti;
                }
                else if (part == "1/4")
                {
                    mask |= TypeMulti;
                    four = true;
                }
                else if (part == "1/8")
                {
                    mask |= TypeMulti;
                    eight = true;
                }
                else if (part == "2")
                {
                    mask |= TypeFlash;
                }
                else if (part == "3")
                {
                    mask |= TypeScale;
                }
                else
                {
                    throw new FormatException(
                        "未知的歌词动画类型 \"" + part +
                        "\"。可用类型: 1、1/4、1/8、2、3，可用 + 混搭。标签: " + tag);
                }
            }
            if (mask == 0)
                throw new FormatException("歌词标签缺少动画类型: " + tag);
            if (four && eight)
                throw new FormatException("同一句歌词不能同时限定 1/4 和 1/8: " + tag);
            result.TypeMask = mask;
            result.DirectionMode = four ? 4 : (eight ? 8 : 0);
        }

        private static bool IsFinitePositive(float value)
        {
            return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
