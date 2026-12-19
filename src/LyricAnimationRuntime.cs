using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using ADOFAI;
using UnityEngine;
using Random = System.Random;

namespace AdofaiEventStudio
{
    internal sealed class LyricAnimationResult
    {
        public int SentenceCount;
        public int GeneratedDecorations;
        public int GeneratedEvents;
        public int MarkerCount;
    }

    /// <summary>
    /// Bridges the pure lyric plan to the live editor. Call only from the
    /// main thread, inside EditorEventTools.ApplyTransaction.
    /// </summary>
    internal static class LyricAnimationRuntime
    {
        private static MethodInfo _addEventMethod;

        internal static LyricAnimationResult Generate(
            scnEditor editor,
            Random random,
            LyricAnimationSettings settings)
        {
            if (editor == null)
                throw new ArgumentNullException("editor");
            if (random == null)
                throw new ArgumentNullException("random");
            if (settings == null)
                throw new ArgumentNullException("settings");
            if (editor.decorations == null)
                throw new InvalidOperationException("当前编辑器没有装饰列表。");

            List<LevelEvent> originals = new List<LevelEvent>();
            List<LyricSource> sources = new List<LyricSource>();
            foreach (LevelEvent decoration in editor.decorations)
            {
                if (decoration == null ||
                    decoration.eventType != LevelEventType.AddText)
                {
                    continue;
                }
                string tag = ReadString(decoration, "tag", string.Empty);
                if (!LyricAnimation.IsSourceTag(tag))
                    continue;
                originals.Add(decoration);
                sources.Add(ReadSource(
                    editor,
                    decoration,
                    tag,
                    settings.LayoutMode == LyricLayoutMode.GlyphWidth));
            }

            if (sources.Count == 0)
            {
                throw new InvalidOperationException(
                    "没有找到歌词源。请先在装饰事件中添加 AddText，并把 tag 设为 /tx 开头。");
            }

            LyricAnimationPlan plan =
                LyricAnimation.Generate(sources, random, settings);
            List<LevelEvent>[] generated =
                new List<LevelEvent>[originals.Count];
            for (int i = 0; i < generated.Length; i++)
                generated[i] = new List<LevelEvent>();

            LevelEvent marker = null;
            if (plan.Marker != null)
            {
                marker = originals[plan.Marker.SourceIndex].Copy();
                SetField(marker, "tag", plan.Marker.Tag);
                SetField(marker, "decText", plan.Marker.Text);
                SetField(marker, "visible", plan.Marker.Visible);
                SetField(marker, "opacity", plan.Marker.Opacity);
                SetField(
                    marker,
                    "pivotOffset",
                    new Vector2(plan.Marker.PivotX, plan.Marker.PivotY));
            }

            foreach (LyricDecorationPlan item in plan.Decorations)
            {
                LevelEvent original = originals[item.SourceIndex];
                LevelEvent decoration = item.CharacterIndex == 1
                    ? original
                    : original.Copy();
                decoration.floor = sources[item.SourceIndex].Floor;
                SetField(decoration, "tag", item.Tag);
                SetField(decoration, "decText", item.Text);
                // Characters rest hidden; their animation events reveal them.
                SetField(decoration, "visible", false);
                SetField(
                    decoration,
                    "pivotOffset",
                    new Vector2(item.PivotX, item.PivotY));
                generated[item.SourceIndex].Add(decoration);
            }
            if (marker != null)
                generated[plan.Marker.SourceIndex].Insert(0, marker);

            // Keep every character immediately after its own source and keep
            // unrelated events and decorations in their original order.
            List<LevelEvent> rebuilt = new List<LevelEvent>();
            foreach (LevelEvent existing in editor.decorations)
            {
                int sourceIndex = -1;
                for (int i = 0; i < originals.Count; i++)
                {
                    if (ReferenceEquals(existing, originals[i]))
                    {
                        sourceIndex = i;
                        break;
                    }
                }

                if (sourceIndex < 0)
                {
                    rebuilt.Add(existing);
                }
                else
                {
                    rebuilt.AddRange(generated[sourceIndex]);
                }
            }
            editor.decorations.Clear();
            foreach (LevelEvent decoration in rebuilt)
                editor.decorations.Add(decoration);

            foreach (LyricMovePlan item in plan.Events)
            {
                LevelEvent move = CreateEditorEvent(
                    editor,
                    item.Floor,
                    LevelEventType.MoveDecorations);
                SetField(move, "tag", item.Tag);
                SetField(move, "duration", item.Duration);
                SetField(move, "angleOffset", item.AngleOffset);
                SetField(move, "ease", item.Ease);
                if (item.Visible.HasValue)
                    SetField(move, "visible", item.Visible.Value);
                if (item.Opacity.HasValue)
                    SetField(move, "opacity", item.Opacity.Value);
                if (item.HasPivot)
                {
                    SetField(
                        move,
                        "pivotOffset",
                        new Vector2(item.PivotX, item.PivotY));
                }
                if (item.HasScale)
                {
                    SetField(
                        move,
                        "scale",
                        new Vector2(item.ScaleX, item.ScaleY));
                }
            }

            return new LyricAnimationResult
            {
                SentenceCount = plan.SentenceCount,
                GeneratedDecorations = plan.Decorations.Count,
                GeneratedEvents = plan.Events.Count,
                MarkerCount = plan.Marker == null ? 0 : 1
            };
        }

