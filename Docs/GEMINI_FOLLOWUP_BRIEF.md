# 夏风里的我们：Gemini 后续整改清单

更新日期：2026-11-30  
项目目录：`D:/xiafeng`  
引擎：Unity `6000.6.11f1`  
分析基线：Git 提交 `9b29599`，加上本轮 Codex 对隐藏界面、对话记录与备份判断的修复。

## 1. 任务目标与当前状态

请在当前项目上继续完善剧情、整体美术和体验。目标是让玩家从序章到两个结局，都能获得连贯、清楚、视觉统一的体验。

目前已经接通：封面 → 序章 → 教室 → 图书馆 → 地下室 → 操场 → 小卖部 → 走廊 → 校门。地图解锁、返回调查、两个可视化小游戏、存读档、共用音量、双结局和记忆画廊已经存在。

本轮优先保留并打磨已有系统。下面明确区分了代码问题、剧情与美术判断，以及尚待测试的项目；不要把建议写成已经发生的故障。

## 2. 本轮 Codex 已处理的部分，后续修改需要保留

| 原问题 | 当前处理 | 后续需要保持的行为 |
| --- | --- | --- |
| 逐字显示中隐藏界面，恢复后文字和自动播放停止 | 对话框改为使用 CanvasGroup 隐藏显示与点击，保留逐字显示协程 | 隐藏期间文字可以显示完，但不能自动跳过剧情；恢复后按钮、自动播放可用 |
| 读档和地图往返后丢失对话记录 | 存档新增可选的 `history` 列表，快照与恢复复制历史内容，并遵守条数上限 | 手动存读档、自动继续、地图往返均保留历史；恢复当前一句不重复追加，正常重访相同对白仍要记录 |
| 只剩 `.bak` 时存在判断错误 | `HasSave()` 与实际读取共用主文件／备份恢复逻辑 | 备份有效时能从存档面板及封面旧栏位入口读取；损坏或不存在的备份不能被当作有效存档 |

新增历史字段保持存档格式版本 2 的向后兼容。旧存档没有保存过的历史无法凭空恢复，但应该能继续游戏，并开始记录后续对白。后续做存档迁移时必须保留新 `history` 字段。

新增回归测试位于：

- [GalgameIntegrationProbe.ReadingTests.cs](D:/xiafeng/Assets/Scripts/Galgame/Tests/GalgameIntegrationProbe.ReadingTests.cs)
- 主测试入口仍为 [GalgameIntegrationProbe.cs](D:/xiafeng/Assets/Scripts/Galgame/Tests/GalgameIntegrationProbe.cs)
- 本轮验证结果见 [runtime-fixes-verification.txt](D:/xiafeng/Docs/runtime-fixes-verification.txt)。

本轮最终回归为 **115/115 PASS**（新增 24 项检查），Windows Player 构建成功，0 Errors / 0 Warnings。该结果表示自动场景回归与构建通过，正常速度的独立版人工通关仍属于后续验收。

## 3. 优先处理：终局规则与剧情过渡

### 3.1 “共同承担代价”的具体后果不清楚

类型：剧情逻辑与情绪兑现问题。

现状：校门终局说明，停止记忆归位后小满可以平安生活，晓语会重新开始遗忘；如果记忆全部回来，两人要共同承担痛与代价。但真结局随即进入重逢和极光，并没有明确说明代价如何落到两个人身上。

相关文本：[07_Gate_Ending.txt](D:/xiafeng/Assets/Resources/Galgame/Scripts/Chapters/07_Gate_Ending.txt)，重点检查 `final_contract`、`true_end`、`forget_end`。同时核对第三、四、五、六章中契约、病历和记忆代偿的解释。

修改要求：

- 明确记忆归位后疾病、记忆和日常生活分别发生什么变化。
- 在最终选择前提供足够的信息，让玩家理解两个选项的代价。
- 真结局中用具体的对白或生活片段兑现“共同承担”，避免只重复抽象承诺。
- 遗忘结局与同一套规则保持一致；不要通过结局临时增加前文没有铺垫的新规则。
- 可自行补齐细节，但不能用一句“已经痊愈”跳过此前的核心矛盾。

