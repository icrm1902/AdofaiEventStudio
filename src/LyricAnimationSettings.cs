using System;
using System.Collections.Generic;

namespace AdofaiEventStudio
{
    internal enum LyricLayoutMode
    {
        // The original layout: every character advances half a grid unit.
        EqualSpacing = 0,
        // Advances measured from the game's own text rendering for the source.
        GlyphWidth = 1
    }

    /// <summary>
    /// User-adjustable lyric animation parameters. The defaults reproduce the
    /// original hard-coded animation exactly.
    /// </summary>
    internal sealed class LyricAnimationSettings
    {
        // Type 1: multi-directional entrance.
        public float MultiAmplitude = 1f;
        public float MultiDuration = 2f;
        public float MultiCharDelay = 30f;
        public float MultiStartDelay = 0f;
        public string MultiEase = "OutCirc";

        // Type 2: flash.
        public float FlashDuration = 1f;
        public float FlashInterval = 15f;
        public float FlashCharDelay = 30f;
        public float FlashStartDelay = 0f;
        public string FlashEase = "Linear";

        // Type 3: scale pop.
        public float ScaleAmplitude = 1f;
        public float ScaleRestoreDelay = 30f;
        public float ScaleCharDelay = 30f;
        public float ScaleStartDelay = 0f;
        public string ScaleEase = "Linear";

        // Whole-sentence exit. The entrance and exit controls are independent.
        // Exit timing starts only after the whole sentence has entered, then
        // waits ExitWaitBeats before running the selected exit animations.
        public float ScaleExitDuration = 1f;
        public float ScaleExitAmplitude = 1f;
        public float ScaleExitCharDelay = 30f;
        public float ScaleExitStartDelay = 0f;
        public string ScaleExitEase = "Linear";

        // Type 1 exit: retrace the entrance direction and fade out. Amplitude
        // is relative to the entrance distance (1 returns to the exact start).
        public float MultiExitAmplitude = 1f;
        public float MultiExitDuration = 2f;
        public float MultiExitCharDelay = 30f;
        public float MultiExitStartDelay = 0f;
        public string MultiExitEase = "InCirc";

        // Type 2 exit: five off/on/off/on/off toggles fitted to the tail of
        // the exit timeline.
        public float FlashExitDuration = 1f;
        public float FlashExitInterval = 15f;
        public float FlashExitCharDelay = 30f;
        public float FlashExitStartDelay = 0f;
        public string FlashExitEase = "Linear";

        public bool ExitEnabled = true;
        public float ExitWaitBeats = 2f;

        // Character arrangement, shared by every /tx sentence.
        public LyricLayoutMode LayoutMode = LyricLayoutMode.EqualSpacing;

        // Image lyrics: a font file name (relative to the level folder) and the
        // output prefix. Images go to "<prefix>-AESlyrics" beside the level.
        public string ImageFontFile = string.Empty;
        public string ImageOutputPrefix = "words";

        internal static readonly string[] EaseNames =
        {
            "Linear", "InSine", "OutSine", "InOutSine", "InQuad", "OutQuad", "InOutQuad",
            "InCubic", "OutCubic", "InOutCubic", "InQuart", "OutQuart", "InOutQuart",
            "InQuint", "OutQuint", "InOutQuint", "InExpo", "OutExpo", "InOutExpo",
            "InCirc", "OutCirc", "InOutCirc", "InElastic", "OutElastic", "InOutElastic",
            "InBack", "OutBack", "InOutBack", "InBounce", "OutBounce", "InOutBounce",
            "Flash", "InFlash", "OutFlash", "InOutFlash"
        };

        private static readonly HashSet<string> AllowedEaseNames =
            new HashSet<string>(EaseNames, StringComparer.Ordinal);

        internal static bool IsValidEase(string value)
        {
            return !string.IsNullOrEmpty(value) && AllowedEaseNames.Contains(value);
        }

        // A return trip uses the opposite easing direction: an entrance that
        // slows down on arrival speeds up when it leaves on the way back.
        internal static string ReverseEase(string value)
        {
            if (string.IsNullOrEmpty(value) || value == "Linear")
                return "Linear";
            if (value.StartsWith("InOut", StringComparison.Ordinal))
                return value;
            if (value.StartsWith("Out", StringComparison.Ordinal))
                return "In" + value.Substring(3);
            if (value.StartsWith("In", StringComparison.Ordinal))
                return "Out" + value.Substring(2);
            return value;
        }

