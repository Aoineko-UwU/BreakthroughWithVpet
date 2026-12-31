# UI系统设计说明

## 目标

新UI系统只管理非HUD界面。游戏中的角色血条、道具栏、地图进度等HUD继续由游戏场景和HUD脚本管理，不进入UI栈。

## 核心结构

- `UIManager`：全局常驻入口，提供 `OpenUI`、`CloseUI`、`CloseTopUI`、`CloseAllUI` 和 `GetOpenUI`。
- `UIRoot`：管理 `UIManager/Canvas_Global` 下的 `Screen`、`Modal`、`Popup`、`Toast` 和全屏过渡层。
- `UIRegistry`：ScriptableObject注册表，保存UI Key、Prefab、层级、实例策略和场景切换行为。
- `UIWindow`：所有窗口的生命周期基类，业务窗口只实现自身内容逻辑。
- `UIStack`：每个层级独立维护窗口栈，`CloseTopUI` 按 Toast、Popup、Modal、Screen 的优先级关闭。
- `UIAnimation`：窗口打开和关闭的统一动画组件，支持淡入、缩放和四方向滑入；使用DOTween Pro执行。
- `UIMessageService`：气泡、提示和通知的统一调用入口。
- `UISafeArea`：将界面内容限制在移动设备安全区内，监听分辨率和屏幕旋转变化。

主菜单场景显式放置 `UIManager` 根对象，挂载 `UIManager` 与 `UIRoot`；它的子对象 `Canvas_Global` 是跨场景的非HUD画布。管理器启动时创建输入事件系统，避免再次进入主菜单时出现两个 EventSystem。若直接从其他场景进入 Play，`Resources/UI/UIManager.prefab` 作为相同结构的回退入口。不要同时在场景里手动放第二套全局UI画布。

`Menu_Manager` 只挂 `MainMenuController` 等菜单场景专属逻辑。主菜单预制体以 `MainMenu` Key 注册在 `UIRegistry` 的Screen层，由 `Menu_Manager` 启动时调用 `UIManager.OpenUI("MainMenu")` 动态创建；场景不再保留固定页面实例。开始、关于、教程和退出按钮在生成后连接当前菜单控制器。切换场景时，UIManager按注册项关闭并销毁主菜单页面。`GameDifficultySystem` 要携带当前难度进入游戏，因此独立成场景根对象并跨场景保留。

## 调用示例

```csharp
UIManager.OpenUI("Settings");
UIManager.CloseTopUI();
UIMessageService.ShowToast("Saved", 2f);
```

业务脚本不应通过 `GameObject.Find`、场景路径或层级引用查找普通UI。需要新增界面时，创建挂载 `UIWindow` 的Prefab，再在 `UIRegistry` 中登记即可。

## Windows 和 Android 的画面规则

两个平台都按 16:9 构图。Windows 允许拖动窗口边框，分辨率由系统决定。窗口模式只切换 FullScreenMode。Android 保持横屏，隐藏窗口设置和 A、D 键位提示。

1. `GameViewport.Fit` 计算屏幕内最大的居中画面。主相机投影保持 16:9，像素边缘四舍五入。超宽屏左右留黑，偏高的窗口上下留黑。不要在其他脚本里重设相机 rect、aspect 或分辨率。
2. `Resources/UI/Viewport.prefab` 跨场景保留，遮住画面外的区域，阻止黑边上的 UI 操作。所有直接读取屏幕坐标的世界交互先检查 `GameViewport.Contains`，再用场景相机转换坐标。
3. 画布使用 Scale With Screen Size 和 Expand。窗口根铺满画布，装饰和遮罩放在根节点。把可操作内容放在 `SafeArea/Content`。全屏父级的直接子节点挂 `UISafeArea`，将相机画面与系统安全区取交集。避免重复套用安全区。
4. `UIContentFit` 只做等比缩放。菜单和加载页参考 1920×1080，HUD 参考 1280×720。窗口动画放在根节点，避免和内容适配写同一个 Transform。
5. 暂停、设置、手册和返回键应在 Time.timeScale 为 0 时可用。触屏选中道具后显示取消，对可旋转物品显示旋转。UI 点击不得穿透到地图。
6. 修改后检查 16:9、16:10、20:9、非对称刘海和底部手势条。分别验证太阳与道具的点击位置、滚动列表、场景切换和暂停返回。Android 真机还需检查系统导航模式和支持的刷新率。

## 图像和字体

主色为萝莉丝发饰的玫瑰粉，底色为暗紫，正文用暖白。可改变宽高的面板、按钮、轨道和填充使用带 Border 的 `Image.Type.Sliced`。图标、角色和标题使用保持比例的 Simple。调整底图像素密度用 pixelsPerUnitMultiplier。按钮动效由 ButtonHover 负责，悬停不改文字内容。

普通 UI 字体使用 Fusion Pixel 12 SDF 的共享材质。新增字先核对源字体覆盖，保留动态数字、版本号和批量新增的汉字。[旧字体统计](Archive/2026-10-16/字体统一统计.txt)只记录当时的界面。

## 生命周期约定