验收：读完终局后，玩家能解释“当初为什么失忆、为什么五年后回来、现在为什么需要选择、两个结局分别失去了或保住了什么”。

### 3.2 校门到极光旅行之间缺少时间和行动过渡

类型：叙事节奏问题。

现状：仪式校园褪色后，直接展示极光 CG，并说“终于在这个夜晚”看到了北方雪湖。现实世界的恢复、两人的后续生活和出发赴约之间缺少衔接。

修改要求：

- 加入明确的时间标记与简短过渡，可用字幕、短对白或过场。
- 根据 3.1 确定的后果，交代两人如何恢复生活、何时赴约。
- 保持年龄轴一致：十二岁相遇，十七岁代偿，十九岁的极光约定，五年后二十二岁重逢。若尾声跨年，年龄与“迟到三年”的台词应同步调整。
- 检查现实尾声中的服装、季节和地点表达是否与画面一致。

验收：玩家能分辨仪式空间、现实校园与旅行尾声，转场不依赖猜测。

## 4. 优先处理：画廊提前泄露结局

类型：代码确认的展示问题。

现状：CG 缩略图和标题会按解锁状态隐藏，但两个结局卡片创建时直接写入结局名称及简介；刷新时只改变颜色和“已达成／未达成”。未通关玩家也能看到遗忘和极光重逢的信息。

相关代码：[GalgameGalleryView.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/UI/GalgameGalleryView.cs)，检查 `Build()` 中结局卡片的标题／简介，以及 `Refresh()` 中的解锁处理。

修改要求：

- 未解锁时隐藏包含剧情信息的结局名称、简介和相关说明，使用中性占位文本。
- 检查未解锁 CG 的章节标签是否也提前暗示了结局内容。
- 解锁后正确显示标题、简介、CG 和跨周目收集结果。

验收：分别使用全新进度、只解锁一个结局、两个结局均解锁的状态检查。测试应隔离存档与画廊 PlayerPrefs，避免修改玩家真实记录。

## 5. 美术重点：统一整套游戏的视觉语言

类型：基于实际运行画面的体验判断。

### 5.1 剧情界面与新菜单风格仍不一致

现状：灯阵、九宫格、手记菜单和画廊采用暖色纸张、棕色线框；剧情画面仍使用深色网点对话框、很重的白色字体，右侧保留蓝色边栏。场景切换时能感觉到两套界面语言。

主要入口：

- [GalgameDialogueView.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/UI/GalgameDialogueView.cs)
- [GalgameDialogueUiBuilder.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/UI/GalgameDialogueUiBuilder.cs)
- [DialogueUiConfig.json](D:/xiafeng/Assets/Resources/Galgame/Config/DialogueUiConfig.json)
- [GalgameCollectionView.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/UI/GalgameCollectionView.cs)
- [GalgameCollectionUiBuilder.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/UI/GalgameCollectionUiBuilder.cs)
- [GalgameSessionMenu.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/UI/GalgameSessionMenu.cs)

修改要求：

- 从原素材提取共用的线条、色彩、纸张质感和文字层级，再统一对话框、姓名牌、操作按钮、侧栏和状态提示。
- 控制正文的字重、行距和背景遮挡，保持明亮场景与夜景中的可读性。
- 保留已有按钮功能、快捷键、隐藏状态与点击区域；对话框外观变化不能重新引入隐藏时终止协程的问题。
- 以完整实机画面验收，不只交付单独的素材图。

### 5.2 两张结局 CG 的质感与演出需要进一步完善

现状：极光背景偏平整渐变与剪影，校园背景有更明显的线稿、纹理和光影细节。结局人物互动与构图的情绪表达仍主要依赖文字。

相关资源：

- [ending_aurora_reunion.png](D:/xiafeng/Assets/Resources/Galgame/CG/ending_aurora_reunion.png)
- [ending_summer_gate.png](D:/xiafeng/Assets/Resources/Galgame/CG/ending_summer_gate.png)