        internal bool TryValidate(out string error)
        {
            error = null;
            if (!IsPositiveAmplitude(MultiAmplitude))
                error = "多向切入的基础幅度必须是大于 0 的有限数字。";
            else if (!IsPositiveFinite(MultiDuration))
                error = "多向切入的进入时长必须是大于 0 的有限数字。";
            else if (!IsNonNegativeFinite(MultiCharDelay))
                error = "多向切入的逐字延迟必须是非负有限数字。";
            else if (!IsNonNegativeFinite(MultiStartDelay))
                error = "多向切入的起始延迟必须是非负有限数字。";
            else if (!IsValidEase(MultiEase))
                error = "多向切入的缓速选项无效。";
            else if (!IsPositiveFinite(FlashDuration))
                error = "闪烁的单次时长必须是大于 0 的有限数字。";
            else if (!IsNonNegativeFinite(FlashInterval))
                error = "闪烁的闪烁间隔必须是非负有限数字。";
            else if (!IsNonNegativeFinite(FlashCharDelay))
                error = "闪烁的逐字延迟必须是非负有限数字。";
            else if (!IsNonNegativeFinite(FlashStartDelay))
                error = "闪烁的起始延迟必须是非负有限数字。";
            else if (!IsValidEase(FlashEase))
                error = "闪烁的缓速选项无效。";
            else if (!IsPositiveAmplitude(ScaleAmplitude))
                error = "缩放的基础幅度必须是大于 0 的有限数字。";
            else if (!IsNonNegativeFinite(ScaleRestoreDelay))
                error = "缩放的恢复延迟必须是非负有限数字。";
            else if (!IsNonNegativeFinite(ScaleCharDelay))
                error = "缩放的逐字延迟必须是非负有限数字。";
            else if (!IsNonNegativeFinite(ScaleStartDelay))
                error = "缩放的起始延迟必须是非负有限数字。";
            else if (!IsValidEase(ScaleEase))
                error = "缩放的缓速选项无效。";
            else if (!IsPositiveAmplitude(MultiExitAmplitude))
                error = "多向返回的基础幅度必须是大于 0 的有限数字。";
            else if (!IsPositiveFinite(MultiExitDuration))
                error = "多向返回的出场时长必须是大于 0 的有限数字。";
            else if (!IsNonNegativeFinite(MultiExitCharDelay))
                error = "多向返回的逐字延迟必须是非负有限数字。";
            else if (!IsNonNegativeFinite(MultiExitStartDelay))
                error = "多向返回的起始延迟必须是非负有限数字。";
            else if (!IsValidEase(MultiExitEase))
                error = "多向返回的缓速选项无效。";
            else if (!IsPositiveFinite(FlashExitDuration))
                error = "闪烁退场的单次时长必须是大于 0 的有限数字。";
            else if (!IsNonNegativeFinite(FlashExitInterval))
                error = "闪烁退场的闪烁间隔必须是非负有限数字。";
            else if (!IsNonNegativeFinite(FlashExitCharDelay))
                error = "闪烁退场的逐字延迟必须是非负有限数字。";
            else if (!IsNonNegativeFinite(FlashExitStartDelay))
                error = "闪烁退场的起始延迟必须是非负有限数字。";
            else if (!IsValidEase(FlashExitEase))
                error = "闪烁退场的缓速选项无效。";
            else if (!IsPositiveFinite(ScaleExitAmplitude) || ScaleExitAmplitude > 1f)
                error = "缩小退场的基础幅度必须大于 0 且不超过 1。";
            else if (!IsPositiveFinite(ScaleExitDuration))
                error = "缩小退场的出场时长必须是大于 0 的有限数字。";
            else if (!IsNonNegativeFinite(ScaleExitCharDelay))
                error = "缩小退场的逐字延迟必须是非负有限数字。";
            else if (!IsNonNegativeFinite(ScaleExitStartDelay))
                error = "缩小退场的起始延迟必须是非负有限数字。";
            else if (!IsValidEase(ScaleExitEase))
                error = "缩小退场的缓速选项无效。";
            else if (!IsNonNegativeFinite(ExitWaitBeats))
                error = "出场等待时长必须是非负有限数字。";
            else if (LayoutMode != LyricLayoutMode.EqualSpacing &&
                LayoutMode != LyricLayoutMode.GlyphWidth)
                error = "歌词排列方式无效。";
            else if (!IsValidPrefix(ImageOutputPrefix))
                error = "图片歌词的输出前缀不能为空，且不能包含路径分隔符或文件名非法字符。";
            return error == null;
        }

        internal static bool IsValidPrefix(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;
            string trimmed = value.Trim();
            if (trimmed == "." || trimmed == ".." || trimmed.EndsWith(".", StringComparison.Ordinal) ||
                trimmed.EndsWith(" ", StringComparison.Ordinal))
                return false;
            char[] invalid = System.IO.Path.GetInvalidFileNameChars();
            foreach (char c in trimmed)
            {
                if (c == '/' || c == '\\' || Array.IndexOf(invalid, c) >= 0)
                    return false;
            }
            return true;
        }

        private static bool IsPositiveAmplitude(float value)
        {
            return IsPositiveFinite(value) && value <= float.MaxValue / 4f;
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsNonNegativeFinite(float value)
        {
            return value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
