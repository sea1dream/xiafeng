# 夏风里的我们

校园悬疑视觉小说与点击探索游戏。使用 **Unity 6000.6.11f1** 打开项目。

## 运行

1. 等待 Unity 完成脚本编译与资源导入。
2. 打开 `Assets/Scenes/Cover.unity`，点击 Play。
3. 选择开始新旅程，或用“继续上次的旅程”恢复自动进度。

Build Settings 中依次保留 `Cover`、`Decryption`、`XiafengDirectorCut` 三个场景。已有场景可以直接运行，无需重新执行场景生成工具。

## 当前可玩流程

序章 → 教室 → 图书馆 → 地下室 → 操场 → 小卖部 → 走廊 → 校门口。七章主线与两个结局均已接入。各章结束后可以继续前进，或回到校园手记。

- 地图根据已完成章节逐步解锁新章节，已解锁地点可以重访；达成结局后在手记卡片与记忆画廊中实时展示结局与 CG 收集进度。
- 从“手记 / 菜单”临时回地图时，“继续刚才的调查”会恢复原先的对白、热点、输入节点或小游戏。小游戏中菜单位于右上角。
- 菜单独立于对话框，调查、密码输入和小游戏中仍可存读档。打开菜单暂停故事与解谜操作，关闭后恢复；Escape 也可开关菜单。
- 对话栏内置 **倍速 / 自动（`A`）/ 对话记录（`L` 或滚轮上滑）/ 存档 / 读取 / 跳过（或长按 `Ctrl`）/ 隐藏赏图（`H` 或右键）**，支持空格/回车推进。
- 封面、剧情和地图共用音乐音量；音效与循环环境音（蝉鸣 / 校园 / 图书馆）独立调节；切歌与环境音均带平滑淡入淡出。声音设置会保留到下次启动。
- 地下室的六盏记忆灯和走廊的九宫格照片已替换为可视化小游戏，第 4 章操场与第 5 章小卖部接入实景热点探索（悬停显示暖手帐提示标签），完成后直接接回剧情。
- 手记菜单内置 **记忆画廊与双结局** 鉴赏页，支持点击已解锁 CG 全屏赏图。

## 可视化解谜

- **记忆灯阵**：阅读铁盒刻字，按共同经历的先后点击六块灯牌。点亮后显示顺序和对应回忆；点错会提示下一段经历，保留已经点亮的灯。可以退回一步或重新开始。
- **九宫格时间线**：点击一张照片阅读背面的线索，再点另一张交换位置，再点自己取消选择。按从左到右、从上到下排列九段往事。检查按钮标记尚未归位的照片，提示逐步揭示事件之间的关系，也可以撤销上一次交换。
- 两个小游戏均无倒计时，完成后由玩家点击“收好记忆，继续”。灯阵进度、照片顺序、选中的照片、提示级别和可撤销的排列随手记保存；往返地图、返回封面再继续都能恢复。
- 第一阶段存档仍可使用：原灯阵和九宫格输入节点的标签与命令偏移保留，读入后进入对应小游戏。

## 剧情与素材

运行入口：`Assets/Resources/Galgame/Scripts/xiafeng_director_cut.txt`。

分章文本位于 `Assets/Resources/Galgame/Scripts/Chapters`。入口使用 `@include` 合并章节。每章完成时设置 `chapter_N_complete = true`，地图按连续完成进度解锁下一章。公共返回节点为 `chapter_return_map`。

美术原素材在 `Assets/Arts`，游戏运行素材在 `Assets/Resources/Galgame`。第二阶段重绘了与原素材画风一致的地下档案室与秋千操场背景，补充铁盒近景与走廊公告栏专属解谜舞台、六枚手绘物件灯牌图标与九张互不重复的往事照片，并深度润色第二至第七章主线剧情、心理描写与双结局演出。故事统一为十二岁相遇、约定十九岁看极光、十七岁记忆代偿、五年后二十二岁重逢；地下室留下胶囊封签，校门完成开封。新增美术的生成与整改说明记录在 `Docs/phase-two-art.txt`。

配置文件包括 `CharacterPortraitConfig.json`、`HotspotConfig.json`、`CollectionConfig.json` 和 `DialogueUiConfig.json`。资源路径不包含扩展名。

## 代码入口

| 模块 | 文件 / 目录 |
| --- | --- |
| 剧情解析与执行 | `Assets/Scripts/Galgame/Runtime/Core` |
| 章节解锁、跨场景快照 | `GalgameChapterCatalog.cs`、`GalgameSession.cs` |
| 独立菜单、声音设置 | `GalgameSessionMenu.cs` |
| 可视化解谜、进度模型与图标 | `Assets/Scripts/Galgame/Runtime/Puzzles` |
| 存档与恢复 | `Runtime/Save`、`GalgameSaveLoadView.cs` |
| 地图交互与收藏 | `Assets/Scripts/UI/SceneMapController.cs` |
| 全局音量 | `DataManager.cs`、`GalgameAudioService.cs`、`GalgameSceneMusic.cs` |

## 剧情脚本语法

剧情脚本放在 `Assets/Resources/Galgame/Scripts`，默认读取 `demo.txt`。

```text
# start
@bg classroom
@bgm main_theme
旁白: 这里是一句旁白。
@char heroine xiaoyu_smile right
明日香: 这里是一句角色对白。
@choice "去天台看看" -> rooftop
@choice "留在教室" -> classroom

# rooftop
@set went_rooftop true
@jump end

# end
@stopbgm
@end
```

