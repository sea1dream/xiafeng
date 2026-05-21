# Unity 2022 Galgame Framework

这是一个面向 Unity 2022 的轻量 Galgame / 视觉小说框架。当前仓库已经按 Unity 项目结构放好 `Assets`、`Packages`、`ProjectSettings`，你可以直接用 Unity Hub 打开这个文件夹。

## 快速开始

1. 用 Unity 2022 打开当前文件夹。
2. 等待 Unity 编译脚本。
3. 点击顶部菜单 `Galgame/Create Starter Scene`。
4. 打开生成的 `Assets/Scenes/GalgameStarter.unity`。
5. 点击 Play，运行示例剧情。

## 运行《夏风里的我们》

策划案位于 `Assets/Docs`，美术原素材位于 `Assets/Art`。当前已经把可运行的 PNG/JPG 素材复制并映射到 `Assets/Resources/Galgame`。

1. 用 Unity 2022 打开当前文件夹。
2. 等待脚本编译和资源导入完成。
3. 点击顶部菜单 `Galgame/Create Xiafeng Full Scene`。
4. 打开生成的 `Assets/Scenes/XiafengMemory.unity`。
5. 点击 Play，运行《夏风里的我们》完整演示流程。

完整脚本在：

```text
Assets/Resources/Galgame/Scripts/xiafeng_full.txt
```

素材识别和运行时 key 映射在：

```text
Assets/Resources/Galgame/Config/XiafengAssetMap.txt
```

## 目录结构

```text
Assets/
  Resources/Galgame/
    Scripts/demo.txt          # 示例剧情脚本
    Config/                   # 框架配置资源
  Scenes/                     # 生成的启动场景会放在这里
  Scripts/Galgame/
    Runtime/Core/             # 剧情解析、运行器、状态
    Runtime/Data/             # 配置
    Runtime/Save/             # 存档
    Runtime/Stage/            # 背景、立绘、CG 显示
    Runtime/UI/               # 对白、选项、快捷菜单
    Runtime/Audio/            # BGM/SFX
    Editor/                   # 一键生成场景工具
```

## 剧情脚本语法

剧情脚本放在 `Assets/Resources/Galgame/Scripts`，默认读取 `demo.txt`。

```text
# start
@bg school_evening
@bgm main_theme
旁白: 这里是一句旁白。
@char heroine heroine_smile right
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
@bgm key                        播放 BGM
@stopbgm                        停止 BGM
@sfx key                        播放音效
@choice "文本" -> label          选项跳转
@choice "文本" -> label if flag == true
@set key value                  设置变量
@if key == value -> label        条件跳转
@wait 1.0                       等待秒数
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
@bg school_evening
@char heroine heroine_smile right
```

对应资源应为：

```text
Assets/Resources/Galgame/Backgrounds/school_evening.png
Assets/Resources/Galgame/Characters/heroine_smile.png
```

图片导入类型需要设置为 `Sprite (2D and UI)`。

## 存档

快捷菜单默认提供：

- `Save`：保存到快速槽 0
- `Load`：读取快速槽 0
- `Restart`：重开剧情

存档写入 `Application.persistentDataPath` 下的 JSON 文件，内容包含当前脚本位置、变量、背景、CG、立绘状态和已解锁 CG。

## 下一步扩展建议

1. 加入 TextMeshPro，替换当前内置 `UnityEngine.UI.Text`。
2. 加入历史回看 UI，读取 `GalgameRuntimeState.History`。
3. 把 `Resources` 替换成 Addressables，适合素材量较大的正式项目。
4. 增加设置面板：文字速度、BGM 音量、SFX 音量、自动播放速度。
5. 增加章节选择、CG 鉴赏、路线图和多语言 CSV。