窗口过渡开始时由 `UIAnimation.LockInput` 暂停交互，`ButtonHover.ResetFeedback` 清除悬停缩放、按下状态、焦点和颜色补间。窗口重新可用后再开放射线。验收时从悬停状态打开指南、返回菜单，再检查鼠标和触屏。

1. `UIWindow.OnOpening`：打开动画开始前刷新数据。
2. `UIWindow.OnOpened`：打开动画完成后开始交互逻辑。
3. `UIWindow.OnClosing`：关闭动画开始前停止交互或异步任务。
4. `UIWindow.OnClosed`：窗口隐藏后清理临时状态。
5. `UIWindow.OnFocused`：复用已打开窗口或重新置顶时刷新数据。

### 窗口过渡

模式选择、指南、难度、关于、设置窗口的 Scrim 保持全屏。UIAnimation 的 motionRoot 绑定 SafeArea 下的 Content，遮罩先淡入，内容晚 0.08 秒滑入。关闭时只滑动内容，根节点原地淡出。暂停面板只做淡入淡出。新的全屏窗口需要检查遮罩是否为内容容器的同级节点。

## 预制体和数据入口

- 菜单、模式选择、难度、设置、手册、关于和 Toast 在 `Assets/Prefabs/UI/System`。关卡里的 Canvas_GUI 连接同目录下的 `GameHUD.prefab`。按钮到 GameManager 的回调、角色和虚拟相机等跨场景对象引用留在场景实例上。
- 设置和手册由菜单与关卡共用。手册有两个滚动页，第一页展示玩法专用图标，第二页按游戏里的实际图像辨认道具。新增条目只需要修改目录和图标。
- `DisplayOptions` 保存帧率、画质和窗口模式。Android 的无限制以当前显示刷新率为目标，系统仍可受刷新率、功耗和温度限制。流畅减少环境粒子、阴影和后处理，默认保留场景基准，极致增加局部光、阴影和调色。
- 进关、重生、重新出发和返回营地统一使用 `SceneTransit.Go`。加载界面在 `Assets/Resources/UI/Loading.prefab`。选择教学、暂停或结算时调用 `SceneTransit.Prewarm`，只预取下一套 LoadingPose 及可选食物，随机避开上次动作。未预热就切换时先等首帧就绪。预制体根节点和 SafeArea/Content 上各有一个 CanvasGroup，默认透明，Actor 默认禁用且不挂占位图。约 0.44 秒内先淡入底色再显示内容，内容完全可见后至少停留两秒。目标场景激活并完成首帧布局后，用约 0.56 秒先收起内容再淡出底色。更新角色动画后可在 Unity 的 Tools → 暮色营地 → 重建加载动画 中更新六张图集和时间轴。
- Addressables 的 Audio Group 按资源分包。切场景先停止旧音源，释放不用的音频句柄，保留公共按钮音效。只预取目标场景所需的起始音频。新增关卡时需同步更新 PrepareScene 和地图音乐地址。正式发布前需为目标平台重新构建 Addressables 内容。

## 游戏文案

营地对白保存在 `Assets/Resources/UI/camp-lines.json`，详见[暮色营地](主菜单地图系统.md)。通用文案保存在 `Assets/Resources/UI/words.json`，按键名读取。固定标签挂 `UiCaption`，状态变化用 `GameWords.Get`。加载提示用连续的 tip0、tip1、tip2 等键。手册保存在 `Assets/Resources/UI/Guide/catalog.json`，移动端可用 mobileSummary 和 mobileBody 覆盖操作说明。

按钮用动作，提示说明接下来能做什么，手册先讲玩法再讲条件。句末省去句号，不用间隔号装饰标题。角色台词可以保留问号和感叹号。数值、触发条件和风险要和实际玩法一致。电脑版写键鼠操作，移动版写点按和拖动。

修改 JSON 后重新进入 Play 即可读取。使用 Tools → 暮色营地 → 同步文案到预制体，可更新静态标签和列表预览。动态数值、随机提示和难度说明在运行时读取。

## 后续扩展

- 将UI注册表的资源提供方式抽象为Prefab和Addressables两种实现。
- 为Toast、浮层和列表项接入现有 `ObjectPoolManager`。
- 复用现有实例策略与页面栈，按需扩展异步打开回调。
- 在现有窗口动画上补充中断与反向播放测试。

## 新手教学与编辑器存档

- 主菜单调用 `UIManager.OpenUI("Modes")`。可进入教学，另外两张模式卡禁用。首次推荐只读 `Tutorial.Entered`，教学真正加载后才写入。抵达终点单独写 `Tutorial.Completed`。难度面板留给后续正式模式。
- [教学场景](../Assets/Scenes/2_Tutorial.unity)沿用 GameHUD。教学蒙层和临时背包分别用 `TutorialOverlay.prefab` 和 `TutorialBag.prefab`。运行时剧本在 [tutorial.json](../Assets/Resources/UI/tutorial.json)，模式卡文案在 [words.json](../Assets/Resources/UI/words.json)。Fusion Pixel 已开启多图集，避免首张图集写满后新汉字显示为空白。
- 退出 Play 后选 **Tools → 暮色营地 → 清理存档**。点击即删除当前项目编辑器中的教学记录和旧重生点，不留备份，保留画面、窗口和声音设置。不会清理独立运行的 Windows 游戏或 Android 设备数据。