        /// <summary>
        /// Generates image-based lyric animations from editor comment notes.
        /// Writes PNGs next to the saved level and adds native AddDecoration
        /// objects plus MoveDecorations actions using the same animation rules
        /// as the text-based generator.
        /// </summary>
        internal static LyricAnimationResult GenerateImages(
            scnEditor editor,
            Random random,
            LyricAnimationSettings settings)
        {
            if (editor == null)
                throw new ArgumentNullException("editor");
            if (random == null)
                throw new ArgumentNullException("random");
            if (settings == null)
                throw new ArgumentNullException("settings");
            string settingsError;
            if (!settings.TryValidate(out settingsError))
                throw new ArgumentException(settingsError);
            string levelPath = scnGame.instance == null ? null : scnGame.instance.levelPath;
            if (string.IsNullOrEmpty(levelPath))
                levelPath = ADOBase.levelPath;
            if (string.IsNullOrWhiteSpace(levelPath))
                throw new InvalidOperationException("请先保存关卡，再生成图片歌词动画。");
            string levelDirectory = Path.GetDirectoryName(Path.GetFullPath(levelPath));
            if (string.IsNullOrEmpty(levelDirectory))
                throw new InvalidOperationException("无法确定当前关卡所在文件夹。");
            string fontName = (settings.ImageFontFile ?? string.Empty).Trim();
            if (fontName.Length == 0)
                throw new InvalidOperationException("请先在“图片歌词动画”菜单中选择字体文件（TTF / OTF / TTC）。");
            string fontPath = Path.IsPathRooted(fontName)
                ? fontName
                : Path.Combine(levelDirectory, fontName);
            if (!File.Exists(fontPath))
                throw new FileNotFoundException("找不到字体文件：" + fontPath + "。请重新选择字体文件。", fontPath);
            string extension = Path.GetExtension(fontPath);
            if (!string.Equals(extension, ".ttf", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(extension, ".otf", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(extension, ".ttc", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("字体文件必须是 .ttf、.otf 或 .ttc。");

            List<LyricImageComment> comments = new List<LyricImageComment>();
            if (editor.events != null)
            {
                foreach (LevelEvent ev in editor.events)
                {
                    if (ev == null || ev.eventType != LevelEventType.EditorComment)
                        continue;
                    comments.Add(new LyricImageComment
                    {
                        Floor = ev.floor,
                        Comment = ReadString(ev, "comment", string.Empty)
                    });
                }
            }
            List<LyricImageLine> lines = LyricImageAnimation.ParseComments(comments, random);
            if (lines.Count == 0)
                throw new InvalidOperationException(
                    "没有找到图片歌词附录。请在编辑器附注中另起一行写入 /tx [歌词内容] [动画类型] [幅度]。");

            string prefix = settings.ImageOutputPrefix.Trim();
            string folderName = LyricImageAnimation.FolderName(prefix);
            string outputDirectory = Path.Combine(levelDirectory, folderName);
            Directory.CreateDirectory(outputDirectory);

            List<LyricImageSentence> sentences = new List<LyricImageSentence>();
            Dictionary<int, int> nextIndexByFloor = new Dictionary<int, int>();
            using (LyricImageRenderer renderer = new LyricImageRenderer(fontPath))
            {
                foreach (LyricImageLine line in lines)
                {
                    int nextIndex;
                    if (!nextIndexByFloor.TryGetValue(line.Floor, out nextIndex))
                        nextIndex = 1;
                    List<LyricImageGlyph> glyphs = renderer.Render(
                        line.Text, outputDirectory, prefix, line.Floor, ref nextIndex);
                    nextIndexByFloor[line.Floor] = nextIndex;
                    if (glyphs.Count == 0)
                        continue;
                    sentences.Add(new LyricImageSentence
                    {
                        Floor = line.Floor,
                        Bpm = GetEffectiveBpm(editor, line.Floor),
                        TypeMask = line.TypeMask,
                        DirectionMode = line.DirectionMode,
                        Amplitude = line.Amplitude
                    });
                    sentences[sentences.Count - 1].Glyphs.AddRange(glyphs);
                }
            }
            if (sentences.Count == 0)
                throw new InvalidOperationException("图片歌词附录中没有可渲染的字符。");

            LyricAnimationPlan plan = LyricAnimation.GenerateImages(sentences, random, settings);
            foreach (LyricDecorationPlan item in plan.Decorations)
            {
                // Build the complete event before handing it to the native
                // editor, so the decoration is instantiated with its final PNG,
                // tag, size and anchor.
                LevelEvent decoration = new LevelEvent(
                    sentences[item.SourceIndex].Floor, LevelEventType.AddDecoration);
                SetField(decoration, "tag", item.Tag);
                SetField(decoration, "decorationImage", folderName + "/" + item.ImageFile);
                SetField(decoration, "relativeTo", DecPlacementType.Tile);
                SetField(decoration, "position", Vector2.zero);
                SetField(decoration, "scale", new Vector2(25f, 25f));
                SetField(decoration, "pivotOffset", new Vector2(item.PivotX, item.PivotY));
                SetField(decoration, "visible", false);
                SetField(decoration, "color", "ffffff");
                editor.AddDecoration(decoration);
            }

            foreach (LyricMovePlan item in plan.Events)
            {
                LevelEvent move = CreateEditorEvent(editor, item.Floor, LevelEventType.MoveDecorations);
                SetField(move, "tag", item.Tag);
                SetField(move, "duration", item.Duration);
                SetField(move, "angleOffset", item.AngleOffset);
                SetField(move, "ease", item.Ease);
                if (item.Visible.HasValue)
                    SetField(move, "visible", item.Visible.Value);
                if (item.Opacity.HasValue)
                    SetField(move, "opacity", item.Opacity.Value);
                if (item.HasPivot)
                    SetField(move, "pivotOffset", new Vector2(item.PivotX, item.PivotY));
                if (item.HasScale)
                    SetField(move, "scale", new Vector2(item.ScaleX, item.ScaleY));
            }

            return new LyricAnimationResult
            {
                SentenceCount = sentences.Count,
                GeneratedDecorations = plan.Decorations.Count,
                GeneratedEvents = plan.Events.Count,
                MarkerCount = 0
            };
        }

        private static LyricSource ReadSource(
            scnEditor editor,
            LevelEvent decoration,
            string tag,
            bool measureGlyphs)
        {
            Vector2 pivot = ReadVector(decoration, "pivotOffset", 0f, 0f);
            Vector2 scale = ReadVector(decoration, "scale", 100f, 100f);
            string text = ReadString(decoration, "decText", string.Empty);
            LyricSource source = new LyricSource
            {
                Floor = decoration.floor,
                Tag = tag,
                // AddText stores its content under the native property name
                // "decText". That is also the key used by .adofai files;
                // "text" is not a LevelEvent data key and would read empty.
                Text = text,
                PivotX = pivot.x,
                PivotY = pivot.y,
                ScaleX = scale.x,
                ScaleY = scale.y,
                Bpm = GetEffectiveBpm(editor, decoration.floor)
            };
            if (measureGlyphs)
            {
                LyricGlyphMetrics.Layout layout = LyricGlyphMetrics.Measure(decoration, text);
                source.GlyphOffsets = layout.X;
                source.GlyphVerticalOffsets = layout.Y;
            }
            return source;
        }

        private static float GetEffectiveBpm(scnEditor editor, int floor)
        {
            float bpm = Convert.ToSingle(
                editor.levelData.bpm,
                CultureInfo.InvariantCulture);
            if (editor.events == null)
                return bpm;

            List<LevelEvent> speedEvents = editor.events
                .Where(x => x != null &&
                    x.eventType == LevelEventType.SetSpeed &&
                    x.floor <= floor)
                .OrderBy(x => x.floor)
                .ToList();
            foreach (LevelEvent speed in speedEvents)
            {
                object bpmValue;
                if (speed.GetData().TryGetValue("bpm", out bpmValue) &&
                    bpmValue != null)
                {
                    float absolute;
                    if (TryConvertFloat(bpmValue, out absolute) && absolute > 0f)
                        bpm = absolute;
                }
                object multiplierValue;
                if (speed.GetData().TryGetValue("multiplier", out multiplierValue) &&
                    multiplierValue != null)
                {
                    float multiplier;
                    if (TryConvertFloat(multiplierValue, out multiplier) &&
                        multiplier > 0f)
                    {
                        bpm *= multiplier;
                    }
                }
            }
            return bpm;
        }

        private static LevelEvent CreateEditorEvent(
            scnEditor editor,
            int floor,
            LevelEventType eventType)
        {
            if (_addEventMethod == null)
            {
                _addEventMethod = typeof(scnEditor).GetMethod(
                    "AddEvent",
                    BindingFlags.Instance | BindingFlags.NonPublic);
            }
            if (_addEventMethod == null)
                throw new MissingMethodException("找不到 scnEditor.AddEvent。");
            _addEventMethod.Invoke(
                editor,
                new object[] { floor, eventType });
            return editor.events[editor.events.Count - 1];
        }

        private static void SetField(
            LevelEvent levelEvent,
            string key,
            object value)
        {
            // The indexer only writes the value. ADOFAI keeps a separate
            // disabled map, and a default-off property is omitted when the
            // level is encoded unless that map is switched on as well.
            // Deliberately never touch any field not named by the plan.
            levelEvent[key] = value;
            if (levelEvent.disabled != null &&
                levelEvent.disabled.ContainsKey(key))
            {
                levelEvent.disabled[key] = false;
            }
        }

        private static string ReadString(
            LevelEvent levelEvent,
            string key,
            string fallback)
        {
            object value;
            if (!levelEvent.GetData().TryGetValue(key, out value) ||
                value == null)
            {
                return fallback;
            }
            string text = value as string;
            return text ?? Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static Vector2 ReadVector(
            LevelEvent levelEvent,
            string key,
            float fallbackX,
            float fallbackY)
        {
            object value;
            if (!levelEvent.GetData().TryGetValue(key, out value) ||
                value == null)
            {
                return new Vector2(fallbackX, fallbackY);
            }
            if (value is Vector2)
                return (Vector2)value;

            System.Collections.IList list = value as System.Collections.IList;
            if (list != null && list.Count == 2)
            {
                float x;
                float y;
                if (TryConvertFloat(list[0], out x) &&
                    TryConvertFloat(list[1], out y))
                {
                    return new Vector2(x, y);
                }
            }

            string text = Convert.ToString(
                value,
                CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(text))
            {
                string[] parts = text
                    .Trim()
                    .Trim('[', ']', '(', ')')
                    .Split(',');
                if (parts.Length == 2)
                {
                    float x;
                    float y;
                    if (float.TryParse(
                        parts[0].Trim(),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out x) &&
                        float.TryParse(
                        parts[1].Trim(),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out y))
                    {
                        return new Vector2(x, y);
                    }
                }
            }
            return new Vector2(fallbackX, fallbackY);
        }

        private static bool TryConvertFloat(object value, out float result)
        {
            result = 0f;
            if (value == null)
                return false;
            try
            {
                result = Convert.ToSingle(value, CultureInfo.InvariantCulture);
                return !float.IsNaN(result) && !float.IsInfinity(result);
            }
            catch (FormatException)
            {
                return false;
            }
            catch (InvalidCastException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }
        }
    }
}