修改要求：

- 实际以原角色立绘和校园原图作为图像参考，保持脸型、发型、服装与角色身份特征。
- 让人物动作、彼此距离、视线和场景构图对应两个结局的情绪。
- 统一线条与上色方式，并与 3.2 的时间、季节和服装设定一致。
- 如重新生成素材，保留参考图、用途和生成说明；不能仅凭“校园、温暖、动漫”等文字关键词判断风格一致。

### 5.3 已改好的小游戏应继续保留

灯阵的铁盒近景、六枚物件图标、九宫格的走廊公告栏和九张不同照片，已经比早期版本更贴合场景。旧报告中“九宫格共用地下室背景”“两组照片重复使用同一张图”等问题已处理，不能照旧清单重新判为当前故障。

参考资料：

- [phase-two-art.txt](D:/xiafeng/Docs/phase-two-art.txt)：已有参考图和素材生成记录。
- `D:/xiafeng/Docs/rework/`：Gemini 上轮运行截图。
- `D:/xiafeng/Assets/Arts/`：原美术素材。
- `D:/xiafeng/Assets/Resources/Galgame/`：实际运行使用的素材。

后续若调整照片内容，可增加病历、收据、信件和两人共同经历的细节，使事件辨识更多由画面承担。此项属于可选提升，不要求推翻现有小游戏。

验收：1920×1080 与 1024×768 下，对话、热点、输入框、小游戏、菜单、记录和画廊均无重要内容裁切，按钮可点击；切换场景时整体风格协调。

## 6. 工程问题：扩写剧情后的旧存档定位

类型：代码及旧版脚本对比确认的兼容风险。

现状：版本 2 存档使用“标签＋标签内命令偏移”恢复。往同一标签下插入音效或对白会改变偏移含义。例如，旧版 `playground_real` 的偏移 1 是密码输入，现在该位置是 `heartbeat` 音效。旧存档可能重播内容，不能保证精确回到原来的交互。

这不同于本轮已修复的 `.bak` 恢复，也不同于缺失的对话记录。最早仅含命令序号的存档另有 `LegacyDirectorCutAnchors.json` 迁移机制；不要混为一谈。

相关入口：

- [GalgameController.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/Core/GalgameController.cs)：`ApplySaveData()`、`ResolveAnchoredCommandIndex()`。
- [GalgameSession.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/Core/GalgameSession.cs)：存档版本和旧存档迁移。
- [LegacyDirectorCutAnchors.json](D:/xiafeng/Assets/Resources/Galgame/Config/LegacyDirectorCutAnchors.json)
- [04_Playground.txt](D:/xiafeng/Assets/Resources/Galgame/Scripts/Chapters/04_Playground.txt)

建议：

- 为剧情增加明确的修订版本，并为重要交互使用稳定标识；或提供有记录的旧版本标签／偏移迁移表。
- 无法精确迁移的节点应采用明确、安全的恢复策略，例如从所属节点开始，避免静默落入不相干命令。
- 迁移时保留变量、章节进度、谜题进度、历史记录、收藏与解锁结果。
- 不要只提高 `SaveFormatVersion` 数字而没有迁移；现有版本比较还参与旧章节进度迁移。

验收：用真实旧版本结构的存档样例，检查对白、热点、密码输入、两个小游戏、地图中断和两个结局节点；同时运行新增的历史记录测试。

## 7. 可选体验与维护改进

### 7.1 谜题答案暴露过早

类型：游戏设计取舍，不是程序故障。

操场、小卖部和终局的部分输入提示直接给出了密码组成；终局方向选项也明确写出真假。当前适合轻解谜叙事。如果要增强探索感，可以将直接答案放到逐级提示中，让调查秋千、收据、日历和契约成为实际推理依据。

验收：玩家不看攻略也能从已获得的线索推导答案；保留提示和容错，避免为了增加难度制造重复输入。

### 7.2 界面状态与样式维护成本

类型：代码结构改进建议。

控制器同时管理对话、选项、热点、输入、谜题、暂停、隐藏和记录，多组状态容易相互影响；大量布局通过 C# 创建，也增加了美术微调成本。