支持命令：

```text
# label                         定义标签
@label label                    定义标签
角色名: 对白                     显示对白
@bg key                         切换背景
@char actor sprite position     显示立绘
@hide actor                     隐藏立绘
@clear                          清空立绘和 CG
@cg key                         显示 CG 并解锁
@bgm key                        播放 BGM（单音源平滑淡出切歌再淡入）
@stopbgm                        停止 BGM（淡出）
@amb key                        播放循环环境音（amb_cicadas / amb_campus / amb_library）
@stopamb                        停止环境音（淡出）
@sfx key                        播放音效
@choice "文本" -> label          选项跳转
@choice "文本" -> label if flag == true
@set key value                  设置变量
@if key == value -> label        条件跳转
@wait 1.0                       等待秒数
@puzzle lamps basement_unlock    打开记忆灯阵，完成后跳转
@puzzle timeline corridor_unlock 打开九宫格时间线，完成后跳转
@jump label                     无条件跳转
@end                            结束
```

## 资源放置规则

默认配置读取这些 `Resources` 路径：

```text
Assets/Resources/Galgame/Backgrounds
Assets/Resources/Galgame/Characters
Assets/Resources/Galgame/CG
Assets/Resources/Galgame/Audio/BGM
Assets/Resources/Galgame/Audio/SFX
```

例如脚本里写：

```text
@bg classroom
@char heroine xiaoyu_smile right
```

对应资源应为：

```text
Assets/Resources/Galgame/Backgrounds/classroom.png
Assets/Resources/Galgame/Characters/xiaoyu_smile.png
```

图片导入类型需要设置为 `Sprite (2D and UI)`。

## 存档

五个手动栏位与自动进度独立保存，文件位于 `Application.persistentDataPath`：

- `galgame_save_slot_0.json` 至 `galgame_save_slot_4.json`：手动存档。
- `galgame_autosave.json`：切换场景、返回封面和应用暂停时的自动进度。
- `.bak`：替换已有存档前保留的上一份文件。

存档包含场景、剧本路径、剧情标签与偏移、变量、角色、背景、音乐、目标、收藏标记和最近的对话记录（默认最多 120 条）。地图存档会直接回到地图，并保留临时离开的调查位置与对话记录；恢复当前对白不会重复追加记录。重新开始只更新自动进度，手动栏位仍然保留。旧存档没有历史记录字段时仍可读取，从恢复后的对白继续记录。

主存档损坏或不存在时会尝试读取 `.bak`；只剩有效备份的栏位仍可从存档面板及封面栏位入口读取。

新增存档采用版本 2。此前导演剪辑版只有命令序号的存档，会用 `LegacyDirectorCutAnchors.json` 映射回原节点的标签；可能重播该节点内的少量内容，避免因新增剧情而跳到错误位置。

## 回归验证

Unity 菜单 `Galgame/Verify Full Story` 会在独立的临时存档目录中运行场景测试，结束后恢复原音量并退出 Play Mode。结果写入临时目录中的 `verification.txt`，同时保存关键画面。也可以通过命令行调用 `GalgameFramework.Editor.GalgameIntegrationProbe.RunBatch`，环境变量 `XIAFENG_VERIFICATION_OUTPUT` 指定报告目录；设置 `XIAFENG_EXIT_AFTER_VERIFICATION=1` 可在报告完成后退出测试用 Unity 进程。

验证覆盖剧情标签与资源、探索存读档、读档取消旧等待、地图收藏、封面跨场景读档、自动继续、全场景静音、章节解锁、小游戏的错误操作与撤销、实际指针命中、暂停隔离、中途存读档与跨场景恢复、第一阶段输入节点存档、1024×768 布局，以及七章主线和两个结局。

阅读与存档回归另覆盖逐字显示中反复隐藏／恢复后的自动播放、隐藏期间不跳过对白、对话记录的存读档与跨场景恢复、读档去重、旧存档缺失历史字段，以及仅有备份或备份损坏的栏位。隐藏赏图只隐藏对话框及其点击，不中断当前逐字显示；自动推进保持关闭，直到玩家主动开启。

本轮运行验证见 `Docs/followup-verification.txt`（132/132 PASS）、性能优化与独立包实测见 `Docs/profiling-and-standalone-verification.txt`（含 Unity Profiler 优化前后对比、Windows64 包体对比与 `Xiafeng.exe` 实机 22/22 PASS 及零报错日志），早期记录见 `Docs/runtime-fixes-verification.txt`；整改清单见 `Docs/GEMINI_FOLLOWUP_BRIEF.md`。

单独查看小游戏可使用 `Galgame/Preview Memory Lamps` 与 `Galgame/Preview Photo Timeline`，预览也使用隔离的存档目录。性能采点可使用 Unity 菜单 `Galgame/Profile Runtime`。

一键打包 Windows 64 位独立可执行文件可使用 Unity 菜单 `Galgame/Build Windows Player`（默认输出至 `Builds/Windows64/Xiafeng.exe`，可通过环境变量 `XIAFENG_BUILD_OUTPUT` 自定义路径）。

Editor 集成测试与 Profiler 仅在 Unity Editor 中编译；独立包内置严格按需启用的命令行自检入口 `--xiafeng-standalone-check=<输出目录>`，正常游玩时不激活、零额外开销且不改动玩家存档或 PlayerPrefs。
