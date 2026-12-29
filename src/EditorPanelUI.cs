using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ADOFAI;
using ADOFAI.LevelEditor.Controls;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace AdofaiEventStudio
{
    internal enum PanelMode
    {
        Root,
        GenerateEventMenu,
        GenerateForm,
        DecorationMenu,
        DecorationForm,
        PropagateForm,
        AdjustMenu,
        MoveEventMenu,
        MoveForm,
        ParamEventMenu,
        ParamKeyMenu,
        ParamForm,
        DecorationAdjustMenu,
        DecorationAdjustForm,
        DeleteEventMenu,
        DeleteForm,
        LyricAnimationForm,
        LyricAnimationMultiForm,
        LyricAnimationFlashForm,
        LyricAnimationScaleForm,
        LyricEntranceMenuForm,
        LyricExitMenuForm,
        LyricMultiExitForm,
        LyricFlashExitForm,
        LyricScaleExitForm,
        LyricAnimationLayoutForm,
        LyricImageForm,
        TrackGeneratorForm
    }

    internal sealed class InputRow
    {
        public string Key;
        public TMP_InputField Input;
        public PropertyType PropertyType;
        // For advanced-filter fields the key is not part of the event's
        // static propertiesInfo; remember its reflected CLR type instead.
        public Type FilterFieldType;
        private Func<string> _getText;

        internal InputRow(string key, TMP_InputField input, PropertyType propertyType)
            : this(
                key,
                input,
                propertyType,
                delegate
                {
                    return input == null ? string.Empty : input.text;
                })
        {
        }

        internal InputRow(
            string key,
            TMP_InputField input,
            PropertyType propertyType,
            Func<string> getText)
        {
            Key = key;
            Input = input;
            PropertyType = propertyType;
            _getText = getText;
        }

        public string GetText()
        {
            if (_getText == null)
                return string.Empty;
            return _getText() ?? string.Empty;
        }
    }

    internal static class EditorPanelUI
    {
        private static readonly LevelEventType[] EventTypes = new LevelEventType[]
        {
            LevelEventType.MoveDecorations,
            LevelEventType.SetFilter,
            LevelEventType.MoveCamera,
            LevelEventType.SetFilterAdvanced,
            LevelEventType.MoveTrack,
            LevelEventType.RecolorTrack,
            LevelEventType.SetObject,
            LevelEventType.SetText,
            LevelEventType.EmitParticle,
            LevelEventType.SetParticle,
            LevelEventType.Flash,
            LevelEventType.ScaleRadius,
            LevelEventType.ScalePlanets,
            LevelEventType.PositionTrack,
            LevelEventType.ScreenScroll,
            LevelEventType.ScreenTile,
            LevelEventType.ShakeScreen,
            LevelEventType.Hold,
            LevelEventType.SetSpeed
        };

        private static readonly LevelEventType[] DecorationTypes = new LevelEventType[]
        {
            LevelEventType.AddDecoration,
            LevelEventType.AddText,
            LevelEventType.AddObject,
            LevelEventType.AddParticle
        };

        private static PropertiesPanel _panel;
        private static scnEditor _editor;
        private static System.Reflection.MethodInfo _addEventMethod;
        private static PanelMode _mode = PanelMode.Root;
        private static LevelEventType _selectedEventType;
        private static string _selectedParameter;
        private static string _formKey = "root";
        private static List<InputRow> _rows = new List<InputRow>();
        private static Dictionary<string, string> _saved = new Dictionary<string, string>();
        private const string LyricRootFormKey = "lyric-animation";
        private const string LyricMultiFormKey = "lyric-multi";
        private const string LyricFlashFormKey = "lyric-flash";
        private const string LyricScaleFormKey = "lyric-scale";
        private const string LyricEntranceMenuFormKey = "lyric-entrance";
        private const string LyricExitMenuFormKey = "lyric-exit";
        private const string LyricMultiExitFormKey = "lyric-multi-exit";
        private const string LyricFlashExitFormKey = "lyric-flash-exit";
        private const string LyricScaleExitFormKey = "lyric-scale-exit";
        private const string LyricLayoutFormKey = "lyric-layout";
        private const string LyricImageFormKey = "lyric-image";
        private static bool _lyricInputsInitialized;

        public static void Show(PropertiesPanel panel, scnEditor editor)
        {
            _panel = panel;
            _editor = editor;
            _mode = PanelMode.Root;
            Rebuild();
        }

        private static void Rebuild()
        {
            CaptureInputs();
            _rows.Clear();
            ClearContent();

            switch (_mode)
            {
                case PanelMode.Root:
                    BuildRoot();
                    break;
                case PanelMode.GenerateEventMenu:
                    BuildGenerateEventMenu();
                    break;
                case PanelMode.GenerateForm:
                    BuildGenerateForm();
                    break;
                case PanelMode.DecorationMenu:
                    BuildDecorationMenu();
                    break;
                case PanelMode.DecorationForm:
                    BuildDecorationForm();
                    break;
                case PanelMode.PropagateForm:
                    BuildPropagateForm();
                    break;
                case PanelMode.AdjustMenu:
                    BuildAdjustMenu();
                    break;
                case PanelMode.MoveEventMenu:
                    BuildMoveEventMenu();
                    break;
                case PanelMode.MoveForm:
                    BuildMoveForm();
                    break;
                case PanelMode.ParamEventMenu:
                    BuildParamEventMenu();
                    break;
                case PanelMode.ParamKeyMenu:
                    BuildParamKeyMenu();
                    break;
                case PanelMode.ParamForm:
                    BuildParamForm();
                    break;
                case PanelMode.DecorationAdjustMenu:
                    BuildDecorationAdjustMenu();
                    break;
                case PanelMode.DecorationAdjustForm:
                    BuildDecorationAdjustForm();
                    break;
                case PanelMode.DeleteEventMenu:
                    BuildDeleteEventMenu();
                    break;
                case PanelMode.DeleteForm:
                    BuildDeleteForm();
                    break;
                case PanelMode.LyricAnimationForm:
                    BuildLyricAnimationForm();
                    break;
                case PanelMode.LyricAnimationMultiForm:
                    BuildLyricMultiForm();
                    break;
                case PanelMode.LyricAnimationFlashForm:
                    BuildLyricFlashForm();
                    break;
                case PanelMode.LyricAnimationScaleForm:
                    BuildLyricScaleForm();
                    break;
                case PanelMode.LyricEntranceMenuForm:
                    BuildLyricEntranceMenuForm();
                    break;
                case PanelMode.LyricExitMenuForm:
                    BuildLyricExitMenuForm();
                    break;
                case PanelMode.LyricMultiExitForm:
                    BuildLyricMultiExitForm();
                    break;
                case PanelMode.LyricFlashExitForm:
                    BuildLyricFlashExitForm();
                    break;
                case PanelMode.LyricScaleExitForm:
                    BuildLyricScaleExitForm();
                    break;
                case PanelMode.LyricAnimationLayoutForm:
                    BuildLyricLayoutForm();
                    break;
                case PanelMode.LyricImageForm:
                    BuildLyricImageForm();
                    break;
                case PanelMode.TrackGeneratorForm:
                    BuildTrackGeneratorForm();
                    break;
            }
        }

        private static void BuildRoot()
        {
            _formKey = "root";
            AddHeader(L("ADOFAI 事件工坊", "ADOFAI Event Studio"));
            AddButton(L("批量生成", "Batch Generate"), delegate { Goto(PanelMode.GenerateEventMenu); });
            AddButton(L("批量装饰", "Batch Decorate"), delegate { Goto(PanelMode.DecorationMenu); });
            AddButton(L("推广", "Propagate"), delegate { Goto(PanelMode.PropagateForm); });
            AddButton(L("批量调整", "Batch Adjust"), delegate { Goto(PanelMode.AdjustMenu); });
            AddButton(L("批量删除", "Batch Delete"), delegate { Goto(PanelMode.DeleteEventMenu); });
            AddButton(L("轨道生成器", "Track Generator"), delegate { Goto(PanelMode.TrackGeneratorForm); });
            AddButton(L("歌词动画", "Lyric Animation"), delegate { Goto(PanelMode.LyricAnimationForm); });
            AddButton(L("图片歌词动画", "Image Lyric Animation"), delegate { Goto(PanelMode.LyricImageForm); });
            AddButton(L("投影工具", "Rotation Projector"), OpenProjectorTool);
            AddButton(L("函数曲线工坊", "Function Curve Studio"), OpenCurveStudioTool);
            AddNote(L(
                "按菜单顺序选择事件类型和参数，底部按钮执行最终操作。",
                "Follow the menus to select an event type and parameters, then run the final action."));
        }

        private static void OpenProjectorTool()
        {
            OpenEmbeddedTool(
                "AdofaiEventStudio.CubeRotationProjector.html",
                "CubeRotationProjector.html",
                "投影工具",
                "已在浏览器中打开投影工具。可用工具内的「打开 .adofai」载入当前关卡文件，导出后回到游戏重新打开关卡。",
                "Opened the Rotation Projector in your browser. Use its Open .adofai button for the current chart, then reopen the exported chart in the game.");
        }

        private static void OpenCurveStudioTool()
        {
            OpenEmbeddedTool(
                "AdofaiEventStudio.FunctionCurveStudio.html",
                "FunctionCurveStudio.html",
                "函数曲线工坊",
                "已在浏览器中打开函数曲线工坊。可导入 .adofai，使用参数方程、贝塞尔路径和自定义缓动，导出后回到游戏重新打开关卡。",
                "Opened the Function Curve Studio in your browser. Import a chart, use parametric, Bezier path or custom easing tools, then reopen the exported chart in the game.");
        }

        private static void OpenEmbeddedTool(
            string resourceName,
            string fileName,
            string displayName,
            string chineseStatus,
            string englishStatus)
        {
            try
            {
                string folder = System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(), "AdofaiEventStudio");
                System.IO.Directory.CreateDirectory(folder);
                string file = System.IO.Path.Combine(folder, fileName);
                using (System.IO.Stream resource =
                    typeof(EditorPanelUI).Assembly.GetManifestResourceStream(resourceName))
                {
                    if (resource == null)
                        throw new InvalidOperationException("模组内缺少工具页面: " + resourceName);
                    using (System.IO.FileStream output = new System.IO.FileStream(
                        file,
                        System.IO.FileMode.Create,
                        System.IO.FileAccess.Write,
                        System.IO.FileShare.Read))
                    {
                        resource.CopyTo(output);
                    }
                }
                System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo(file)
                    {
                        UseShellExecute = true
                    });
                EditorIntegration.ReportStatus(L(chineseStatus, englishStatus));
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus("无法打开" + displayName + ": " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
        }

        private static void BuildTrackGeneratorForm()
        {
            _formKey = "track-generator";
            int lastFloor = 0;
            if (_editor != null && _editor.levelData != null &&
                _editor.levelData.angleData != null &&
                _editor.levelData.angleData.Count > 0)
            {
                lastFloor = _editor.levelData.angleData.Count - 1;
            }
            AddBackButton(PanelMode.Root, L("返回", "Back"));
            AddHeader(L("轨道生成器", "Track Generator"));
            AddNote(L(
                "按角度表达式逐节生成新轨道，插入到指定楼层之后。角度单位为度；i 从 0 开始，n 为生成节数。",
                "Generates angle-form tiles from an expression and inserts them after a floor. Angles are in degrees; i starts at 0 and n is the tile count."));
            AddNote(L(
                "例：i*15 每节转 15°；90*floor(i/2) 每两节转 90°；30*sin(i) 波浪轨道。角度超出 0～360 时按 360 取模。",
                "Examples: i*15 turns 15 degrees per tile; 90*floor(i/2) turns every two tiles; 30*sin(i) gives a wave. Values outside 0-360 wrap modulo 360."));
            AddInputRow(
                "trackAfterFloor",
                L("插入位置（在楼层 N 之后）", "Insert after floor N"),
                Saved("trackAfterFloor", lastFloor.ToString(CultureInfo.InvariantCulture)),
                PropertyType.Int);
            AddInputRow(
                "trackCount",
                L("生成节数", "Tile count"),
                Saved("trackCount", "8"),
                PropertyType.Int);
            AddInputRow(
                "trackAngle",
                L("角度表达式（度）", "Angle expression (degrees)"),
                Saved("trackAngle", "i*15"),
                PropertyType.String);
            AddNote(L(
                "新轨道从楼层 N+1 开始；原来位于 N 之后的事件和装饰会自动后移，位于 N 的事件保持附着在原楼层。新轨道本身不附带事件，可继续用批量生成制作 MoveTrack、PositionTrack 等轨道事件。操作可使用游戏原生撤销恢复。",
                "New tiles start at floor N+1. Existing events/decorations strictly after N shift with the old tiles; events on N stay anchored. New tiles carry no events; use Batch Generate for MoveTrack, PositionTrack, etc. The insertion can be undone natively."));
            AddButton(L("生成轨道", "Generate Track"), ExecuteTrackGeneration);
        }

        private static void ExecuteTrackGeneration()
        {
            CaptureInputs();
            try
            {
                if (_editor == null || _editor.levelData == null)
                    throw new InvalidOperationException("当前不在关卡编辑器中。");
                string positionExpression = GetString("trackAfterFloor", "0").Trim();
                string countExpression = GetString("trackCount", "8").Trim();
                string angleExpression = GetString("trackAngle", "0").Trim();
                int afterFloor = NumericExpression.EvaluateFloor(positionExpression, 0, 1);
                int count = NumericExpression.EvaluateFloor(countExpression, 0, 1);
                float[] angles = TrackGenerator.BuildAngles(angleExpression, count);

                int shiftedEvents = 0;
                int shiftedDecorations = 0;
                EditorEventTools.ApplyTransaction(_editor, delegate
                {
                    List<float> angleData = _editor.levelData.angleData;
                    TrackGenerator.InsertAngles(angleData, afterFloor, angles);
                    shiftedEvents = TrackGenerator.ShiftFloorsAfter(
                        _editor.events,
                        afterFloor,
                        count,
                        item => item.floor,
                        delegate(LevelEvent item, int floor) { item.floor = floor; });
                    shiftedDecorations = TrackGenerator.ShiftFloorsAfter(
                        _editor.decorations,
                        afterFloor,
                        count,
                        item => item.floor,
                        delegate(LevelEvent item, int floor) { item.floor = floor; });
                    // Rebuild floors, holds and decorations from the modified
                    // angle list. Native InsertFloatFloor does the same, but
                    // once per tile; batch it to avoid N full rebuilds.
                    _editor.RemakePath();
                    EditorIntegration.ReportDiagnostic(
                        "轨道生成 位置=" + afterFloor + " 数量=" + count +
                        " 角度表达式=" + angleExpression +
                        " 迁移事件=" + shiftedEvents + " 迁移装饰=" + shiftedDecorations);
                    return count;
                });
                EditorIntegration.ReportStatus(
                    "轨道生成完成：在楼层 " + afterFloor + " 后插入 " + count +
                    " 节；后移 " + shiftedEvents + " 个事件、" + shiftedDecorations +
                    " 个装饰（可用原生撤销恢复）。");
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus("轨道生成失败: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
        }

        private static void BuildLyricAnimationForm()
        {
            InitializeLyricInputs();
            _formKey = LyricRootFormKey;
            AddBackButton(PanelMode.Root, L("返回", "Back"));
            AddHeader(L("歌词动画", "Lyric Animation"));
            AddNote(L(
                "标签 /tx：1 多向、2 闪烁、3 缩放，可 + 混搭，末尾写幅度倍率。入场、出场分别调整，所有时长与等待均随 BPM 变化。",
                "Tags /tx: 1 multi, 2 flash, 3 scale; mix with + and append amplitude. Entrance and exit are configured separately; durations and wait scale with BPM."));
            AddButton(LyricAnimationEnabledLabel(), ToggleLyricAnimationEnabled);
            AddInputRow(
                "exitWaitBeats",
                L("出场前等待（拍）", "Wait before exit (beats)"),
                StoredLyricValue(LyricRootFormKey, "exitWaitBeats", "2"),
                PropertyType.Float);
            AddButton(L("入场动画设置 ›", "Entrance Animation Settings ›"), delegate
            {
                Goto(PanelMode.LyricEntranceMenuForm);
            });
            AddButton(L("出场动画设置 ›", "Exit Animation Settings ›"), delegate
            {
                Goto(PanelMode.LyricExitMenuForm);
            });
            AddButton(LyricLayoutButtonLabel(), delegate { Goto(PanelMode.LyricAnimationLayoutForm); });
            AddButton(L("恢复全部默认", "Restore All Defaults"), delegate { ResetLyricSettings(null); });
            AddButton(L("生成歌词动画", "Generate Lyric Animation"), ExecuteLyricAnimation);
        }

        private static void BuildLyricImageForm()
        {
            InitializeLyricInputs();
            _formKey = LyricImageFormKey;
            AddButton(L("返回", "Back"), SaveImageInputsAndReturnToRoot);
            AddHeader(L("图片歌词动画", "Image Lyric Animation"));
            AddNote(L(
                "附注另起一行：/tx [歌词内容] [类型] [幅度]",
                "One note line: /tx [lyrics] [type] [amplitude]"));
            AddNote(L(
                "类型：1/1/4/1/8 多向，2 闪烁，3 缩放，可 + 混搭",
                "Types: 1/1/4/1/8 multi, 2 flash, 3 scale; join with +"));
            AddNote(L(
                "先保存关卡并选择字体，字体副本存入关卡目录。",
                "Save the level first; the chosen font is copied beside it."));
            AddNote(L(
                "输出到关卡目录的 [前缀]-AESlyrics 文件夹。",
                "PNGs go to [prefix]-AESlyrics beside the level."));
            AddNote(L(
                "400×400 PNG，透明底白字，装饰 tag 与文件同名。",
                "400×400 transparent PNG with white glyphs; tag = filename."));
            AddNote(L(
                "单字命名 [前缀]-floor[楼层]-[序号]，同层序号从 1 递增。",
                "[prefix]-floor[floor]-[index]; indices restart at 1 per floor."));
            AddNote(L(
                "同句图片直接叠在同一位置，不按字宽改动轴心偏移。",
                "Glyphs share one position; no per-glyph pivot or text-advance offsets."));
            AddFontInputRow(
                "imageFontFile",
                L("字体文件（TTF / OTF / TTC）", "Font file (TTF / OTF / TTC)"),
                Saved("imageFontFile", string.Empty));
            AddInputRow(
                "imageOutputPrefix",
                L("输出文件夹前缀", "Output folder prefix"),
                Saved("imageOutputPrefix", "words"),
                PropertyType.String);
            AddButton(LyricAnimationEnabledLabel(), ToggleLyricAnimationEnabled);
            AddInputRow(
                "exitWaitBeats",
                L("出场前等待（拍）", "Wait before exit (beats)"),
                Saved("exitWaitBeats", "2"),
                PropertyType.Float);
            AddButton(L("恢复图片歌词默认", "Restore Image Lyric Defaults"), delegate
            {
                ResetLyricSettings(LyricImageFormKey);
            });
            AddButton(L("生成图片歌词动画", "Generate Image Lyric Animation"), ExecuteLyricImageAnimation);
        }

        private static void SaveImageInputsAndReturnToRoot()
        {
            CaptureInputs();
            try
            {
                Main.SaveLyricSettings(ReadLyricSettings());
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus(
                    "图片歌词设置未保存: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
            Goto(PanelMode.Root);
        }

        private static void ExecuteLyricImageAnimation()
        {
            try
            {
                if (_editor == null)
                    throw new InvalidOperationException("当前不在关卡编辑器中。");
                CaptureInputs();
                LyricAnimationSettings settings = ReadLyricSettings();
                Main.SaveLyricSettings(settings);
                int seed = Guid.NewGuid().GetHashCode() & 0x7fffffff;
                LyricAnimationResult result = null;
                EditorEventTools.ApplyTransaction(
                    _editor,
                    delegate
                    {
                        result = LyricAnimationRuntime.GenerateImages(
                            _editor,
                            new System.Random(seed),
                            settings);
                        return result.GeneratedEvents;
                    });
                EditorIntegration.ReportStatus(
                    "图片歌词动画完成：" +
                    result.SentenceCount.ToString(CultureInfo.InvariantCulture) +
                    " 句，" +
                    result.GeneratedDecorations.ToString(CultureInfo.InvariantCulture) +
                    " 张图片装饰，" +
                    result.GeneratedEvents.ToString(CultureInfo.InvariantCulture) +
                    " 个 MoveDecorations 事件。输出文件夹：" +
                    LyricImageAnimation.FolderName(settings.ImageOutputPrefix) + "。");
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus("图片歌词动画失败: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
        }

        private static void ExecuteLyricAnimation()
        {
            try
            {
                if (_editor == null)
                    throw new InvalidOperationException("当前不在关卡编辑器中。");
                LyricAnimationSettings settings = ReadLyricSettings();
                Main.SaveLyricSettings(settings);
                int seed = Guid.NewGuid().GetHashCode() & 0x7fffffff;
                LyricAnimationResult result = null;
                EditorEventTools.ApplyTransaction(
                    _editor,
                    delegate
                    {
                        result = LyricAnimationRuntime.Generate(
                            _editor,
                            new System.Random(seed),
                            settings);
                        return result.GeneratedEvents;
                    });
                EditorIntegration.ReportStatus(
                    "歌词动画完成：" +
                    result.SentenceCount.ToString(CultureInfo.InvariantCulture) +
                    " 句，" +
                    result.GeneratedDecorations.ToString(CultureInfo.InvariantCulture) +
                    " 个隐藏逐字装饰，" +
                    result.MarkerCount.ToString(CultureInfo.InvariantCulture) +
                    " 个定位标记，" +
                    result.GeneratedEvents.ToString(CultureInfo.InvariantCulture) +
                    " 个 MoveDecorations 事件。");
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus("歌词动画失败: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
        }

        private static void BuildLyricEntranceMenuForm()
        {
            InitializeLyricInputs();
            _formKey = LyricEntranceMenuFormKey;
            AddButton(L("返回歌词动画", "Back to Lyric Animation"), BackToLyricRoot);
            AddHeader(L("歌词动画：入场设置", "Lyric Animation: Entrance Settings"));
            AddNote(L(
                "分别调整多向切入、闪烁、缩放入场的细节；出场动画在返回后的“出场动画设置”中独立调整。",
                "Tune multi entrance, flash and scale-pop independently. Exit animations have their own settings menu."));
            AddButton(LyricMultiButtonLabel(), delegate { Goto(PanelMode.LyricAnimationMultiForm); });
            AddButton(LyricFlashButtonLabel(), delegate { Goto(PanelMode.LyricAnimationFlashForm); });
            AddButton(LyricScaleButtonLabel(), delegate { Goto(PanelMode.LyricAnimationScaleForm); });
        }

        private static void BuildLyricExitMenuForm()
        {
            InitializeLyricInputs();
            _formKey = LyricExitMenuFormKey;
            AddButton(L("返回歌词动画", "Back to Lyric Animation"), BackToLyricRoot);
            AddHeader(L("歌词动画：出场设置", "Lyric Animation: Exit Settings"));
            AddNote(L(
                "整句入场完成后等待根菜单设定的拍数，再按各字标签启用的类型出场。整段出场时长取已启用动画中最长的时间；时长、间隔和延迟随 BPM 缩放。",
                "After the whole sentence enters and the root-menu wait elapses, each character exits using its tag's types. The exit timeline follows the longest enabled animation; durations, intervals and delays scale with BPM."));
            AddButton(LyricMultiExitButtonLabel(), delegate { Goto(PanelMode.LyricMultiExitForm); });
            AddButton(LyricFlashExitButtonLabel(), delegate { Goto(PanelMode.LyricFlashExitForm); });
            AddButton(LyricScaleExitButtonLabel(), delegate { Goto(PanelMode.LyricScaleExitForm); });
        }

        private static void BuildLyricMultiForm()
        {
            InitializeLyricInputs();
            _formKey = LyricMultiFormKey;
            AddButton(L("返回入场设置", "Back to Entrance Settings"), BackToLyricEntranceMenu);
            AddHeader(L("入场：多向切入", "Entrance: Multi-direction"));
            AddNote(L(
                "方向由标签决定：1 随机四向或八向，1/4 仅四向，1/8 仅八向。",
                "Tags choose directions: 1 random four or eight, 1/4 four only, 1/8 eight only."));
            AddNote(L(
                "幅度 1 对应每轴位移 2 格，标签幅度再相乘；时长与延迟随 BPM 缩放。",
                "Base 1 moves 2 units per active axis; the tag amplitude multiplies again. Duration and delays scale with BPM."));
            AddInputRow(
                "multiAmplitude",
                L("基础幅度", "Base amplitude"),
                Saved("multiAmplitude", "1"),
                PropertyType.Float);
            AddInputRow(
                "multiDuration",
                L("进入时长", "Enter duration"),
                Saved("multiDuration", "2"),
                PropertyType.Float);
            AddInputRow(
                "multiCharDelay",
                L("逐字延迟", "Per-character delay"),
                Saved("multiCharDelay", "30"),
                PropertyType.Float);
            AddInputRow(
                "multiStartDelay",
                L("起始延迟", "Start delay"),
                Saved("multiStartDelay", "0"),
                PropertyType.Float);
            AddEaseInputRow(
                "multiEase",
                L("缓速（进入）", "Easing (entrance)"),
                Saved("multiEase", "OutCirc"));
            AddButton(L("恢复本类型默认", "Restore Type Defaults"), delegate
            {
                ResetLyricSettings(LyricMultiFormKey);
            });
        }

        private static void BuildLyricFlashForm()
        {
            InitializeLyricInputs();
            _formKey = LyricFlashFormKey;
            AddButton(L("返回入场设置", "Back to Entrance Settings"), BackToLyricEntranceMenu);
            AddHeader(L("入场：闪烁", "Entrance: Flash"));
            AddNote(L(
                "每个字切换 5 次可见性；单次时长是每次切换的持续时间。",
                "Each character toggles visibility 5 times; duration is the time of one toggle."));
            AddNote(L(
                "单次时长、间隔和延迟均随 BPM/100 缩放；间隔设为 0 时 5 次同时发生。",
                "Duration, interval and delays all scale by BPM/100. An interval of 0 makes all 5 toggles simultaneous."));
            AddInputRow(
                "flashDuration",
                L("单次时长", "Flash duration"),
                Saved("flashDuration", "1"),
                PropertyType.Float);
            AddInputRow(
                "flashInterval",
                L("闪烁间隔", "Flash interval"),
                Saved("flashInterval", "15"),
                PropertyType.Float);
            AddInputRow(
                "flashCharDelay",
                L("逐字延迟", "Per-character delay"),
                Saved("flashCharDelay", "30"),
                PropertyType.Float);
            AddInputRow(
                "flashStartDelay",
                L("起始延迟", "Start delay"),
                Saved("flashStartDelay", "0"),
                PropertyType.Float);
            AddEaseInputRow(
                "flashEase",
                L("缓速（开关事件）", "Easing (toggle events)"),
                Saved("flashEase", "Linear"));
            AddButton(L("恢复本类型默认", "Restore Type Defaults"), delegate
            {
                ResetLyricSettings(LyricFlashFormKey);
            });
        }

        private static void BuildLyricScaleForm()
        {
            InitializeLyricInputs();
            _formKey = LyricScaleFormKey;
            AddButton(L("返回入场设置", "Back to Entrance Settings"), BackToLyricEntranceMenu);
            AddHeader(L("入场：缩放", "Entrance: Scale"));
            AddNote(L(
                "幅度 1 瞬间放大到 2 倍，标签幅度再相乘；恢复延迟为保持放大的时长，随后瞬间恢复原大小；幅度与延迟均随 BPM 缩放。",
                "Base 1 pops instantly to 2x, multiplied by the tag amplitude; restore delay holds that size, then returns instantly to the original size. Amplitude and delays scale with BPM."));
            AddInputRow(
                "scaleAmplitude",
                L("基础幅度", "Base amplitude"),
                Saved("scaleAmplitude", "1"),
                PropertyType.Float);
            AddInputRow(
                "scaleRestoreDelay",
                L("恢复延迟", "Restore delay"),
                Saved("scaleRestoreDelay", "30"),
                PropertyType.Float);
            AddInputRow(
                "scaleCharDelay",
                L("逐字延迟", "Per-character delay"),
                Saved("scaleCharDelay", "30"),
                PropertyType.Float);
            AddInputRow(
                "scaleStartDelay",
                L("起始延迟", "Start delay"),
                Saved("scaleStartDelay", "0"),
                PropertyType.Float);
            AddEaseInputRow(
                "scaleEase",
                L("缓速（恢复）", "Easing (restore)"),
                Saved("scaleEase", "Linear"));
            AddButton(L("恢复本类型默认", "Restore Type Defaults"), delegate
            {
                ResetLyricSettings(LyricScaleFormKey);
            });
        }

        private static void BackToLyricRoot()
        {
            SaveLyricInputsAndGoTo(PanelMode.LyricAnimationForm);
        }

        private static void BackToLyricEntranceMenu()
        {
            SaveLyricInputsAndGoTo(PanelMode.LyricEntranceMenuForm);
        }

        private static void BackToLyricExitMenu()
        {
            SaveLyricInputsAndGoTo(PanelMode.LyricExitMenuForm);
        }

        private static void SaveLyricInputsAndGoTo(PanelMode destination)
        {
            CaptureInputs();
            try
            {
                Main.SaveLyricSettings(ReadLyricSettings());
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus(
                    "歌词动画参数未保存: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
            Goto(destination);
        }

        private static void BuildLyricMultiExitForm()
        {
            InitializeLyricInputs();
            _formKey = LyricMultiExitFormKey;
            AddButton(L("返回出场设置", "Back to Exit Settings"), BackToLyricExitMenu);
            AddHeader(L("出场：多向返回", "Exit: Multi Return"));
            AddNote(L(
                "每个字沿入场方向反向移动到轴心最初出发的位置，同时淡出到透明。",
                "Each character travels back along its entrance direction to the pivot's original starting point while fading to transparent."));
            AddNote(L(
                "基础幅度 1 表示回到入场起点（怎么来的、怎么回去）；2 表示沿同方向退两倍位移。出场时长、逐字延迟和起始延迟随 BPM/100 缩放。",
                "Base 1 returns to the entrance's starting point; 2 retraces twice that displacement. Duration and delays scale with BPM/100."));
            AddInputRow(
                "multiExitAmplitude",
                L("基础幅度（相对入场位移）", "Base amplitude (of entrance distance)"),
                Saved("multiExitAmplitude", "1"),
                PropertyType.Float);
            AddInputRow(
                "multiExitDuration",
                L("出场时长", "Exit duration"),
                Saved("multiExitDuration", "2"),
                PropertyType.Float);
            AddInputRow(
                "multiExitCharDelay",
                L("逐字延迟", "Per-character delay"),
                Saved("multiExitCharDelay", "30"),
                PropertyType.Float);
            AddInputRow(
                "multiExitStartDelay",
                L("起始延迟", "Start delay"),
                Saved("multiExitStartDelay", "0"),
                PropertyType.Float);
            AddEaseInputRow(
                "multiExitEase",
                L("缓速（退场）", "Easing (return)"),
                Saved("multiExitEase", "InCirc"));
            AddButton(L("恢复本类型默认", "Restore Type Defaults"), delegate
            {
                ResetLyricSettings(LyricMultiExitFormKey);
            });
        }

        private static void BuildLyricFlashExitForm()
        {
            InitializeLyricInputs();
            _formKey = LyricFlashExitFormKey;
            AddButton(L("返回出场设置", "Back to Exit Settings"), BackToLyricExitMenu);
            AddHeader(L("出场：闪烁退场", "Exit: Flash Out"));
            AddNote(L(
                "每个字按时间先后切换可见性 5 次：关 → 开 → 关 → 开 → 关。",
                "Each character toggles visibility five times in playback order: off → on → off → on → off."));
            AddNote(L(
                "五次切换倒排贴合出场时间轴尾端：最大角度偏移 = 出场尾端；其余依次向前减闪烁间隔，即 尾端 − 间隔 × i（i=0..4）。",
                "The five toggles are fitted backwards to the exit timeline tail: maximum angle = tail; earlier toggles subtract the interval (tail − interval × i, i=0..4)."));
            AddNote(L(
                "尾端取已启用出场动画的完成时间与闪烁自身时长对应位置中的最大值，再加本类型的起始/逐字延迟。单次时长、间隔和延迟均随 BPM/100 缩放。",
                "The tail is the maximum of enabled exit-animation ends and flash's own duration window, plus this type's start/per-character delays. Duration, interval and delays scale with BPM/100."));
            AddInputRow(
                "flashExitDuration",
                L("单次时长", "Flash duration"),
                Saved("flashExitDuration", "1"),
                PropertyType.Float);
            AddInputRow(
                "flashExitInterval",
                L("闪烁间隔", "Flash interval"),
                Saved("flashExitInterval", "15"),
                PropertyType.Float);
            AddInputRow(
                "flashExitCharDelay",
                L("逐字延迟", "Per-character delay"),
                Saved("flashExitCharDelay", "30"),
                PropertyType.Float);
            AddInputRow(
                "flashExitStartDelay",
                L("起始延迟", "Start delay"),
                Saved("flashExitStartDelay", "0"),
                PropertyType.Float);
            AddEaseInputRow(
                "flashExitEase",
                L("缓速（开关事件）", "Easing (toggle events)"),
                Saved("flashExitEase", "Linear"));
            AddButton(L("恢复本类型默认", "Restore Type Defaults"), delegate
            {
                ResetLyricSettings(LyricFlashExitFormKey);
            });
        }

        private static void BuildLyricScaleExitForm()
        {
            InitializeLyricInputs();
            _formKey = LyricScaleExitFormKey;
            AddButton(L("返回出场设置", "Back to Exit Settings"), BackToLyricExitMenu);
            AddHeader(L("出场：缩小退场", "Exit: Scale Down"));
            AddNote(L(
                "每个字从当前大小按缓速曲线缩小；基础幅度 1 表示完整缩到 0 并消失，0.5 表示只缩掉一半、保留原大小的一半。",
                "Each character shrinks from its current size along the chosen easing. Base 1 shrinks completely to 0; 0.5 removes half and leaves half the original size."));
            AddNote(L(
                "出场时长、逐字延迟和起始延迟随 BPM/100 缩放；缩小缓速独立于入场缩放。",
                "Duration and delays scale with BPM/100. Shrink easing is independent of the entrance pop."));
            AddInputRow(
                "scaleExitAmplitude",
                L("基础幅度（缩小比例）", "Base amplitude (shrink amount)"),
                Saved("scaleExitAmplitude", "1"),
                PropertyType.Float);
            AddInputRow(
                "scaleExitDuration",
                L("出场时长", "Exit duration"),
                Saved("scaleExitDuration", "1"),
                PropertyType.Float);
            AddInputRow(
                "scaleExitCharDelay",
                L("逐字延迟", "Per-character delay"),
                Saved("scaleExitCharDelay", "30"),
                PropertyType.Float);
            AddInputRow(
                "scaleExitStartDelay",
                L("起始延迟", "Start delay"),
                Saved("scaleExitStartDelay", "0"),
                PropertyType.Float);
            AddEaseInputRow(
                "scaleExitEase",
                L("缓速（缩小）", "Easing (shrink)"),
                Saved("scaleExitEase", "Linear"));
            AddButton(L("恢复本类型默认", "Restore Type Defaults"), delegate
            {
                ResetLyricSettings(LyricScaleExitFormKey);
            });
        }

        private static void BuildLyricLayoutForm()
        {
            InitializeLyricInputs();
            _formKey = LyricLayoutFormKey;
            AddButton(L("返回歌词动画", "Back to Lyric Animation"), BackToLyricRoot);
            AddHeader(L("歌词动画：排列方式", "Lyric Animation: Arrangement"));
            AddNote(L(
                "等距排列：每个字符从同一行首起按 0.5 格递增，与原版行为一致。",
                "Equal spacing: each character advances 0.5 grid units from the start of its line, matching the original behaviour."));
            AddNote(L(
                "按源字宽：读取游戏原生文本的字形位置，英文字母按实际宽窄排列（i 窄、W 宽），空格、标点、替换字体与中文也按源字体度量。",
                "Source glyph widths: uses the game's native text layout for each source, so narrow i and wide W take their real widths; spaces, punctuation, fallback glyphs and CJK use the source font metrics too."));
            AddNote(L(
                "排列方式对该关卡的所有歌词句生效；按源字宽会在生成时逐句测量原生 AddText，不修改源字体与字号。",
                "The arrangement applies to every lyric sentence in the level. Source glyph widths are measured from each native AddText when generating; its font and size are not modified."));
            AddButton(
                L("使用等距排列", "Use Equal Spacing") +
                    (StoredLyricValue(LyricLayoutFormKey, "layoutMode", "equal") == "equal"
                        ? L("（当前）", " (current)")
                        : string.Empty),
                delegate { SelectLyricLayout(LyricLayoutMode.EqualSpacing); });
            AddButton(
                L("使用按源字宽排列", "Use Source Glyph Widths") +
                    (StoredLyricValue(LyricLayoutFormKey, "layoutMode", "equal") == "glyph"
                        ? L("（当前）", " (current)")
                        : string.Empty),
                delegate { SelectLyricLayout(LyricLayoutMode.GlyphWidth); });
        }

        private static void SelectLyricLayout(LyricLayoutMode mode)
        {
            CaptureInputs();
            _saved[LyricLayoutFormKey + ":layoutMode"] =
                mode == LyricLayoutMode.GlyphWidth ? "glyph" : "equal";
            _rows.Clear();
            try
            {
                Main.SaveLyricSettings(ReadLyricSettings());
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus(
                    "歌词动画参数未保存: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
            Goto(PanelMode.LyricAnimationLayoutForm);
        }

        private static void ResetLyricSettings(string formKey)
        {
            CaptureInputs();
            LyricAnimationSettings defaults = new LyricAnimationSettings();
            if (formKey == null || formKey == LyricMultiFormKey)
                WriteLyricMultiInputs(defaults);
            if (formKey == null || formKey == LyricFlashFormKey)
                WriteLyricFlashInputs(defaults);
            if (formKey == null || formKey == LyricScaleFormKey)
                WriteLyricScaleInputs(defaults);
            if (formKey == null || formKey == LyricMultiExitFormKey)
                WriteLyricMultiExitInputs(defaults);
            if (formKey == null || formKey == LyricFlashExitFormKey)
                WriteLyricFlashExitInputs(defaults);
            if (formKey == null || formKey == LyricScaleExitFormKey)
                WriteLyricScaleExitInputs(defaults);
            if (formKey == null)
            {
                WriteLyricLayoutInputs(defaults);
                WriteLyricExitInputs(LyricRootFormKey, defaults);
                WriteLyricImageInputs(defaults);
            }
            if (formKey == LyricImageFormKey)
                WriteLyricImageInputs(defaults);
            _rows.Clear();
            try
            {
                Main.SaveLyricSettings(ReadLyricSettings());
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus(
                    "歌词动画参数未保存: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
            Goto(_mode);
        }

        private static void InitializeLyricInputs()
        {
            if (_lyricInputsInitialized)
                return;
            _lyricInputsInitialized = true;
            LyricAnimationSettings settings =
                Main.CurrentLyricSettings ?? new LyricAnimationSettings();
            WriteLyricMultiInputs(settings);
            WriteLyricFlashInputs(settings);
            WriteLyricScaleInputs(settings);
            WriteLyricMultiExitInputs(settings);
            WriteLyricFlashExitInputs(settings);
            WriteLyricScaleExitInputs(settings);
            WriteLyricLayoutInputs(settings);
            WriteLyricExitInputs(LyricRootFormKey, settings);
            WriteLyricImageInputs(settings);
        }

        private static string LyricFloatText(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private static void WriteLyricMultiInputs(LyricAnimationSettings settings)
        {
            _saved[LyricMultiFormKey + ":multiAmplitude"] =
                LyricFloatText(settings.MultiAmplitude);
            _saved[LyricMultiFormKey + ":multiDuration"] =
                LyricFloatText(settings.MultiDuration);
            _saved[LyricMultiFormKey + ":multiCharDelay"] =
                LyricFloatText(settings.MultiCharDelay);
            _saved[LyricMultiFormKey + ":multiStartDelay"] =
                LyricFloatText(settings.MultiStartDelay);
            _saved[LyricMultiFormKey + ":multiEase"] = settings.MultiEase;
        }

        private static void WriteLyricFlashInputs(LyricAnimationSettings settings)
        {
            _saved[LyricFlashFormKey + ":flashDuration"] =
                LyricFloatText(settings.FlashDuration);
            _saved[LyricFlashFormKey + ":flashInterval"] =
                LyricFloatText(settings.FlashInterval);
            _saved[LyricFlashFormKey + ":flashCharDelay"] =
                LyricFloatText(settings.FlashCharDelay);
            _saved[LyricFlashFormKey + ":flashStartDelay"] =
                LyricFloatText(settings.FlashStartDelay);
            _saved[LyricFlashFormKey + ":flashEase"] = settings.FlashEase;
        }

        private static void WriteLyricScaleInputs(LyricAnimationSettings settings)
        {
            _saved[LyricScaleFormKey + ":scaleAmplitude"] =
                LyricFloatText(settings.ScaleAmplitude);
            _saved[LyricScaleFormKey + ":scaleRestoreDelay"] =
                LyricFloatText(settings.ScaleRestoreDelay);
            _saved[LyricScaleFormKey + ":scaleCharDelay"] =
                LyricFloatText(settings.ScaleCharDelay);
            _saved[LyricScaleFormKey + ":scaleStartDelay"] =
                LyricFloatText(settings.ScaleStartDelay);
            _saved[LyricScaleFormKey + ":scaleEase"] = settings.ScaleEase;
        }

        private static void WriteLyricMultiExitInputs(LyricAnimationSettings settings)
        {
            _saved[LyricMultiExitFormKey + ":multiExitAmplitude"] =
                LyricFloatText(settings.MultiExitAmplitude);
            _saved[LyricMultiExitFormKey + ":multiExitDuration"] =
                LyricFloatText(settings.MultiExitDuration);
            _saved[LyricMultiExitFormKey + ":multiExitCharDelay"] =
                LyricFloatText(settings.MultiExitCharDelay);
            _saved[LyricMultiExitFormKey + ":multiExitStartDelay"] =
                LyricFloatText(settings.MultiExitStartDelay);
            _saved[LyricMultiExitFormKey + ":multiExitEase"] =
                settings.MultiExitEase;
        }

        private static void WriteLyricFlashExitInputs(LyricAnimationSettings settings)
        {
            _saved[LyricFlashExitFormKey + ":flashExitDuration"] =
                LyricFloatText(settings.FlashExitDuration);
            _saved[LyricFlashExitFormKey + ":flashExitInterval"] =
                LyricFloatText(settings.FlashExitInterval);
            _saved[LyricFlashExitFormKey + ":flashExitCharDelay"] =
                LyricFloatText(settings.FlashExitCharDelay);
            _saved[LyricFlashExitFormKey + ":flashExitStartDelay"] =
                LyricFloatText(settings.FlashExitStartDelay);
            _saved[LyricFlashExitFormKey + ":flashExitEase"] =
                settings.FlashExitEase;
        }

        private static void WriteLyricScaleExitInputs(LyricAnimationSettings settings)
        {
            _saved[LyricScaleExitFormKey + ":scaleExitAmplitude"] =
                LyricFloatText(settings.ScaleExitAmplitude);
            _saved[LyricScaleExitFormKey + ":scaleExitDuration"] =
                LyricFloatText(settings.ScaleExitDuration);
            _saved[LyricScaleExitFormKey + ":scaleExitCharDelay"] =
                LyricFloatText(settings.ScaleExitCharDelay);
            _saved[LyricScaleExitFormKey + ":scaleExitStartDelay"] =
                LyricFloatText(settings.ScaleExitStartDelay);
            _saved[LyricScaleExitFormKey + ":scaleExitEase"] =
                settings.ScaleExitEase;
        }

        private static void WriteLyricLayoutInputs(LyricAnimationSettings settings)
        {
            _saved[LyricLayoutFormKey + ":layoutMode"] =
                settings.LayoutMode == LyricLayoutMode.GlyphWidth ? "glyph" : "equal";
            _saved[LyricRootFormKey + ":exitEnabled"] =
                settings.ExitEnabled ? "true" : "false";
            _saved[LyricImageFormKey + ":exitEnabled"] =
                settings.ExitEnabled ? "true" : "false";
        }

        private static void WriteLyricImageInputs(LyricAnimationSettings settings)
        {
            _saved[LyricImageFormKey + ":imageFontFile"] =
                settings.ImageFontFile ?? string.Empty;
            _saved[LyricImageFormKey + ":imageOutputPrefix"] =
                string.IsNullOrEmpty(settings.ImageOutputPrefix)
                    ? "words"
                    : settings.ImageOutputPrefix;
            WriteLyricExitInputs(LyricImageFormKey, settings);
        }

        private static void WriteLyricExitInputs(
            string formKey,
            LyricAnimationSettings settings)
        {
            _saved[formKey + ":exitWaitBeats"] =
                LyricFloatText(settings.ExitWaitBeats);
        }

        private static string LyricAnimationEnabledLabel()
        {
            bool enabled = !string.Equals(
                StoredLyricValue(LyricRootFormKey, "exitEnabled", "true"),
                "false",
                StringComparison.OrdinalIgnoreCase);
            return enabled
                ? L("歌词出场动画：已启用（点击关闭）", "Lyric exit animation: ON (click to turn off)")
                : L("歌词出场动画：已关闭（点击启用）", "Lyric exit animation: OFF (click to turn on)");
        }

        private static void ToggleLyricAnimationEnabled()
        {
            CaptureInputs();
            bool enabled = !string.Equals(
                StoredLyricValue(LyricRootFormKey, "exitEnabled", "true"),
                "false",
                StringComparison.OrdinalIgnoreCase);
            string next = enabled ? "false" : "true";
            _saved[LyricRootFormKey + ":exitEnabled"] = next;
            _saved[LyricImageFormKey + ":exitEnabled"] = next;
            _rows.Clear();
            try
            {
                Main.SaveLyricSettings(ReadLyricSettings());
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus(
                    "歌词动画开关未保存: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
            Goto(_mode);
        }

        private static string StoredLyricValue(
            string formKey,
            string key,
            string fallback)
        {
            string value;
            if (_saved.TryGetValue(formKey + ":" + key, out value))
                return value;
            return fallback;
        }

        private static string LyricMultiButtonLabel()
        {
            string amplitude = StoredLyricValue(
                LyricMultiFormKey, "multiAmplitude", "1");
            string delay = StoredLyricValue(
                LyricMultiFormKey, "multiCharDelay", "30");
            return L(
                "多向切入 › 幅" + amplitude + " 延" + delay,
                "Multi › amp " + amplitude + " · delay " + delay);
        }

        private static string LyricFlashButtonLabel()
        {
            string duration = StoredLyricValue(
                LyricFlashFormKey, "flashDuration", "1");
            string interval = StoredLyricValue(
                LyricFlashFormKey, "flashInterval", "15");
            string delay = StoredLyricValue(
                LyricFlashFormKey, "flashCharDelay", "30");
            return L(
                "闪烁 › 时" + duration + " 间" + interval + " 延" + delay,
                "Flash › dur " + duration + " · step " + interval +
                    " · delay " + delay);
        }

        private static string LyricScaleButtonLabel()
        {
            string amplitude = StoredLyricValue(
                LyricScaleFormKey, "scaleAmplitude", "1");
            string restore = StoredLyricValue(
                LyricScaleFormKey, "scaleRestoreDelay", "30");
            return L(
                "缩放 › 幅" + amplitude + " 恢复" + restore,
                "Scale › amp " + amplitude + " · restore " + restore);
        }

        private static string LyricMultiExitButtonLabel()
        {
            string amplitude = StoredLyricValue(
                LyricMultiExitFormKey, "multiExitAmplitude", "1");
            string duration = StoredLyricValue(
                LyricMultiExitFormKey, "multiExitDuration", "2");
            string delay = StoredLyricValue(
                LyricMultiExitFormKey, "multiExitCharDelay", "30");
            return L(
                "多向返回 › 幅" + amplitude + " 时" + duration + " 延" + delay,
                "Multi return › amp " + amplitude + " · dur " + duration +
                    " · delay " + delay);
        }

        private static string LyricFlashExitButtonLabel()
        {
            string duration = StoredLyricValue(
                LyricFlashExitFormKey, "flashExitDuration", "1");
            string interval = StoredLyricValue(
                LyricFlashExitFormKey, "flashExitInterval", "15");
            string delay = StoredLyricValue(
                LyricFlashExitFormKey, "flashExitCharDelay", "30");
            return L(
                "闪烁退场 › 时" + duration + " 间" + interval + " 延" + delay,
                "Flash out › dur " + duration + " · step " + interval +
                    " · delay " + delay);
        }

        private static string LyricScaleExitButtonLabel()
        {
            string amplitude = StoredLyricValue(
                LyricScaleExitFormKey, "scaleExitAmplitude", "1");
            string duration = StoredLyricValue(
                LyricScaleExitFormKey, "scaleExitDuration", "1");
            string delay = StoredLyricValue(
                LyricScaleExitFormKey, "scaleExitCharDelay", "30");
            return L(
                "缩小退场 › 幅" + amplitude + " 时" + duration + " 延" + delay,
                "Scale down › amp " + amplitude + " · dur " + duration +
                    " · delay " + delay);
        }

        private static string LyricLayoutButtonLabel()
        {
            bool glyph = StoredLyricValue(
                LyricLayoutFormKey, "layoutMode", "equal") == "glyph";
            return glyph
                ? L("排列 › 按源字宽", "Arrangement › source glyph widths")
                : L("排列 › 等距", "Arrangement › equal spacing");
        }

        private static LyricAnimationSettings ReadLyricSettings()
        {
            LyricAnimationSettings settings = new LyricAnimationSettings();
            settings.MultiAmplitude = ReadLyricNumber(
                LyricMultiFormKey, "multiAmplitude",
                L("多向切入：基础幅度", "Multi: base amplitude"),
                settings.MultiAmplitude);
            settings.MultiDuration = ReadLyricNumber(
                LyricMultiFormKey, "multiDuration",
                L("多向切入：进入时长", "Multi: enter duration"),
                settings.MultiDuration);
            settings.MultiCharDelay = ReadLyricNumber(
                LyricMultiFormKey, "multiCharDelay",
                L("多向切入：逐字延迟", "Multi: per-character delay"),
                settings.MultiCharDelay);
            settings.MultiStartDelay = ReadLyricNumber(
                LyricMultiFormKey, "multiStartDelay",
                L("多向切入：起始延迟", "Multi: start delay"),
                settings.MultiStartDelay);
            settings.MultiEase = StoredLyricValue(
                LyricMultiFormKey, "multiEase", settings.MultiEase);
            settings.FlashDuration = ReadLyricNumber(
                LyricFlashFormKey, "flashDuration",
                L("闪烁：单次时长", "Flash: duration"),
                settings.FlashDuration);
            settings.FlashInterval = ReadLyricNumber(
                LyricFlashFormKey, "flashInterval",
                L("闪烁：闪烁间隔", "Flash: interval"),
                settings.FlashInterval);
            settings.FlashCharDelay = ReadLyricNumber(
                LyricFlashFormKey, "flashCharDelay",
                L("闪烁：逐字延迟", "Flash: per-character delay"),
                settings.FlashCharDelay);
            settings.FlashStartDelay = ReadLyricNumber(
                LyricFlashFormKey, "flashStartDelay",
                L("闪烁：起始延迟", "Flash: start delay"),
                settings.FlashStartDelay);
            settings.FlashEase = StoredLyricValue(
                LyricFlashFormKey, "flashEase", settings.FlashEase);
            settings.ScaleAmplitude = ReadLyricNumber(
                LyricScaleFormKey, "scaleAmplitude",
                L("缩放：基础幅度", "Scale: base amplitude"),
                settings.ScaleAmplitude);
            settings.ScaleRestoreDelay = ReadLyricNumber(
                LyricScaleFormKey, "scaleRestoreDelay",
                L("缩放：恢复延迟", "Scale: restore delay"),
                settings.ScaleRestoreDelay);
            settings.ScaleCharDelay = ReadLyricNumber(
                LyricScaleFormKey, "scaleCharDelay",
                L("缩放：逐字延迟", "Scale: per-character delay"),
                settings.ScaleCharDelay);
            settings.ScaleStartDelay = ReadLyricNumber(
                LyricScaleFormKey, "scaleStartDelay",
                L("缩放：起始延迟", "Scale: start delay"),
                settings.ScaleStartDelay);
            settings.ScaleEase = StoredLyricValue(
                LyricScaleFormKey, "scaleEase", settings.ScaleEase);
            settings.MultiExitAmplitude = ReadLyricNumber(
                LyricMultiExitFormKey, "multiExitAmplitude",
                L("多向返回：基础幅度", "Multi return: base amplitude"),
                settings.MultiExitAmplitude);
            settings.MultiExitDuration = ReadLyricNumber(
                LyricMultiExitFormKey, "multiExitDuration",
                L("多向返回：出场时长", "Multi return: exit duration"),
                settings.MultiExitDuration);
            settings.MultiExitCharDelay = ReadLyricNumber(
                LyricMultiExitFormKey, "multiExitCharDelay",
                L("多向返回：逐字延迟", "Multi return: per-character delay"),
                settings.MultiExitCharDelay);
            settings.MultiExitStartDelay = ReadLyricNumber(
                LyricMultiExitFormKey, "multiExitStartDelay",
                L("多向返回：起始延迟", "Multi return: start delay"),
                settings.MultiExitStartDelay);
            settings.MultiExitEase = StoredLyricValue(
                LyricMultiExitFormKey, "multiExitEase", settings.MultiExitEase);
            settings.FlashExitDuration = ReadLyricNumber(
                LyricFlashExitFormKey, "flashExitDuration",
                L("闪烁退场：单次时长", "Flash out: duration"),
                settings.FlashExitDuration);
            settings.FlashExitInterval = ReadLyricNumber(
                LyricFlashExitFormKey, "flashExitInterval",
                L("闪烁退场：闪烁间隔", "Flash out: interval"),
                settings.FlashExitInterval);
            settings.FlashExitCharDelay = ReadLyricNumber(
                LyricFlashExitFormKey, "flashExitCharDelay",
                L("闪烁退场：逐字延迟", "Flash out: per-character delay"),
                settings.FlashExitCharDelay);
            settings.FlashExitStartDelay = ReadLyricNumber(
                LyricFlashExitFormKey, "flashExitStartDelay",
                L("闪烁退场：起始延迟", "Flash out: start delay"),
                settings.FlashExitStartDelay);
            settings.FlashExitEase = StoredLyricValue(
                LyricFlashExitFormKey, "flashExitEase", settings.FlashExitEase);
            settings.ScaleExitAmplitude = ReadLyricNumber(
                LyricScaleExitFormKey, "scaleExitAmplitude",
                L("缩小退场：基础幅度", "Scale down: base amplitude"),
                settings.ScaleExitAmplitude);
            settings.ScaleExitDuration = ReadLyricNumber(
                LyricScaleExitFormKey, "scaleExitDuration",
                L("缩小退场：出场时长", "Scale down: exit duration"),
                settings.ScaleExitDuration);
            settings.ScaleExitCharDelay = ReadLyricNumber(
                LyricScaleExitFormKey, "scaleExitCharDelay",
                L("缩小退场：逐字延迟", "Scale down: per-character delay"),
                settings.ScaleExitCharDelay);
            settings.ScaleExitStartDelay = ReadLyricNumber(
                LyricScaleExitFormKey, "scaleExitStartDelay",
                L("缩小退场：起始延迟", "Scale down: start delay"),
                settings.ScaleExitStartDelay);
            settings.ScaleExitEase = StoredLyricValue(
                LyricScaleExitFormKey, "scaleExitEase", settings.ScaleExitEase);
            string layoutMode = StoredLyricValue(
                LyricLayoutFormKey, "layoutMode", "equal");
            if (layoutMode == "glyph")
                settings.LayoutMode = LyricLayoutMode.GlyphWidth;
            else if (layoutMode == "equal")
                settings.LayoutMode = LyricLayoutMode.EqualSpacing;
            else
                throw new FormatException(
                    "歌词排列方式无效：“" + layoutMode + "”。");
            settings.ImageFontFile = StoredLyricValue(
                LyricImageFormKey, "imageFontFile", string.Empty).Trim();
            settings.ImageOutputPrefix = StoredLyricValue(
                LyricImageFormKey, "imageOutputPrefix", "words").Trim();
            string exitFormKey = _formKey == LyricImageFormKey
                ? LyricImageFormKey
                : LyricRootFormKey;
            settings.ExitWaitBeats = ReadLyricNumber(
                exitFormKey, "exitWaitBeats",
                L("出场前等待（拍）", "Wait before exit (beats)"),
                settings.ExitWaitBeats);
            settings.ExitEnabled = !string.Equals(
                StoredLyricValue(LyricRootFormKey, "exitEnabled", "true"),
                "false",
                StringComparison.OrdinalIgnoreCase);
            string error;
            if (!settings.TryValidate(out error))
                throw new FormatException(error);
            // The waiting time is shared by text and image lyrics. Keep both
            // form snapshots in sync after either one is edited.
            WriteLyricExitInputs(LyricRootFormKey, settings);
            WriteLyricExitInputs(LyricImageFormKey, settings);
            return settings;
        }

        private static float ReadLyricNumber(
            string formKey,
            string key,
            string label,
            float fallback)
        {
            string raw;
            if (!_saved.TryGetValue(formKey + ":" + key, out raw))
                return fallback;
            if (string.IsNullOrWhiteSpace(raw))
                throw new FormatException(label + "不能为空。");
            float value;
            if (!float.TryParse(
                raw.Trim(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out value))
            {
                throw new FormatException(
                    label + "必须是数字，当前值：“" + raw + "”。");
            }
            return value;
        }

        private static void BuildGenerateEventMenu()
        {
            _formKey = "gen-menu";
            AddBackButton(PanelMode.Root, L("返回", "Back"));
            AddHeader(L("批量生成：选择事件类型", "Batch Generate: Select Event Type"));
            foreach (LevelEventType eventType in EventTypes)
            {
                LevelEventType captured = eventType;
                AddButton(EventTitle(eventType), delegate
                {
                    _selectedEventType = captured;
                    _formKey = "gen:" + captured;
                    Goto(PanelMode.GenerateForm);
                });
            }
        }

        private static void BuildGenerateForm()
        {
            LevelEventInfo info = GetEventInfo(_selectedEventType);
            AddBackButton(PanelMode.GenerateEventMenu, L("返回事件列表", "Back to event list"));
            AddHeader(L("批量生成：", "Batch Generate: ") + EventTitle(_selectedEventType));
            AddNote(L(
                "按表达式逐次计算生成楼层并向下取整（如 10+i、floor(sin(i))）；参数同样按序号计算。",
                "The generation floor is evaluated per item and rounded down (for example 10+i); parameters are evaluated per index too."));
            AddInputRow(
                "genFloor",
                L("生成楼层", "Floor"),
                Saved("genFloor", "0"),
                PropertyType.Int);
            AddInputRow(
                "genCount",
                L("生成次数", "Count"),
                Saved("genCount", "1"),
                PropertyType.Int);
            AddInputRow(
                "textReadCount",
                L("[]读取次数", "Bracket read count"),
                Saved("textReadCount", "1"),
                PropertyType.Int);

            AddParameterInputs(info);
            if (_selectedEventType == LevelEventType.SetFilterAdvanced)
                AddFilterPropertyInputs();

            AddButton(L("生成", "Generate"), ExecuteGenerate);
        }

        private static void BuildDecorationMenu()
        {
            _formKey = "deco-menu";
            AddBackButton(PanelMode.Root, L("返回", "Back"));
            AddHeader(L("批量装饰：选择装饰类型", "Batch Decorate: Select Decoration Type"));
            foreach (LevelEventType eventType in DecorationTypes)
            {
                LevelEventType captured = eventType;
                AddButton(EventTitle(eventType), delegate
                {
                    _selectedEventType = captured;
                    _formKey = "deco:" + captured;
                    Goto(PanelMode.DecorationForm);
                });
            }
        }

        private static void BuildDecorationForm()
        {
            LevelEventInfo info = GetEventInfo(_selectedEventType);
            AddBackButton(PanelMode.DecorationMenu, L("返回装饰列表", "Back to decoration list"));
            AddHeader(L("批量装饰：", "Batch Decorate: ") + EventTitle(_selectedEventType));
            AddNote(L(
                "生成楼层和参数均按序号计算表达式；楼层结果自动向下取整（如 10+i）。",
                "Floor and parameters are evaluated per index; floor results are rounded down (for example 10+i)."));
            AddInputRow(
                "decoFloor",
                L("生成楼层", "Floor"),
                Saved("decoFloor", "0"),
                PropertyType.Int);
            AddInputRow(
                "decoCount",
                L("生成次数", "Count"),
                Saved("decoCount", "1"),
                PropertyType.Int);
            AddInputRow(
                "textReadCount",
                L("[]读取次数", "Bracket read count"),
                Saved("textReadCount", "1"),
                PropertyType.Int);
            AddParameterInputs(info);
            AddButton(L("生成", "Generate"), ExecuteDecorationGenerate);
        }

        private static void BuildPropagateForm()
        {
            _formKey = "propagate";
            AddBackButton(PanelMode.Root, L("返回", "Back"));
            AddHeader(L("推广移动装饰动画", "Propagate MoveDecorations Animation"));
            AddNote(L(
                "复制源楼层的 MoveDecorations，仅改变标签和角度偏移；目标楼层支持按序号计算表达式并向下取整。",
                "Copies MoveDecorations from the source floor, changing tag and angle offset; the target floor accepts per-index expressions rounded down."));
            AddInputRow(
                "sourceFloor",
                L("源楼层", "Source floor"),
                Saved("sourceFloor", "0"),
                PropertyType.Int);
            AddInputRow(
                "targetFloor",
                L("目标楼层", "Target floor"),
                Saved("targetFloor", "0"),
                PropertyType.Int);
            AddInputRow(
                "sourceTag",
                L("源标签（留空复制全部）", "Source tag (empty = all)"),
                Saved("sourceTag", string.Empty),
                PropertyType.String);
            AddInputRow(
                "propagateCount",
                L("次数", "Count"),
                Saved("propagateCount", "1"),
                PropertyType.Int);
            AddInputRow(
                "tagExpr",
                L("新标签表达式", "Tag expression"),
                Saved("tagExpr", "a[1]"),
                PropertyType.String);
            AddInputRow(
                "angleExpr",
                L("角度偏移增量", "Angle offset delta"),
                Saved("angleExpr", "inc(0,5)"),
                PropertyType.Int);
            AddInputRow(
                "textReadCount",
                L("[]读取次数", "Bracket read count"),
                Saved("textReadCount", "1"),
                PropertyType.Int);
            AddButton(L("推广", "Propagate"), ExecutePropagate);
        }

        private static void AddParameterInputs(LevelEventInfo info)
        {
            foreach (PropertyInfo propertyInfo in info.propertiesInfo.Values)
            {
                if (propertyInfo.type == PropertyType.Vector2)
                {
                    AddInputRow(
                        propertyInfo.name + ".x",
                        PropertyLabel(propertyInfo) + " X",
                        Saved(
                            propertyInfo.name + ".x",
                            string.Empty),
                        PropertyType.Float);
                    AddInputRow(
                        propertyInfo.name + ".y",
                        PropertyLabel(propertyInfo) + " Y",
                        Saved(
                            propertyInfo.name + ".y",
                            string.Empty),
                        PropertyType.Float);
                }
                else if (propertyInfo.type == PropertyType.File)
                {
                    AddFileInputRow(
                        propertyInfo.name,
                        PropertyLabel(propertyInfo),
                        Saved(propertyInfo.name, string.Empty),
                        propertyInfo.fileType);
                }
                else if (propertyInfo.type == PropertyType.Enum ||
                    (_selectedEventType == LevelEventType.SetFilterAdvanced &&
                     propertyInfo.name == "filter"))
                {
                    // The native "filter" property is a plain string with
                    // stringDropdown=true, not an enum. Route it through the
                    // native dropdown builder explicitly instead of falling
                    // through to a blank text input.
                    AddEnumInputRow(
                        propertyInfo.name,
                        PropertyLabel(propertyInfo),
                        Saved(propertyInfo.name, string.Empty),
                        propertyInfo);
                }
                else if (propertyInfo.type == PropertyType.Bool)
                {
                    AddInputRow(
                        propertyInfo.name,
                        PropertyLabel(propertyInfo),
                        Saved(propertyInfo.name, string.Empty),
                        PropertyType.Bool);
                    AddNote(L("可填写：true, false", "Allowed: true, false"));
                }
                else if (propertyInfo.type == PropertyType.Color)
                {
                    AddColorInputRow(
                        propertyInfo.name,
                        PropertyLabel(propertyInfo),
                        Saved(propertyInfo.name, string.Empty),
                        propertyInfo);
                }
                else
                {
                    AddInputRow(
                        propertyInfo.name,
                        PropertyLabel(propertyInfo),
                        Saved(propertyInfo.name, string.Empty),
                        propertyInfo.type);
                }
            }
        }

        private static void BuildAdjustMenu()
        {
            _formKey = "adjust-menu";
            AddBackButton(PanelMode.Root, L("返回", "Back"));
            AddHeader(L("批量调整", "Batch Adjust"));
            AddButton(L("事件移动", "Move Events"), delegate { Goto(PanelMode.MoveEventMenu); });
            AddButton(L("参数批量调整", "Adjust Parameters"), delegate { Goto(PanelMode.ParamEventMenu); });
            AddButton(L("批量调整装饰", "Adjust Decorations"), delegate { Goto(PanelMode.DecorationAdjustMenu); });
        }

        private static void BuildMoveEventMenu()
        {
            _formKey = "move-menu";
            AddBackButton(PanelMode.AdjustMenu, L("返回", "Back"));
            AddHeader(L("事件移动：选择事件类型", "Move Events: Select Event Type"));
            foreach (LevelEventType eventType in EventTypes)
            {
                LevelEventType captured = eventType;
                AddButton(EventTitle(eventType), delegate
                {
                    _selectedEventType = captured;
                    _formKey = "move:" + captured;
                    Goto(PanelMode.MoveForm);
                });
            }
        }

        private static void BuildMoveForm()
        {
            AddBackButton(PanelMode.MoveEventMenu, L("返回事件列表", "Back to event list"));
            AddHeader(L("事件移动：", "Move Events: ") + EventTitle(_selectedEventType));
            AddNote(L(
                "输入例如 +10、-5；作用于事件楼层。",
                "Enter +10, -5, etc.; applies to the event floor."));
            AddRangeInputs();
            AddInputRow("operation", L("楼层运算", "Floor operation"), Saved("operation", "+0"), PropertyType.String);
            AddButton(L("调整", "Adjust"), ExecuteMove);
        }

        private static void BuildParamEventMenu()
        {
            _formKey = "param-menu";
            AddBackButton(PanelMode.AdjustMenu, L("返回", "Back"));
            AddHeader(L("参数批量调整：选择事件类型", "Adjust Parameters: Select Event Type"));
            foreach (LevelEventType eventType in EventTypes)
            {
                LevelEventType captured = eventType;
                AddButton(EventTitle(eventType), delegate
                {
                    _selectedEventType = captured;
                    _formKey = "param-keys:" + captured;
                    Goto(PanelMode.ParamKeyMenu);
                });
            }
        }

        private static void BuildParamKeyMenu()
        {
            LevelEventInfo info = GetEventInfo(_selectedEventType);
            AddBackButton(PanelMode.ParamEventMenu, L("返回事件列表", "Back to event list"));
            AddHeader(L("选择要调整的参数", "Select a parameter"));
            foreach (PropertyInfo propertyInfo in info.propertiesInfo.Values)
            {
                if (propertyInfo.type != PropertyType.Int &&
                    propertyInfo.type != PropertyType.Float &&
                    propertyInfo.type != PropertyType.Vector2)
                {
                    continue;
                }

                if (propertyInfo.type == PropertyType.Vector2)
                {
                    string capturedX = propertyInfo.name + ".x";
                    string capturedY = propertyInfo.name + ".y";
                    AddButton(PropertyLabel(propertyInfo) + " X", delegate
                    {
                        _selectedParameter = capturedX;
                        _formKey = "param:" + _selectedEventType + ":" + capturedX;
                        Goto(PanelMode.ParamForm);
                    });
                    AddButton(PropertyLabel(propertyInfo) + " Y", delegate
                    {
                        _selectedParameter = capturedY;
                        _formKey = "param:" + _selectedEventType + ":" + capturedY;
                        Goto(PanelMode.ParamForm);
                    });
                }
                else
                {
                    string capturedKey = propertyInfo.name;
                    AddButton(PropertyLabel(propertyInfo), delegate
                    {
                        _selectedParameter = capturedKey;
                        _formKey = "param:" + _selectedEventType + ":" + capturedKey;
                        Goto(PanelMode.ParamForm);
                    });
                }
            }
        }

        private static void BuildParamForm()
        {
            AddBackButton(PanelMode.ParamKeyMenu, L("返回参数列表", "Back to parameter list"));
            AddHeader(
                L("参数调整：", "Adjust Parameter: ") + EventTitle(_selectedEventType) +
                " / " + _selectedParameter);
            AddNote(L(
                "输入例如 +10、-5、*2、/2；在事件当前值基础上计算。",
                "Enter +10, -5, *2, /2; applied to each event's current value."));
            AddRangeInputs();
            AddInputRow("operation", L("参数运算", "Parameter operation"), Saved("operation", "+0"), PropertyType.String);
            AddButton(L("调整", "Adjust"), ExecuteParamAdjust);
        }

        private static void BuildDecorationAdjustMenu()
        {
            _formKey = "deco-adjust-menu";
            AddBackButton(PanelMode.AdjustMenu, L("返回", "Back"));
            AddHeader(L("批量调整装饰：选择类型", "Adjust Decorations: Select Type"));
            foreach (LevelEventType eventType in DecorationTypes)
            {
                LevelEventType captured = eventType;
                AddButton(EventTitle(eventType), delegate
                {
                    _selectedEventType = captured;
                    _formKey = "deco-adjust:" + captured;
                    Goto(PanelMode.DecorationAdjustForm);
                });
            }
        }

        private static void BuildDecorationAdjustForm()
        {
            LevelEventInfo info = GetEventInfo(_selectedEventType);
            AddBackButton(PanelMode.DecorationAdjustMenu, L("返回装饰列表", "Back to decoration list"));
            AddHeader(L("批量调整装饰：", "Adjust Decorations: ") + EventTitle(_selectedEventType));
            AddNote(L(
                "只修改填写了内容的参数；v 表示当前值，i 表示匹配序号。",
                "Only filled parameters are changed; v is the current value and i is the match index."));
            AddInputRow(
                "decoAdjustFloor",
                L("装饰所在楼层", "Decoration floor"),
                Saved("decoAdjustFloor", "0"),
                PropertyType.Int);
            AddInputRow(
                "textReadCount",
                L("[]读取次数", "Bracket read count"),
                Saved("textReadCount", "1"),
                PropertyType.Int);
            AddParameterInputs(info);
            AddButton(L("调整", "Adjust"), ExecuteDecorationAdjust);
        }

        private static void BuildDeleteEventMenu()
        {
            _formKey = "delete-menu";
            AddBackButton(PanelMode.Root, L("返回", "Back"));
            AddHeader(L("批量删除：选择事件类型", "Batch Delete: Select Event Type"));
            foreach (LevelEventType eventType in EventTypes)
            {
                LevelEventType captured = eventType;
                AddButton(EventTitle(eventType), delegate
                {
                    _selectedEventType = captured;
                    _formKey = "delete:" + captured;
                    Goto(PanelMode.DeleteForm);
                });
            }
        }

        private static void BuildDeleteForm()
        {
            AddBackButton(PanelMode.DeleteEventMenu, L("返回事件列表", "Back to event list"));
            AddHeader(L("批量删除：", "Batch Delete: ") + EventTitle(_selectedEventType));
            AddNote(L(
                "只删除指定楼层范围内该类型的事件。",
                "Deletes only this event type inside the selected floor range."));
            AddRangeInputs();
            AddButton(L("删除", "Delete"), ExecuteDelete);
        }

        private static void ExecuteGenerate()
        {
            CaptureInputs();
            RunTransaction("生成", delegate
            {
                string floorExpression = GetString("genFloor", "0").Trim();
                int count = GetInt("genCount", 1);
                int textReadCount = GetTextReadCount();
                if (count <= 0)
                    throw new ArgumentException("生成次数必须大于 0。");
                EditorIntegration.ReportDiagnostic(
                    "生成类型=" + _selectedEventType +
                    " 楼层表达式=" + floorExpression +
                    " 次数=" + count);

                int created = 0;

                for (int i = 0; i < count; i++)
                {
                    int floor = NumericExpression.EvaluateFloor(
                        floorExpression,
                        i,
                        count);
                    LevelEvent levelEvent = CreateEditorEvent(floor, _selectedEventType);
                    ApplyInputFields(
                        levelEvent,
                        GetEventInfo(_selectedEventType),
                        i,
                        count,
                        textReadCount,
                        "genFloor",
                        "genCount",
                        "textReadCount");
                    created++;
                }
                return created;
            });
        }

        private static void ExecuteDecorationGenerate()
        {
            CaptureInputs();
            RunTransaction("生成装饰", delegate
            {
                string floorExpression = GetString("decoFloor", "0").Trim();
                int count = GetInt("decoCount", 1);
                int textReadCount = GetTextReadCount();
                if (count <= 0)
                    throw new ArgumentException("生成次数必须大于 0。");

                int created = 0;
                for (int i = 0; i < count; i++)
                {
                    int floor = NumericExpression.EvaluateFloor(
                        floorExpression,
                        i,
                        count);
                    LevelEvent levelEvent = BuildGeneratedEvent(
                        GetEventInfo(_selectedEventType),
                        floor,
                        i,
                        count,
                        textReadCount,
                        "decoFloor",
                        "decoCount",
                        "textReadCount");
                    _editor.decorations.Add(levelEvent);
                    created++;
                }
                return created;
            });
        }

        private static void ExecutePropagate()
        {
            CaptureInputs();
            RunTransaction("推广", delegate
            {
                int sourceFloor = GetInt("sourceFloor", 0);
                string targetFloorExpression = GetString("targetFloor", "0").Trim();
                int count = GetInt("propagateCount", 1);
                string sourceTag = GetString("sourceTag", string.Empty).Trim();
                string tagExpression = GetString("tagExpr", "a[1]").Trim();
                string angleExpression = GetString("angleExpr", "inc(0,5)").Trim();
                int textReadCount = GetTextReadCount();
                if (count <= 0)
                    throw new ArgumentException("次数必须大于 0。");
                if (tagExpression.Length == 0)
                    throw new ArgumentException("新标签表达式不能为空。");

                List<LevelEvent> templates = _editor.events
                    .Where(x => x != null &&
                        x.eventType == LevelEventType.MoveDecorations &&
                        x.floor == sourceFloor &&
                        (sourceTag.Length == 0 ||
                         string.Equals(
                            ReadDataString(x, "tag"),
                            sourceTag,
                            StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                if (templates.Count == 0)
                    throw new InvalidOperationException("源楼层没有符合条件的 MoveDecorations。");

                int created = 0;
                for (int i = 0; i < count; i++)
                {
                    int targetFloor = NumericExpression.EvaluateFloor(
                        targetFloorExpression,
                        i,
                        count);
                    string tag = EvaluateText(tagExpression, i, count, textReadCount);
                    int delta = EvaluateInt(angleExpression, i, count);

                    foreach (LevelEvent template in templates)
                    {
                        LevelEvent clone = template.Copy();
                        clone.floor = targetFloor;
                        clone["tag"] = tag;

                        int baseAngle = 0;
                        object angleObject;
                        if (clone.GetData().TryGetValue("angleOffset", out angleObject) &&
                            angleObject != null)
                        {
                            baseAngle = Convert.ToInt32(
                                angleObject,
                                CultureInfo.InvariantCulture);
                        }
                        clone["angleOffset"] = baseAngle + delta;

                        EnableField(clone, "tag");
                        EnableField(clone, "angleOffset");
                        _editor.events.Add(clone);
                        created++;
                    }
                }
                return created;
            });
        }

        private static LevelEvent BuildGeneratedEvent(
            LevelEventInfo info,
            int floor,
            int index,
            int total,
            int textReadCount,
            params string[] skipKeys)
        {
            LevelEvent levelEvent = new LevelEvent(floor, _selectedEventType, info);
            ApplyInputFields(
                levelEvent,
                info,
                index,
                total,
                textReadCount,
                skipKeys);
            return levelEvent;
        }

        private static LevelEvent CreateEditorEvent(
            int floor,
            LevelEventType eventType)
        {
            if (_addEventMethod == null)
            {
                _addEventMethod = typeof(scnEditor).GetMethod(
                    "AddEvent",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic);
            }

            if (_addEventMethod == null)
                throw new MissingMethodException("找不到 scnEditor.AddEvent。");

            _addEventMethod.Invoke(
                _editor,
                new object[] { floor, eventType });
            return _editor.events[_editor.events.Count - 1];
        }

        private static void ApplyInputFields(
            LevelEvent levelEvent,
            LevelEventInfo info,
            int index,
            int total,
            int textReadCount,
            params string[] skipKeys)
        {
            Dictionary<string, double> vectorComponents =
                new Dictionary<string, double>();

            foreach (InputRow row in _rows)
            {
                if (skipKeys.Contains(row.Key))
                    continue;

                string text = row.GetText();
                if (string.IsNullOrEmpty(text))
                    continue;

                if (row.Key.EndsWith(".x", StringComparison.OrdinalIgnoreCase) ||
                    row.Key.EndsWith(".y", StringComparison.OrdinalIgnoreCase))
                {
                    vectorComponents[row.Key] = EvaluateNumber(text, index, total);
                    continue;
                }

                ADOFAI.PropertyInfo propertyInfo;
                if (row.FilterFieldType != null)
                {
                    ApplyFilterField(levelEvent, row, text, index, total);
                    continue;
                }
                if (!info.propertiesInfo.TryGetValue(row.Key, out propertyInfo))
                    continue;

                switch (propertyInfo.type)
                {
                    case PropertyType.Int:
                        levelEvent[row.Key] = EvaluateInt(text, index, total);
                        break;
                    case PropertyType.Float:
                        levelEvent[row.Key] = (float)EvaluateNumber(text, index, total);
                        break;
                    case PropertyType.Bool:
                        levelEvent[row.Key] = bool.Parse(text.Trim());
                        break;
                    case PropertyType.String:
                    case PropertyType.LongString:
                        levelEvent[row.Key] = EvaluateText(
                            text,
                            index,
                            total,
                            textReadCount);
                        break;
                    case PropertyType.Enum:
                        levelEvent[row.Key] = Enum.Parse(propertyInfo.enumType, text);
                        break;
                    case PropertyType.Vector2:
                        levelEvent[row.Key] = ParseVector2(text);
                        break;
                    case PropertyType.Tile:
                        levelEvent[row.Key] = ParseTileNative(text, index, total);
                        break;
                    case PropertyType.File:
                        levelEvent[row.Key] = EvaluateText(
                            text,
                            index,
                            total,
                            textReadCount);
                        break;
                    case PropertyType.Color:
                        levelEvent[row.Key] = text;
                        break;
                    default:
                        levelEvent[row.Key] = JsonTokenToNative(JToken.Parse(text.Trim()));
                        break;
                }

                if (levelEvent.disabled != null &&
                    levelEvent.disabled.ContainsKey(row.Key))
                {
                    levelEvent.disabled[row.Key] = false;
                }
            }

            foreach (string componentKey in vectorComponents.Keys.ToList())
            {
                string baseKey = componentKey.Substring(0, componentKey.Length - 2);
                string xKey = baseKey + ".x";
                string yKey = baseKey + ".y";
                ADOFAI.PropertyInfo propertyInfo = info.propertiesInfo[baseKey];
                Vector2 vectorDefault = AsVector2(propertyInfo.value_default);

                double x = vectorComponents.ContainsKey(xKey)
                    ? vectorComponents[xKey]
                    : (double)vectorDefault.x;
                double y = vectorComponents.ContainsKey(yKey)
                    ? vectorComponents[yKey]
                    : (double)vectorDefault.y;
                levelEvent[baseKey] = new Vector2((float)x, (float)y);
                if (levelEvent.disabled != null &&
                    levelEvent.disabled.ContainsKey(baseKey))
                {
                    levelEvent.disabled[baseKey] = false;
                }
            }
        }

        private static Dictionary<string, object> BuildRawEvent(
            LevelEventInfo info,
            int floor,
            int index,
            params string[] skipKeys)
        {
            Dictionary<string, object> raw = new Dictionary<string, object>();
            raw["eventType"] = _selectedEventType.ToString();
            raw["floor"] = floor;
            Dictionary<string, double> vectorComponents =
                new Dictionary<string, double>();
            Dictionary<string, ADOFAI.PropertyInfo> propertyMap =
                info.propertiesInfo.ToDictionary(x => x.Key, x => x.Value);

            foreach (InputRow row in _rows)
            {
                if (skipKeys.Contains(row.Key))
                    continue;

                string text = row.GetText();
                if (string.IsNullOrEmpty(text))
                {
                    ADOFAI.PropertyInfo fallbackInfo;
                    if (propertyMap.TryGetValue(row.Key, out fallbackInfo) &&
                        fallbackInfo.value_default != null)
                    {
                        if (IsSimpleValueType(fallbackInfo.type))
                        {
                            raw[row.Key] = fallbackInfo.value_default;
                        }
                        else if (fallbackInfo.type == PropertyType.Tile)
                        {
                            raw[row.Key] = fallbackInfo.value_default == null
                                ? new List<object> { 0, "ThisTile" }
                                : TileDefaultToList(fallbackInfo.value_default);
                        }
                    }
                    continue;
                }

                if (row.Key.EndsWith(".x", StringComparison.OrdinalIgnoreCase) ||
                    row.Key.EndsWith(".y", StringComparison.OrdinalIgnoreCase))
                {
                    vectorComponents[row.Key] = EvaluateNumber(text, index);
                    continue;
                }

                object value = EvaluateField(row, text, index);
                if (value != null)
                    raw[row.Key] = value;
            }

            foreach (string componentKey in vectorComponents.Keys.ToList())
            {
                string baseKey = componentKey.Substring(0, componentKey.Length - 2);
                string xKey = baseKey + ".x";
                string yKey = baseKey + ".y";
                ADOFAI.PropertyInfo propertyInfo = info.propertiesInfo[baseKey];
                Vector2 vectorDefault = AsVector2(propertyInfo.value_default);

                double x = vectorComponents.ContainsKey(xKey)
                    ? vectorComponents[xKey]
                    : (double)vectorDefault.x;
                double y = vectorComponents.ContainsKey(yKey)
                    ? vectorComponents[yKey]
                    : (double)vectorDefault.y;
                raw[baseKey] = new List<object> { (float)x, (float)y };
            }

            foreach (KeyValuePair<string, object> pair in raw.ToList())
            {
                ADOFAI.PropertyInfo propertyInfo;
                if (!propertyMap.TryGetValue(pair.Key, out propertyInfo))
                    continue;

                if (propertyInfo.type == PropertyType.Enum)
                {
                    if (pair.Value is string)
                        continue;
                    if (pair.Value == null)
                    {
                        raw.Remove(pair.Key);
                        continue;
                    }

                    try
                    {
                        int numeric = Convert.ToInt32(
                            pair.Value,
                            CultureInfo.InvariantCulture);
                        string enumName = Enum.GetName(propertyInfo.enumType, numeric);
                        if (!string.IsNullOrEmpty(enumName))
                        {
                            raw[pair.Key] = enumName;
                            continue;
                        }
                    }
                    catch
                    {
                    }
                    raw.Remove(pair.Key);
                }
                else if (propertyInfo.type == PropertyType.Tile &&
                    !(pair.Value is IList))
                {
                    raw[pair.Key] = ParseTile(Convert.ToString(
                        pair.Value,
                        CultureInfo.InvariantCulture));
                }
            }

            List<string> nullKeys = raw
                .Where(x => x.Value == null)
                .Select(x => x.Key)
                .ToList();
            foreach (string key in nullKeys)
                raw.Remove(key);
            return raw;
        }

        private static object TileDefaultToList(object defaultValue)
        {
            if (defaultValue == null)
                return null;

            Type tupleType = defaultValue.GetType();
            System.Reflection.PropertyInfo item1 = tupleType.GetProperty("Item1");
            System.Reflection.PropertyInfo item2 = tupleType.GetProperty("Item2");
            if (item1 == null || item2 == null)
                return defaultValue;

            object first = item1.GetValue(defaultValue, null);
            object second = item2.GetValue(defaultValue, null);
            return new List<object>
            {
                first,
                second == null ? string.Empty : second.ToString()
            };
        }

        private static bool IsSimpleValueType(PropertyType type)
        {
            return type == PropertyType.Int ||
                type == PropertyType.Float ||
                type == PropertyType.Bool ||
                type == PropertyType.String ||
                type == PropertyType.LongString ||
                type == PropertyType.Enum ||
                type == PropertyType.File ||
                type == PropertyType.Color;
        }

        private static void ExecuteMove()
        {
            CaptureInputs();
            RunTransaction("移动", delegate
            {
                int start = GetInt("rangeStart", 0);
                int end = GetInt("rangeEnd", 0);
                string operation = GetString("operation", "+0");
                List<LevelEvent> matches = FindMatches(start, end);
                for (int index = 0; index < matches.Count; index++)
                {
                    LevelEvent levelEvent = matches[index];
                    levelEvent.floor = (int)EvaluateAdjust(
                        operation,
                        index,
                        matches.Count,
                        levelEvent.floor);
                }
                return matches.Count;
            });
        }

        private static void ExecuteParamAdjust()
        {
            CaptureInputs();
            RunTransaction("参数调整", delegate
            {
                int start = GetInt("rangeStart", 0);
                int end = GetInt("rangeEnd", 0);
                string operation = GetString("operation", "+0");
                List<LevelEvent> matches = FindMatches(start, end);

                LevelEventInfo info = GetEventInfo(_selectedEventType);
                bool isVectorComponent =
                    _selectedParameter.EndsWith(".x", StringComparison.OrdinalIgnoreCase) ||
                    _selectedParameter.EndsWith(".y", StringComparison.OrdinalIgnoreCase);
                string baseKey = isVectorComponent
                    ? _selectedParameter.Substring(0, _selectedParameter.Length - 2)
                    : _selectedParameter;
                ADOFAI.PropertyInfo propertyInfo = info.propertiesInfo[baseKey];

                for (int index = 0; index < matches.Count; index++)
                {
                    LevelEvent levelEvent = matches[index];
                    if (isVectorComponent)
                    {
                        object vectorObject;
                        if (!levelEvent.GetData().TryGetValue(baseKey, out vectorObject) ||
                            !(vectorObject is Vector2))
                        {
                            vectorObject = AsVector2(propertyInfo.value_default);
                        }

                        Vector2 vector = (Vector2)vectorObject;
                        bool isX = _selectedParameter.EndsWith(
                            ".x",
                            StringComparison.OrdinalIgnoreCase);
                        float component = isX ? vector.x : vector.y;
                        float updated = (float)EvaluateAdjust(
                            operation,
                            index,
                            matches.Count,
                            component);
                        levelEvent[baseKey] = isX
                            ? new Vector2(updated, vector.y)
                            : new Vector2(vector.x, updated);
                    }
                    else
                    {
                        object current;
                        if (!levelEvent.GetData().TryGetValue(_selectedParameter, out current) ||
                            current == null)
                        {
                            current = propertyInfo.value_default;
                        }

                        object updated = propertyInfo.type == PropertyType.Int
                            ? (object)(int)EvaluateAdjust(
                                operation,
                                index,
                                matches.Count,
                                Convert.ToInt32(current, CultureInfo.InvariantCulture))
                            : (object)(float)EvaluateAdjust(
                                operation,
                                index,
                                matches.Count,
                                Convert.ToSingle(current, CultureInfo.InvariantCulture));
                        levelEvent[_selectedParameter] = updated;
                    }
                }
                return matches.Count;
            });
        }

        private static void ExecuteDecorationAdjust()
        {
            CaptureInputs();
            RunTransaction("调整装饰", delegate
            {
                int floor = GetInt("decoAdjustFloor", 0);
                int textReadCount = GetTextReadCount();
                List<LevelEvent> matches = _editor.decorations
                    .Where(x => x != null &&
                        x.eventType == _selectedEventType &&
                        x.floor == floor)
                    .ToList();
                if (matches.Count == 0)
                    throw new InvalidOperationException("该楼层没有所选类型的装饰。");

                LevelEventInfo info = GetEventInfo(_selectedEventType);
                for (int index = 0; index < matches.Count; index++)
                {
                    ApplyAdjustmentFields(
                        matches[index],
                        info,
                        index,
                        matches.Count,
                        textReadCount);
                }
                return matches.Count;
            });
        }

        private static void ApplyAdjustmentFields(
            LevelEvent levelEvent,
            LevelEventInfo info,
            int index,
            int total,
            int textReadCount)
        {
            Dictionary<string, string> vectorExpressions =
                new Dictionary<string, string>();

            foreach (InputRow row in _rows)
            {
                if (row.Key == "decoAdjustFloor" || row.Key == "textReadCount")
                    continue;

                string text = row.GetText();
                if (string.IsNullOrEmpty(text))
                    continue;

                if (row.Key.EndsWith(".x", StringComparison.OrdinalIgnoreCase) ||
                    row.Key.EndsWith(".y", StringComparison.OrdinalIgnoreCase))
                {
                    vectorExpressions[row.Key] = text;
                    continue;
                }

                ADOFAI.PropertyInfo propertyInfo;
                if (!info.propertiesInfo.TryGetValue(row.Key, out propertyInfo))
                    continue;

                object current;
                if (!levelEvent.GetData().TryGetValue(row.Key, out current) ||
                    current == null)
                {
                    current = propertyInfo.value_default;
                }

                switch (propertyInfo.type)
                {
                    case PropertyType.Int:
                        levelEvent[row.Key] = (int)EvaluateNumber(
                            text,
                            index,
                            total,
                            Convert.ToDouble(current, CultureInfo.InvariantCulture));
                        break;
                    case PropertyType.Float:
                        levelEvent[row.Key] = (float)EvaluateNumber(
                            text,
                            index,
                            total,
                            Convert.ToDouble(current, CultureInfo.InvariantCulture));
                        break;
                    case PropertyType.Bool:
                        levelEvent[row.Key] = bool.Parse(text.Trim());
                        break;
                    case PropertyType.String:
                    case PropertyType.LongString:
                        levelEvent[row.Key] = EvaluateText(
                            text,
                            index,
                            total,
                            textReadCount);
                        break;
                    case PropertyType.Enum:
                        levelEvent[row.Key] = Enum.Parse(propertyInfo.enumType, text);
                        break;
                    case PropertyType.Vector2:
                        levelEvent[row.Key] = ParseVector2(text);
                        break;
                    case PropertyType.Tile:
                        levelEvent[row.Key] = ParseTileNative(text, index, total);
                        break;
                    case PropertyType.File:
                        levelEvent[row.Key] = EvaluateText(
                            text,
                            index,
                            total,
                            textReadCount);
                        break;
                    case PropertyType.Color:
                        levelEvent[row.Key] = text;
                        break;
                    default:
                        levelEvent[row.Key] = JsonTokenToNative(JToken.Parse(text.Trim()));
                        break;
                }
                EnableField(levelEvent, row.Key);
            }

            foreach (string componentKey in vectorExpressions.Keys.ToList())
            {
                string baseKey = componentKey.Substring(0, componentKey.Length - 2);
                ADOFAI.PropertyInfo propertyInfo = info.propertiesInfo[baseKey];
                Vector2 vector = AsVector2(propertyInfo.value_default);
                object currentObject;
                if (levelEvent.GetData().TryGetValue(baseKey, out currentObject) &&
                    currentObject is Vector2)
                {
                    vector = (Vector2)currentObject;
                }
                string xKey = baseKey + ".x";
                string yKey = baseKey + ".y";
                string expression;
                double x = vector.x;
                if (vectorExpressions.TryGetValue(xKey, out expression))
                    x = EvaluateNumber(expression, index, total, vector.x);
                double y = vector.y;
                if (vectorExpressions.TryGetValue(yKey, out expression))
                    y = EvaluateNumber(expression, index, total, vector.y);
                levelEvent[baseKey] = new Vector2((float)x, (float)y);
                EnableField(levelEvent, baseKey);
            }
        }

        private static void ExecuteDelete()
        {
            CaptureInputs();
            RunTransaction("删除", delegate
            {
                int start = GetInt("rangeStart", 0);
                int end = GetInt("rangeEnd", 0);
                List<LevelEvent> matches = FindMatches(start, end);
                foreach (LevelEvent levelEvent in matches)
                    _editor.events.Remove(levelEvent);
                return matches.Count;
            });
        }

        private static void RunTransaction(string label, Func<int> operation)
        {
            try
            {
                if (_editor == null)
                    throw new InvalidOperationException("当前不在关卡编辑器中。");
                int changed = EditorEventTools.ApplyTransaction(_editor, operation);
                EditorIntegration.ReportStatus(label + "完成：" + changed + " 个事件。");
            }
            catch (Exception exception)
            {
                EditorIntegration.ReportStatus(label + "失败: " + exception.Message);
                EditorIntegration.ReportException(exception);
            }
        }

        private static List<LevelEvent> FindMatches(int start, int end)
        {
            if (start > end)
                throw new ArgumentException("起始楼层不能大于结束楼层。");
            return _editor.events
                .Where(x => x != null &&
                    x.eventType == _selectedEventType &&
                    x.floor >= start &&
                    x.floor <= end)
                .ToList();
        }

        private static object EvaluateField(InputRow row, string text, int index)
        {
            switch (row.PropertyType)
            {
                case PropertyType.Int:
                    return EvaluateInt(text, index);
                case PropertyType.Float:
                    return (float)EvaluateNumber(text, index);
                case PropertyType.Bool:
                    return bool.Parse(text.Trim());
                case PropertyType.String:
                case PropertyType.LongString:
                    return EvaluateText(text, index);
                case PropertyType.Enum:
                case PropertyType.File:
                case PropertyType.Color:
                    return text;
                case PropertyType.Vector2:
                    Vector2 vector = ParseVector2(text);
                    return new List<object> { vector.x, vector.y };
                case PropertyType.Tile:
                    return ParseTile(text);
                default:
                    string trimmed = text.Trim();
                    if (trimmed.Length == 0)
                        return null;
                    return JsonTokenToNative(JToken.Parse(trimmed));
            }
        }

        private static object JsonTokenToNative(JToken token)
        {
            JObject jObject = token as JObject;
            if (jObject != null)
            {
                Dictionary<string, object> dictionary = new Dictionary<string, object>();
                foreach (KeyValuePair<string, JToken> pair in jObject)
                    dictionary[pair.Key] = JsonTokenToNative(pair.Value);
                return dictionary;
            }

            JArray jArray = token as JArray;
            if (jArray != null)
            {
                List<object> list = new List<object>();
                foreach (JToken item in jArray)
                    list.Add(JsonTokenToNative(item));
                return list;
            }

            JValue jValue = token as JValue;
            if (jValue != null)
                return jValue.Value;
            return token.ToString();
        }

        private static object ParseTile(string text)
        {
            string trimmed = text.Trim();
            if (trimmed.Length == 0)
                return null;

            if (trimmed[0] == '[')
                return JsonTokenToNative(JToken.Parse(trimmed));

            int first;
            if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out first))
                return new List<object> { first, "ThisTile" };

            string[] parts = trimmed.Split(',');
            if (parts.Length != 2)
                throw new ArgumentException("Tile 字段格式应为 数字,锚点类型。");

            int offset;
            if (!int.TryParse(parts[0].Trim(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out offset))
            {
                throw new ArgumentException("Tile 字段第一个值必须是整数。");
            }
            return new List<object> { offset, parts[1].Trim() };
        }

        private static object ParseTileNative(string text)
        {
            object parsed = ParseTile(text);
            List<object> list = parsed as List<object>;
            if (list == null || list.Count != 2)
                throw new ArgumentException("Tile 字段格式无效。");

            int offset = Convert.ToInt32(list[0], CultureInfo.InvariantCulture);
            string anchor = Convert.ToString(list[1], CultureInfo.InvariantCulture);
            TileRelativeTo relativeTo =
                (TileRelativeTo)Enum.Parse(typeof(TileRelativeTo), anchor);
            return Tuple.Create(offset, relativeTo);
        }

        private static object ParseTileNative(string text, int index)
        {
            return ParseTileNative(text, index, 0);
        }

        private static object ParseTileNative(string text, int index, int total)
        {
            try
            {
                int offset = EvaluateInt(text, index, total);
                TileRelativeTo relativeTo =
                    (TileRelativeTo)Enum.Parse(typeof(TileRelativeTo), "ThisTile");
                return Tuple.Create(offset, relativeTo);
            }
            catch
            {
                return ParseTileNative(text);
            }
        }

        private static string EvaluateText(string text, int index)
        {
            return EvaluateText(text, index, 0, 1);
        }

        private static string EvaluateText(string text, int index, int total)
        {
            return EvaluateText(text, index, total, 1);
        }

        private static string EvaluateText(
            string text,
            int index,
            int total,
            int readCount)
        {
            return TextTemplate.Expand(text, index, total, readCount);
        }

        private static string DescribeRaw(Dictionary<string, object> raw)
        {
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, object> pair in raw)
            {
                parts.Add(pair.Key + "=" + DescribeValue(pair.Value));
            }
            return string.Join(" | ", parts.ToArray());
        }

        private static string DescribeValue(object value)
        {
            if (value == null)
                return "null";
            if (value is Vector2)
            {
                Vector2 vector = (Vector2)value;
                return "Vector2(" + vector.x + "," + vector.y + ")";
            }
            if (value is IDictionary)
                return "{...}";
            if (value is IEnumerable && !(value is string))
                return "[...]";
            return value.ToString();
        }

        private static int EvaluateInt(string expression, int index)
        {
            return (int)EvaluateNumber(expression, index, 0, 0);
        }

        private static int EvaluateInt(string expression, int index, int total)
        {
            return (int)EvaluateNumber(expression, index, total, 0);
        }

        private static double EvaluateNumber(string expression, int index)
        {
            return NumericExpression.Evaluate(expression, index, 0, 0);
        }

        private static double EvaluateNumber(string expression, int index, int total)
        {
            return NumericExpression.Evaluate(expression, index, total, 0);
        }

        private static double EvaluateNumber(
            string expression,
            int index,
            int total,
            double current)
        {
            return NumericExpression.Evaluate(expression, index, total, current);
        }

        private static double EvaluateAdjust(
            string expression,
            int index,
            int total,
            double current)
        {
            string trimmed = expression.Trim();
            if (trimmed.Length >= 2)
            {
                char operation = trimmed[0];
                if (operation == '+' || operation == '-' ||
                    operation == '*' || operation == '/')
                {
                    double operand;
                    if (double.TryParse(
                        trimmed.Substring(1).Trim(),
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out operand))
                    {
                        switch (operation)
                        {
                            case '+':
                                return current + operand;
                            case '-':
                                return current - operand;
                            case '*':
                                return current * operand;
                            case '/':
                                return current / operand;
                        }
                    }
                }
            }

            return NumericExpression.Evaluate(expression, index, total, current);
        }

        private static Vector2 ParseVector2(string text)
        {
            string trimmed = text.Trim().Trim('[', ']', '(', ')');
            string[] parts = trimmed.Split(',');
            if (parts.Length != 2)
                throw new ArgumentException("Vector2 字段需要填写 x,y 两个数字。");
            return new Vector2(
                float.Parse(parts[0].Trim(), CultureInfo.InvariantCulture),
                float.Parse(parts[1].Trim(), CultureInfo.InvariantCulture));
        }

        private static void AddRangeInputs()
        {
            int maxFloor = _editor != null ? Math.Max(0, _editor.floors.Count - 1) : 0;
            AddInputRow(
                "rangeStart",
                L("起始楼层", "Start floor"),
                Saved("rangeStart", "0"),
                PropertyType.Int);
            AddInputRow(
                "rangeEnd",
                L("结束楼层", "End floor"),
                Saved("rangeEnd", maxFloor.ToString(CultureInfo.InvariantCulture)),
                PropertyType.Int);
        }

        private static void AddBackButton(PanelMode target, string label)
        {
            AddButton(label, delegate { Goto(target); });
        }

        private static void Goto(PanelMode mode)
        {
            _mode = mode;
            Rebuild();
        }

        private static void AddHeader(string text)
        {
            ADOFAI.Property row = CreateRow(string.Empty);
            if (row.label != null)
                row.label.text = text;
            if (row.controlContainer != null)
                row.controlContainer.gameObject.SetActive(false);
        }

        private static void AddNote(string text)
        {
            ADOFAI.Property row = CreateRow(string.Empty);
            if (row.label != null)
                row.label.text = text;
            if (row.controlContainer != null)
                row.controlContainer.gameObject.SetActive(false);
        }

        private static InputRow AddInputRow(string key, string label, string value, PropertyType type)
        {
            ADOFAI.Property row = CreateRow(label);
            if (row.controlContainer == null)
            {
                EditorIntegration.ReportStatus("属性行缺少控制容器: " + key);
                return null;
            }
            GameObject controlObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_controlText);
            controlObject.transform.SetParent(row.controlContainer, false);

            PropertyControl_Text control =
                controlObject.GetComponent<PropertyControl_Text>();
            if (control.inputField != null)
                control.inputField.text = value ?? string.Empty;
            InputRow inputRow = new InputRow(key, control.inputField, type);
            _rows.Add(inputRow);
            return inputRow;
        }

        private static void AddFileInputRow(
            string key,
            string label,
            string value,
            FileType fileType)
        {
            ADOFAI.Property row = CreateRow(label);
            if (row.controlContainer == null)
            {
                EditorIntegration.ReportStatus("文件行缺少控制容器: " + key);
                return;
            }

            GameObject inputObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_controlText);
            inputObject.transform.SetParent(row.controlContainer, false);
            PropertyControl_Text inputControl =
                inputObject.GetComponent<PropertyControl_Text>();
            if (inputControl.inputField != null)
                inputControl.inputField.text = value ?? string.Empty;

            GameObject buttonObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_controlExport);
            buttonObject.transform.SetParent(row.controlContainer, false);
            PropertyControl_Export browseControl =
                buttonObject.GetComponent<PropertyControl_Export>();
            if (browseControl.exportButton != null)
            {
                browseControl.exportButton.onClick.RemoveAllListeners();
                browseControl.exportButton.onClick.AddListener(delegate
                {
                    string picked = ShowFilePicker(inputControl.inputField.text, fileType);
                    if (!string.IsNullOrEmpty(picked) && inputControl.inputField != null)
                        inputControl.inputField.text = picked;
                });
            }
            if (browseControl.buttonText != null)
                browseControl.buttonText.text = L("打开", "Open");

            _rows.Add(new InputRow(key, inputControl.inputField, PropertyType.String));
        }

        private static void AddFontInputRow(
            string key,
            string label,
            string value)
        {
            ADOFAI.Property row = CreateRow(label);
            if (row.controlContainer == null)
            {
                EditorIntegration.ReportStatus("字体行缺少控制容器: " + key);
                return;
            }

            GameObject inputObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_controlText);
            inputObject.transform.SetParent(row.controlContainer, false);
            PropertyControl_Text inputControl =
                inputObject.GetComponent<PropertyControl_Text>();
            if (inputControl.inputField != null)
                inputControl.inputField.text = value ?? string.Empty;

            GameObject buttonObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_controlExport);
            buttonObject.transform.SetParent(row.controlContainer, false);
            PropertyControl_Export browseControl =
                buttonObject.GetComponent<PropertyControl_Export>();
            if (browseControl.exportButton != null)
            {
                browseControl.exportButton.onClick.RemoveAllListeners();
                browseControl.exportButton.onClick.AddListener(delegate
                {
                    string picked = RDEditorUtils.ShowFileSelector(
                        L("选择歌词字体", "Choose lyric font"),
                        L("字体文件", "Font file"),
                        new[] { "ttf", "otf", "ttc" },
                        L("请先保存关卡，再选择字体。", "Save the level before choosing a font."),
                        -1L);
                    if (!string.IsNullOrEmpty(picked) && inputControl.inputField != null)
                        inputControl.inputField.text = picked;
                });
            }
            if (browseControl.buttonText != null)
                browseControl.buttonText.text = L("选择", "Choose");

            _rows.Add(new InputRow(key, inputControl.inputField, PropertyType.String));
        }

        private static void AddEaseInputRow(string key, string label, string value)
        {
            LevelEventInfo info = GetEventInfo(LevelEventType.MoveDecorations);
            ADOFAI.PropertyInfo easeInfo;
            if (info == null || info.propertiesInfo == null ||
                !info.propertiesInfo.TryGetValue("ease", out easeInfo) ||
                easeInfo == null)
            {
                EditorIntegration.ReportStatus("无法读取移动装饰的原生缓速选项: " + key);
                return;
            }
            AddEnumInputRow(key, label, value, easeInfo);
        }

        private static void AddEnumInputRow(
            string key,
            string label,
            string value,
            ADOFAI.PropertyInfo propertyInfo)
        {
            ADOFAI.Property row = CreateRow(label);
            if (row.controlContainer == null)
            {
                EditorIntegration.ReportStatus("枚举行缺少控制容器: " + key);
                return;
            }

            GameObject controlObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_controlToggle);
            controlObject.transform.SetParent(row.controlContainer, false);
            PropertyControl_Toggle control =
                controlObject.GetComponent<PropertyControl_Toggle>();
            if (control == null)
            {
                EditorIntegration.ReportStatus("枚举下拉控件缺失: " + key);
                return;
            }

            // Always clone the native metadata: the clone keeps enumType for
            // parsing, while stringDropdown forces the native toggle control
            // to use its searchable dropdown instead of a two/three-button
            // group. The game's own metadata object is never modified.
            System.Reflection.MethodInfo cloneMethod = typeof(ADOFAI.PropertyInfo)
                .GetMethod("MemberwiseClone",
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic);
            ADOFAI.PropertyInfo displayInfo = cloneMethod == null
                ? propertyInfo
                : (ADOFAI.PropertyInfo)cloneMethod.Invoke(propertyInfo, null);
            displayInfo.stringDropdown = true;
            control.propertyInfo = displayInfo;
            control.propertiesPanel = _panel;
            control.propertyTransform = control.GetComponent<RectTransform>();
            bool isFilter = _selectedEventType == LevelEventType.SetFilterAdvanced &&
                key == "filter";
            List<string> names;
            List<string> customLabels = null;
            string enumTypeString = "EventStudioEnum";
            if (isFilter)
            {
                names = new List<string>();
                customLabels = new List<string>();
                foreach (Type filterType in typeof(CameraFilterPack_AAA_SuperComputer)
                    .Assembly.GetTypes())
                {
                    if (!filterType.Name.StartsWith("CameraFilterPack_", StringComparison.Ordinal))
                        continue;
                    string fullName = filterType.ToString();
                    if (ffxSetFilterAdvancedPlus.blacklistedFilterKeywords.Any(
                        keyword => fullName.Contains(keyword)))
                    {
                        continue;
                    }
                    names.Add(fullName);
                    string shortName = filterType.Name.Replace("CameraFilterPack_", string.Empty);
                    customLabels.Add(shortName.Replace('_', ' '));
                }
                enumTypeString = "CameraFilterPack";
            }
            else
            {
                names = propertyInfo.enumType == null
                    ? new List<string>()
                    : Enum.GetNames(propertyInfo.enumType)
                        .Where(x => !string.IsNullOrEmpty(x))
                        .Where(x => !string.Equals(x, "Unset", StringComparison.OrdinalIgnoreCase))
                        .Where(x => !x.StartsWith("INTERNAL_", StringComparison.OrdinalIgnoreCase))
                        .Distinct()
                        .ToList();
            }
            // Generic dropdown fallback: never depend on a specific enum type
            // name, localization key or ease item prefab. Raw enum names are
            // always visible and are exactly what Enum.Parse expects.
            control.EnumSetup(
                enumTypeString,
                names,
                false,
                customLabels,
                displayInfo.browsable);
            control.Setup(true);

            TweakableDropdown dropdown = control.dropdown;
            if (dropdown != null)
            {
                // Do not let the native inspector callback write to the game's
                // currently selected event. TweakableDropdown.SelectItem already
                // updates its own selection and displayed text.
                dropdown.onValueChanged = null;
                TweakableDropdownItem match = string.IsNullOrEmpty(value)
                    ? null
                    : dropdown.items.FirstOrDefault(
                        item => item != null &&
                            string.Equals(item.value, value, StringComparison.OrdinalIgnoreCase));
                // Native events initialise every property from value_default.
                // Explicitly select it when no saved/inspector value exists (or
                // the saved value is not one of the options), so the dropdown
                // never sits on an empty placeholder. Fall back to the first
                // real option when the game has no usable default.
                if (match == null && propertyInfo.value_default != null)
                {
                    object rawDefault = propertyInfo.value_default;
                    string defaultText = rawDefault is string
                        ? (string)rawDefault
                        : (propertyInfo.enumType != null
                            ? Enum.GetName(propertyInfo.enumType, rawDefault)
                            : rawDefault.ToString());
                    if (!string.IsNullOrEmpty(defaultText))
                    {
                        match = dropdown.items.FirstOrDefault(
                            item => item != null &&
                                string.Equals(item.value, defaultText, StringComparison.OrdinalIgnoreCase));
                    }
                }
                if (match == null && names.Count > 0)
                {
                    string first = names[0];
                    match = dropdown.items.FirstOrDefault(
                        item => item != null &&
                            string.Equals(item.value, first, StringComparison.OrdinalIgnoreCase));
                }
                dropdown.SelectItem(match);
                if (_selectedEventType == LevelEventType.SetFilterAdvanced &&
                    key == "filter")
                {
                    // The reflected parameter rows depend on this choice.
                    // Rebuild on the next frame: destroying the dropdown from
                    // inside its own value-changed callback would interrupt
                    // TweakableDropdown.UpdateInputFieldText.
                    dropdown.onValueChanged = delegate
                    {
                        if (_editor != null)
                            _editor.StartCoroutine(RebuildAfterFilterChange());
                    };
                }
            }

            TMP_InputField enumInput =
                dropdown == null ? null : dropdown.inputField;
            _rows.Add(new InputRow(
                key,
                enumInput,
                PropertyType.Enum,
                delegate
                {
                    if (dropdown != null &&
                        dropdown.selectedItem != null &&
                        (dropdown.noItem == null || dropdown.selectedItem != dropdown.noItem) &&
                        !string.IsNullOrEmpty(dropdown.selectedItem.value))
                    {
                        return dropdown.selectedItem.value;
                    }
                    return string.Empty;
                }));
        }

        private static IEnumerator RebuildAfterFilterChange()
        {
            yield return null;
            if (_mode == PanelMode.GenerateForm &&
                _selectedEventType == LevelEventType.SetFilterAdvanced)
            {
                Rebuild();
            }
        }

        private static string FilterKey(System.Reflection.FieldInfo field)
        {
            return "filter_" + field.Name;
        }

        private static string PropertyLabelText(string fieldName)
        {
            return (fieldName ?? string.Empty).Replace('_', ' ');
        }

        private static Type ResolveFilterType(string filterName)
        {
            string name = (filterName ?? string.Empty).Trim();
            if (name.Length == 0)
                return null;
            Type type = Type.GetType(name + ", Assembly-CSharp-firstpass", false);
            if (type != null)
                return type;
            foreach (System.Reflection.Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(name, false);
                if (type != null)
                    return type;
            }
            return null;
        }

        private static bool IsSupportedFilterField(Type type)
        {
            return type == typeof(int) || type == typeof(float) ||
                type == typeof(Color) || type == typeof(Vector2);
        }

        private static string FormatFilterDefault(object value, Type type, string fieldName)
        {
            if (value == null)
                return string.Empty;
            if (type == typeof(int))
                return Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            if (type == typeof(float))
            {
                // The native inspector displays non-rotation floats as
                // percentages (for example 1 becomes 100), while rotation
                // fields stay in degrees. Store the same display-domain value.
                float number = Convert.ToSingle(value, CultureInfo.InvariantCulture);
                if ((fieldName ?? string.Empty).IndexOf(
                    "rotation", StringComparison.OrdinalIgnoreCase) < 0)
                    number *= 100f;
                return number.ToString("R", CultureInfo.InvariantCulture);
            }
            if (type == typeof(Color))
                return ColorUtility.ToHtmlStringRGBA((Color)value);
            if (type == typeof(Vector2))
            {
                Vector2 vector = (Vector2)value;
                return vector.x.ToString("R", CultureInfo.InvariantCulture) + "," +
                    vector.y.ToString("R", CultureInfo.InvariantCulture);
            }
            return string.Empty;
        }

        private static void AddFilterPropertyInputs()
        {
            InputRow filterRow = _rows.FirstOrDefault(x => x.Key == "filter");
            string filterName = filterRow == null ? string.Empty : filterRow.GetText();
            Type filterType = ResolveFilterType(filterName);
            if (filterType == null)
            {
                AddNote(L(
                    "未能识别所选滤镜的参数类型；请确认滤镜名称正确，筛选后重新选择。",
                    "The selected filter type could not be resolved; check its name and choose it from the dropdown."));
                return;
            }

            System.Reflection.FieldInfo[] fields = filterType.GetFields(
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (fields.Length == 0)
            {
                AddNote(L("该滤镜没有可调整的参数。", "This filter exposes no adjustable parameters."));
                return;
            }

            AddNote(L(
                "高级滤镜参数（支持表达式，按生成序号计算）",
                "Advanced filter parameters (expressions evaluated per index)"));
            object defaults;
            try
            {
                defaults = Activator.CreateInstance(filterType);
            }
            catch
            {
                defaults = null;
            }

            foreach (System.Reflection.FieldInfo field in fields)
            {
                if (!field.IsPublic || field.IsStatic || !IsSupportedFilterField(field.FieldType))
                    continue;
                string key = FilterKey(field);
                string defaultText = FormatFilterDefault(
                    defaults == null ? null : field.GetValue(defaults),
                    field.FieldType,
                    field.Name);
                PropertyType rowType = field.FieldType == typeof(int)
                    ? PropertyType.Int
                    : field.FieldType == typeof(Color)
                        ? PropertyType.Color
                        : field.FieldType == typeof(Vector2)
                            ? PropertyType.Vector2
                            : PropertyType.Float;
                InputRow row = AddInputRow(key, PropertyLabelText(field.Name), Saved(key, defaultText), rowType);
                if (row != null)
                    row.FilterFieldType = field.FieldType;
            }
        }

        private static void ApplyFilterField(
            LevelEvent levelEvent,
            InputRow row,
            string text,
            int index,
            int total)
        {
            Type type = row.FilterFieldType;
            if (type == typeof(int))
            {
                levelEvent[row.Key] = (int)EvaluateNumber(text, index, total);
            }
            else if (type == typeof(float))
            {
                levelEvent[row.Key] = (float)EvaluateNumber(text, index, total);
            }
            else if (type == typeof(Color))
            {
                // Native Color fields store RGBA hex strings in event data.
                levelEvent[row.Key] = EvaluateText(text, index, total, 1).Trim().TrimStart('#');
            }
            else if (type == typeof(Vector2))
            {
                string trimmed = text.Trim().Trim('[', ']', '(', ')');
                string[] parts = trimmed.Split(',');
                if (parts.Length != 2)
                    throw new ArgumentException("高级滤镜的 Vector2 参数需要填写 x,y 两个值。");
                levelEvent[row.Key] = new Vector2(
                    (float)EvaluateNumber(parts[0].Trim(), index, total),
                    (float)EvaluateNumber(parts[1].Trim(), index, total));
            }
        }

        private static void AddColorInputRow(
            string key,
            string label,
            string value,
            ADOFAI.PropertyInfo propertyInfo)
        {
            ADOFAI.Property row = CreateRow(label);
            if (row.controlContainer == null)
            {
                EditorIntegration.ReportStatus("颜色行缺少控制容器: " + key);
                return;
            }

            GameObject controlObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_controlColor);
            controlObject.transform.SetParent(row.controlContainer, false);
            PropertyControl_Color control =
                controlObject.GetComponent<PropertyControl_Color>();
            if (control == null)
            {
                EditorIntegration.ReportStatus("颜色控件缺失: " + key);
                return;
            }

            control.propertyInfo = propertyInfo;
            control.propertiesPanel = _panel;
            control.propertyTransform = control.GetComponent<RectTransform>();
            control.Setup(true);
            if (!string.IsNullOrEmpty(value))
                control.text = value;

            TMP_InputField colorInput =
                control.colorField == null ? null : control.colorField.field;
            _rows.Add(new InputRow(
                key,
                colorInput,
                PropertyType.Color,
                delegate
                {
                    return control.text ?? string.Empty;
                }));
        }

        private static string ShowFilePicker(string current, FileType fileType)
        {
            if (fileType == FileType.Audio)
                return RDEditorUtils.ShowFileSelectorForAudio(current, 0);
            if (fileType == FileType.Video)
                return RDEditorUtils.ShowFileSelectorForVideo(current, 0);
            return RDEditorUtils.ShowFileSelectorForImage(current, 0);
        }

        private static void AddButton(string label, UnityAction action)
        {
            ADOFAI.Property row = CreateRow(string.Empty);
            if (row.controlContainer == null)
            {
                EditorIntegration.ReportStatus("按钮行缺少控制容器: " + label);
                return;
            }
            GameObject controlObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_controlExport);
            controlObject.transform.SetParent(row.controlContainer, false);

            PropertyControl_Export control =
                controlObject.GetComponent<PropertyControl_Export>();
            if (control.exportButton != null)
            {
                control.exportButton.onClick.RemoveAllListeners();
                control.exportButton.onClick.AddListener(action);
            }
            if (control.buttonText != null)
                control.buttonText.text = label;
        }

        private static ADOFAI.Property CreateRow(string labelText)
        {
            GameObject rowObject = UnityEngine.Object.Instantiate(
                RDConstants.data.prefab_property);
            rowObject.transform.SetParent(_panel.content, false);
            ADOFAI.Property row = rowObject.GetComponent<ADOFAI.Property>();
            if (row.label != null)
                row.label.text = labelText ?? string.Empty;

            if (row.helpButton != null)
                row.helpButton.gameObject.SetActive(false);
            if (row.randomButton != null)
                row.randomButton.gameObject.SetActive(false);
            if (row.enabledButton != null)
                row.enabledButton.gameObject.SetActive(false);
            return row;
        }

        private static void ClearContent()
        {
            if (_panel == null || _panel.content == null)
                return;
            while (_panel.content.childCount > 0)
            {
                Transform child = _panel.content.GetChild(0);
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void CaptureInputs()
        {
            foreach (InputRow row in _rows)
            {
                _saved[_formKey + ":" + row.Key] = row.GetText();
            }
        }

        private static string Saved(string key, string fallback)
        {
            string stored;
            if (_saved.TryGetValue(_formKey + ":" + key, out stored))
                return stored;
            return fallback;
        }

        private static string GetString(string key, string fallback)
        {
            InputRow row = _rows.FirstOrDefault(x => x.Key == key);
            return row == null ? fallback : row.GetText();
        }

        private static string ReadDataString(LevelEvent levelEvent, string key)
        {
            object value;
            if (levelEvent.GetData().TryGetValue(key, out value) && value != null)
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            return string.Empty;
        }

        private static void EnableField(LevelEvent levelEvent, string key)
        {
            if (levelEvent.disabled != null &&
                levelEvent.disabled.ContainsKey(key))
            {
                levelEvent.disabled[key] = false;
            }
        }

        private static string L(string chinese, string english)
        {
            return Localization.T(chinese, english);
        }

        private static int GetInt(string key, int fallback)
        {
            int value;
            if (!int.TryParse(GetString(key, string.Empty), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out value))
            {
                throw new ArgumentException(key + " 必须是整数。");
            }
            return value;
        }

        private static int GetTextReadCount()
        {
            int value;
            if (!int.TryParse(
                GetString("textReadCount", "1"),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out value))
            {
                return 1;
            }
            return Math.Max(0, value);
        }

        private static LevelEventInfo GetEventInfo(LevelEventType eventType)
        {
            string key = eventType.ToString();
            LevelEventInfo info;
            if (GCS.levelEventsInfo == null ||
                !GCS.levelEventsInfo.TryGetValue(key, out info))
            {
                throw new InvalidOperationException("找不到事件参数表: " + key);
            }
            return info;
        }

        private static string EventTitle(LevelEventType eventType)
        {
            return Localization.EventTitle(eventType);
        }

        private static string PropertyLabel(ADOFAI.PropertyInfo propertyInfo)
        {
            return Localization.PropertyLabel(propertyInfo.levelEventInfo, propertyInfo);
        }

        private static Vector2 AsVector2(object value)
        {
            if (value is Vector2)
                return (Vector2)value;

            string text = value == null ? "NaN,NaN" : value.ToString();
            try
            {
                return ParseVector2(text);
            }
            catch
            {
                return new Vector2(float.NaN, float.NaN);
            }
        }

        private static string DefaultText(ADOFAI.PropertyInfo propertyInfo)
        {
            object value = propertyInfo.value_default;
            if (value == null)
                return string.Empty;
            if (value is string)
                return (string)value;
            if (value is bool)
                return ((bool)value) ? "true" : "false";
            if (value is float)
                return ((float)value).ToString(CultureInfo.InvariantCulture);
            if (value is double)
                return ((double)value).ToString(CultureInfo.InvariantCulture);
            if (value is int)
                return ((int)value).ToString(CultureInfo.InvariantCulture);
            if (value is Vector2)
            {
                Vector2 vector = (Vector2)value;
                return vector.x.ToString(CultureInfo.InvariantCulture) + "," +
                    vector.y.ToString(CultureInfo.InvariantCulture);
            }
            if (value is Enum)
                return value.ToString();
            return JsonConvert.SerializeObject(value);
        }
    }
}