建议先集中界面状态切换规则，并逐步抽取共用样式或可配置布局。围绕具体修改推进，不需要为这一轮体验整改重写整个剧情引擎。

### 7.3 音频文档用词不准确

类型：实现与文档不一致。

README 使用“BGM 交叉淡变”一词，但 [GalgameAudioService.cs](D:/xiafeng/Assets/Scripts/Galgame/Runtime/Audio/GalgameAudioService.cs) 的 `FadeSwitchBgm()` 使用单个音乐源，先淡出、换曲，再淡入。可以把文档改为实际行为；若演出确实需要两首音乐重叠渐变，再实现双音源交叉淡变并验证音量设置。

### 7.4 包体和性能仍需实际测量

类型：待测项目，不是已确认性能故障。

复查时 Resources 源文件约 293 MiB，已有 Windows 构建目录约 558.5 MiB。较大的音乐 WAV 和多套中文字库值得检查，但这些数字不等于实际运行内存。

音乐流式加载与贴图尺寸限制已经存在。先用 Profiler 测量场景切换、长时间游玩、连续打开图片后的内存与帧时间，再决定是否压缩音频、减少字库或调整资源管理。不需要在缺乏数据时直接引入大规模资源系统重构。

## 8. 必须补做的验收

当前自动测试使用加速推进与程序化输入，能检查流程和大量交互，但不能替代正常速度的完整体验。

- [ ] 从封面以正常速度走完真结局，检查线索、阅读节奏、转场和音效。
- [ ] 走完遗忘结局，核对规则与情绪表现。
- [ ] 使用新存档与旧存档完成恢复验证。
- [ ] 逐字显示过程中反复隐藏／恢复，随后自动播放，不能停住。
- [ ] 存读档、地图往返、封面继续后，记录内容与顺序正确，当前一句不重复。
- [ ] 只剩有效 `.bak` 时，存档面板和封面旧栏位入口都能恢复。
- [ ] 实测 Escape、H、L、A、空格、回车、右键和鼠标操作在不同界面间的切换。
- [ ] 特别检查 Escape 关闭记录或隐藏界面时，是否同一帧又打开菜单。此项为待验证的输入时序风险，尚未确认发生。
- [ ] 暂停菜单覆盖输入与解谜时，底层操作不能继续响应。
- [ ] 全新／单结局／双结局三种状态下，画廊不会提前泄露未解锁剧情。
- [ ] 音乐、音效、环境音的设置跨场景与重启保持一致，主观听感无突兀的切换。
- [ ] 两种目标分辨率下检查整体画面和实际点击命中。
- [ ] 重新构建 Windows Player 并在独立程序内验证；明确区分“构建成功”“自动测试通过”和“人工通关完成”。

自动测试入口：Unity 菜单 `Galgame/Verify Full Story`，或执行 `GalgameFramework.Editor.GalgameIntegrationProbe.RunBatch`。测试使用隔离存档目录；设置 `XIAFENG_VERIFICATION_OUTPUT` 可指定报告目录，`XIAFENG_EXIT_AFTER_VERIFICATION=1` 会在结束后退出该 Unity 进程。

构建入口：Unity 菜单 `Galgame/Build Windows Player`，默认输出 `D:/xiafeng/Builds/Windows64/Xiafeng.exe`。

## 9. 交付要求

1. 简述实际修改的剧情、界面、资源与代码，标明未完成事项。
2. 更新素材来源与参考图记录；保留原素材，避免覆盖后无法追溯。
3. 提供对话界面、两种小游戏、两个结局、未解锁画廊的运行截图。
4. 提供最新自动回归报告、独立版构建结果，以及正常速度人工体验的实际范围。
5. 不要把旧测试报告改成新日期后当作新验证；不要因为测试数量增加就宣称所有体验问题已经解决。

建议顺序：结局信息隐藏与旧存档定位 → 明确终局规则和时间过渡 → 统一剧情 UI 与结局 CG → 正常速度独立版验收 → 根据测量决定是否继续优化。
