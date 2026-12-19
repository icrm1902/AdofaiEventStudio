# ADOFAI 事件工坊（AdofaiEventStudio）

[![Release](https://img.shields.io/github/v/release/ICRM1902/AdofaiEventStudio?label=release)](https://github.com/ICRM1902/AdofaiEventStudio/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20.NET%20Framework%204.8-lightgrey)

一个用于 **A Dance of Fire and Ice** 关卡编辑器的批量事件工具，以 [Unity Mod Manager](https://www.nexusmods.com/site/mods/21) 模组的形式加载。在编辑器左侧的「事件工坊」页签中批量生成、复制、调整和删除事件与装饰，用表达式批量计算参数；1.1 起还支持文字与图片歌词动画。

> 作者：橚 ｜ 当前版本：1.1 ｜ 许可证：MIT

完整操作手册见 [docs/操作手册.md](docs/操作手册.md)。

## 当前版本

版本 `1.1` 提供：

- 在 ADOFAI 编辑器左侧注册“事件工坊”页签。
- 直接读取和修改当前打开的关卡事件。
- 使用游戏原生撤销栈保存批量操作前的状态。
- UMM 模组设置窗口保留独立 `.adofai` 文件工具。
- 一级菜单：批量生成、批量调整、批量删除。
- 批量生成按事件类型展示全部参数，并支持表达式。
- 批量生成、事件移动、参数批量调整和批量删除支持额外八种原生事件：`Flash`（闪光）、`ScaleRadius`（星球半径大小）、`ScalePlanets`（缩放行星）、`PositionTrack`（位置轨道）、`ScreenScroll`（卷屏）、`ScreenTile`（平铺）、`ShakeScreen`（振屏）、`SetSpeed`（设置速度）。
- 批量生成、批量装饰的生成楼层以及推广的目标楼层均可填写含 `i`、`n` 和函数的表达式，结果自动向下取整；例如生成 100 次时 `10+i` 依次落在楼层 10～109，`0.1` 取整为 0。
- 批量装饰支持 AddDecoration、AddText、AddObject、AddParticle。
- 推广功能可复制源楼层的 MoveDecorations 动画，批量改变标签和角度偏移。
- 歌词动画：扫描 `/tx` 源文本，逐字拆分并生成多向切入、闪烁、缩放动画；支持指定方向、幅度、`+` 混搭、缓速曲线、整句退场和入出场分类调参。
- 图片歌词动画：扫描编辑器附注中的 `/tx` 指令，用自选字体把每个可见字渲染为独立的 400×400 透明底白字 PNG，并生成原生图片装饰与入场、出场动画。
- 批量调整支持事件移动和参数运算。
- 批量删除按事件类型和楼层范围删除。
- 载入和解析 `.adofai` 文件。
- 另存为新 `.adofai` 文件，不覆盖源文件。
- 一次撤销最近一次内存操作。

进入关卡编辑器后，点击左侧“事件工坊”页签即可操作当前关卡。

## 菜单与表达式

完整表达式格式见 [EXPRESSIONS.md](EXPRESSIONS.md)。

批量生成：

- 指定生成楼层和生成次数，例如在第 14 格生成 10 个事件。
- `inc(a,b)`：第 0 项从 `a` 开始，之后每项依次加 `b`。
- `random(a,b)`：在 `a` 到 `b` 之间随机取值，包含两端。
- 文本序号表达式：`s[1]` 生成 `s1`、`s2`、`s3`；`s[2]` 生成 `s2`、`s3`、`s4`。
- 复杂字段可以填写 JSON，留空则使用游戏默认值。

批量调整：

- 参数运算使用 `+10`、`-5`、`*2`、`/2` 这种格式。

推广：

- 源楼层：动画所在的楼层。
- 目标楼层：复制后的楼层。
- 次数：复制多少组。
- 新标签表达式：例如 `a[1]`。
- 角度偏移增量：例如 `inc(0,5)`。

## 歌词动画

在关卡编辑器的装饰中加入 `AddText`，把 `tag` 写成 `/tx`（可带类型和幅度），然后用“事件工坊 → 歌词动画 → 生成歌词动画”生成。

歌词动画页顶部有“入场动画设置”和“出场动画设置”两个入口，各自包含多向、闪烁、缩放三个参数菜单；修改会在返回或生成时保存，下次进入仍保留。“恢复本类型默认”只重置当前类型，“恢复全部默认”重置全部歌词参数。设置保存在模组 `settings.json` 的 `lyricAnimation` 节点；非法数值会阻止保存/生成并显示原因。

入场默认值：

| 类型 | 可调参数（默认值） |
| --- | --- |
| 多向切入 | 基础幅度 `1`、进入时长 `2`、逐字延迟 `30`、起始延迟 `0`、缓速 `OutCirc` |
| 闪烁 | 单次时长 `1`、间隔 `15`、逐字延迟 `30`、起始延迟 `0`、缓速 `Linear` |
| 缩放 | 基础幅度 `1`、恢复延迟 `30`、逐字延迟 `30`、起始延迟 `0`、缓速 `Linear` |

多向、闪烁和缩放的缓速均从游戏原生缓速项中选择。多向和缩放的“幅度”是 `/tx` 指令末尾倍率之外的全局倍率；时长、间隔、等待拍数和延迟都会随 `BPM/100` 缩放。多向的缓速作用于移动到位的补间，闪烁的缓速作用于每个显隐事件，缩放的缓速作用于恢复事件（默认缩放仍为瞬时放大、保持后瞬时恢复）。

文字歌词的静息排列可在根页面“排列”中选择：**等距排列**（默认，每字递增 0.5 格）或**按源字宽排列**（读取游戏原生文本的字形横向推进与纵向中心，适合比例英文字体和需要贴合源文字基线的句子）。排列设置对该关卡之后生成的所有歌词句生效。

整句入场完成后，默认等待 `2` 拍（根页面“出场前等待（拍）”，设为 `0` 则不额外等待）再开始出场。出场三项各自独立可调：

| 类型 | 出场默认行为与可调参数 |
| --- | --- |
| 多向返回 | 沿各自入场方向回到起点并淡出到透明。幅度 `1`（回到原入场起点）、出场时长 `2`、逐字延迟 `30`、起始延迟 `0`、缓速 `InCirc`。幅度 `2` 表示沿原方向退两倍入场位移。 |
| 闪烁退场 | 每个字按播放顺序做 `关 → 开 → 关 → 开 → 关` 五次切换，并把时间轴贴齐出场尾端。可调单次时长 `1`、间隔 `15`、逐字延迟 `30`、起始延迟 `0`、缓速 `Linear`。 |
| 缩小退场 | 从当前大小缩到零。可调缩小幅度 `1`、出场时长 `1`、逐字延迟 `30`、起始延迟 `0`、缓速 `Linear`。幅度 `0.5` 只缩掉一半。 |

闪烁退场从尾端向前倒排：最大角度偏移等于该字的出场尾端，其余事件依次为 `尾端 - 间隔 × i`（`i=0..4`）。每个字的尾端取自身已启用出场动画的最晚完成时间与闪烁自身时长窗口中的较大值，再加闪烁退场的起始/逐字延迟；同字混搭时会对齐到较晚结束的动画。文字歌词与图片歌词共用以上入场、缓速和出场规则。

- `/tx`：随机单类型或混搭，幅度为 1。
- `/tx 1`：多向切入，每个字随机四向或八向；`/tx 1/4`、`/tx 1/8` 固定四向、八向。
- `/tx 2`：闪烁，每个字固定 5 个线性显隐事件。
- `/tx 3 [幅度]`：瞬间放大再恢复；幅度 1 为源尺寸的 2 倍，2 为 4 倍，依此类推。放大事件同时启用可见并设为不透明度 100%，恢复事件只恢复尺寸。
- 用 `+` 混搭，例如 `/tx 1+2`、`/tx 2+3`、`/tx 1/4+2+3`。末尾可加一个大于 0 的幅度，例如 `/tx 1 2` 把位移从 2 个单位放大到 4 个单位。

生成时每个字继承源文字的样式；源对象作为第 1 个字复用，其余字为同楼层的独立副本，按源顺序编号为 `AESLyric-s1-1`、`AESLyric-s1-2`……。所有逐字装饰默认隐藏，由生成的动画事件显示；每次生成还会在第一句首字的位置留下一个可见的 `+` 定位标记，标签为 `AESlyricmark`、不透明度 100%。已生成的标签不会被再次扫描。规则、时序和注意事项见完整操作手册第 15 节。

## 图片歌词动画

在编辑器附注（`EditorComment`）中另起一行写 `/tx [歌词内容] [动画类型] [幅度]`；同一个附注可以写多行。类型沿用文字的规则：`1`、`1/4`、`1/8` 为多向切入，`2` 为闪烁，`3` 为缩放，可用 `+` 混搭；省略幅度时为 1，省略类型时随机。指令中的空格用于分隔字段，不会生成空格图片。

1. 先保存关卡，再打开“事件工坊 → 图片歌词动画”。
2. 点击“选择”挑一个 `.ttf`、`.otf` 或 `.ttc` 字体。游戏会把字体副本放进关卡所在文件夹；能否显示某个字符取决于字体本身是否含有该字形。
3. 设置输出前缀（默认 `words`，会保存到模组 `settings.json` 的 `lyricAnimation.imageOutputPrefix`；字体记录在 `imageFontFile`）。
4. 点击“生成图片歌词动画”。生成前不会改写附注，可撤销本次事件操作后调整参数重新生成。

输出规则：

- PNG 写入关卡目录下的 `[前缀]-AESlyrics` 文件夹；同一前缀重新生成会覆盖同名 PNG。
- 每张图为 400×400、透明背景、白色抗锯齿字迹，字形在自己的图片内居中。
- 文件名即装饰标签：`[前缀]-floor[楼层]-[序号].png`，例如 `words-floor3-1.png`。楼层取附注位置，同一楼层的多个可见字从 1 递增；没有墨迹的空格跳过且不占序号。
- 生成原生 `AddDecoration`（`Tile` 相对定位、初始隐藏、标签与文件同名）及对应的 `MoveDecorations`。**图片歌词不计算字宽排版，也不给每个字设置不同的轴心偏移：同句所有图片都叠在同一个位置，轴心偏移统一为 `(0, 0)`**；需要分散或移动时由多向切入、缩放等动画位移完成。闪烁、缩放、混搭以及退场时序与文字歌词生成器共用同一套规则。
- 中文、日文、韩文或其他文字均按字体原样渲染，不做字形替代；拉丁文等比例字宽由所选字体自动处理。

## 构建

需要 Windows .NET Framework 4.x 的 `csc.exe`，不需要安装 .NET SDK：

```powershell
.\build.ps1
```

如果游戏目录不同：

```powershell
.\build.ps1 -GameDir "D:\path\to\A Dance of Fire and Ice"
```

构建会生成：

```text
dist\
  AdofaiEventStudio.dll
  Info.json

..\AdofaiEventStudio-1.1.zip
```

## 安装

把 `AdofaiEventStudio-1.1.zip` 直接通过 UMM 的 **Install Mod** 安装，或解压到：

```text
A Dance of Fire and Ice\Mods\AdofaiEventStudio\
```

ZIP 根目录必须直接包含 `Info.json` 和 DLL。

## 字段路径

普通字段直接填写名称：

```text
intensity
trackColor
visible
```

嵌套字段使用点号：

```text
filterProperties.filter_Radius
positionOffset.0
startTile.0
```

新值会优先按 JSON 解析。例如：

```text
42
true
[0,0]
{"x":1}
"字符串"
```

无法按 JSON 解析的内容会作为普通字符串保存。

## 安全限制

- 保存路径不能等于源关卡路径。
- 所有批量操作只修改内存，直到点击另存按钮。
- 只保留最近一次内存操作的撤销快照。
- 生成克隆事件时不会自动去重。

## 仓库结构

```text
src/                 模组源码（含歌词动画、图片歌词渲染等）
tests/               冒烟测试、表达式测试、歌词与图片测试、UMM 入口测试
tests/runtime/       运行时测试用 .adofai 关卡
docs/操作手册.md      完整中文操作手册（1.1）
EXPRESSIONS.md       表达式语法
Info.json            UMM 模组信息
AdofaiEventStudio.csproj
build.ps1            一键构建、测试与打包
```

## English

**AdofaiEventStudio** is a Unity Mod Manager mod for *A Dance of Fire and Ice* that adds an event workshop tab to the level editor: batch-create events and decorations, propagate `MoveDecorations` animations, shift events across floors, batch-edit numeric fields with math expressions, and batch-delete events by type and floor range. Version 1.1 adds batch support for eight more native events, expression-based target floors, text lyric animation (multi-direction, blink, scale, per-word easing, exit animations) and image lyric animation (TTF/OTF/TTC glyph rendering into native image decorations). Requires UMM 0.32.4.0 and .NET Framework 4.x to build. Licensed under MIT. See the Chinese manual for full details.

## 许可证

[MIT](LICENSE) © 2026 橚