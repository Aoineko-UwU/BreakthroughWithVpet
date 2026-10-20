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

## 安全区约定

需要适配刘海、圆角和系统手势区域的界面，在根节点下创建 `SafeArea` 容器并挂载 `UISafeArea`。背景遮罩、全屏淡入淡出等装饰可以保留在安全区外；标题、按钮、面板和交互内容应放在 `SafeArea` 内。

`UISafeArea` 使用屏幕像素安全区转换为锚点，不依赖固定分辨率。画布继续使用 `CanvasScaler.ScaleWithScreenSize`，安全区组件只负责内容边界，不改变Canvas和HUD的排序关系。

### 安卓多分辨率布局

当前项目保持横屏配置，允许左右横屏旋转，不改变已有平台方向设置。适配分为三层：

1. 窗口根使用满屏拉伸锚点和单位缩放，仅承载窗口进退场动画。
2. `SafeArea` 根据设备 `Screen.safeArea` 调整内容范围；不在安全区外再叠加固定根缩放。
3. `Content` 使用 `UIContentFit`，在安全区内按设计宽高等比缩小；不会将超宽屏额外空间强行拉伸为更大的按钮。

主菜单的标题与按钮组使用 1920×1080 的设计容器，最大缩放为 1，保留原有内部布局；教程入口和版本号分别锚定安全区右侧与右下角。设置页设计容器为 500×310，空间足够时保持原有 1.5 倍视觉尺寸。其余窗口沿用各自设计尺寸和 24 单位安全边距。

新增页面应复用 `SafeArea/Content` 层级，不在按钮上添加 Canvas，也不要同时给窗口根和内容容器设置固定放大倍数。标题/说明的文本框需容纳字体的实际行高，不能仅按字号估计高度。

验证同时覆盖 Game 视图固定分辨率与左右非对称安全区模拟；模拟不能代替安卓真机对系统栏、刘海和触控的最终验收。

### GlassUI透明度分工

`GlassUI_Atlas.png` 保留原RGB、1024×1024尺寸、完全透明区域和28个切片/九宫格边框，只提高半透明像素的Alpha。转换为 `新Alpha = 1 - (1 - 原Alpha)^5`，普通面板底色从56/255提高到181/255；不重复执行该转换，以免越改越实。

最终可见不透明度约等于“贴图Alpha × Image.Color.a × CanvasGroup.alpha”。贴图提供较实的玻璃底材，控件通过 `Image.Color.a` 单独调整：

- 窗口/对话背景0.92、普通/小按钮0.90、关闭按钮/勾选框底板0.95。
- 滑条/滚动条轨道0.85，填充/把手/符号保持1。
- Toast背景0.98；游戏道具栏背景0.60，保留更多透景空间。
- 文字不随背景额外降低Alpha；游戏内8个暂停/结算按钮复用FusionPixel_Accent描边材质，提高浅色底上的辨识度。

保留既有RGB色调、字号、布局和事件；此轮仅优化游戏场景UI的视觉表现，不将旧游戏菜单或HUD迁入新的窗口系统。若需调整玻璃感，优先改对应预制体/场景Image的Color Alpha，不再修改切片或全局图集。

## 生命周期约定

1. `UIWindow.OnOpening`：打开动画开始前刷新数据。
2. `UIWindow.OnOpened`：打开动画完成后开始交互逻辑。
3. `UIWindow.OnClosing`：关闭动画开始前停止交互或异步任务。
4. `UIWindow.OnClosed`：窗口隐藏后清理临时状态。
5. `UIWindow.OnFocused`：复用已打开窗口或重新置顶时刷新数据。

## 当前实现范围

当前已接入全局UI根、注册表、分层栈、基础动画和Toast消息闭环。`Assets/Prefabs/UI/System/Toast.prefab` 已登记为 `Toast` 示例。

主菜单已整理为 `UI_Mainmenu`，主菜单设置已整理为 `UI_Settings`；两个预制体均包含 `SafeArea` 容器。两者都通过注册表动态生成，设置按钮使用 `UIManager.OpenUI("Settings")`，关闭按钮优先走窗口栈。
主菜单视图逻辑由 `MainMenuView` 负责，流程逻辑由 `MainMenuController` 负责，旧的 `MenuManager` 已移除。

关于、教程和难度选择通过注册Key `About`、`Guide`、`Difficulty` 打开，对应 `UI_About`、`UI_Guide`、`UI_Difficulty` 预制体。三个窗口沿用设置窗口的GlassUI面板、标题材质、关闭按钮，以及普通按钮预制体。主菜单控制器只负责打开入口和进入游戏的流程，窗口不保存场景对象引用。

教程两页放在同一窗口内切换，每页可以拖动或滚轮滚动，翻页不额外压栈。关于窗口保留原图片内署名及内容。难度窗口点击难度后持续显示说明，点击“开始游戏”确认后退场；退场完成才调用本次打开时传入的游戏启动回调，关闭返回不改变游戏难度。

三个窗口的内容容器使用 `UIContentFit` 在 `UISafeArea` 内等比适配设计尺寸。窗口根保持单位缩放，内容缩放与窗口滑入滑出分开控制，不额外附加Canvas或全屏有色输入遮罩。

菜单场景退出时，主菜单注册窗口按 `closeOnSceneChange` 关闭并销毁；动画清理限定在菜单自身，不会终止其他窗口的DOTween动画。暂停、结算界面和游戏HUD不属于这次菜单迁移。

### 迁移与维护

本轮通过 Unity MCP 在编辑器内直接创建和验证资源，先备份场景及注册表，再移除旧场景面板。一次性菜单迁移工具和已完成工作的字体生成工具已删除，项目不保留迁移菜单。

以后直接编辑窗口预制体；普通按钮保持与 GlassUI 按钮预制体的关联。修改后检查注册项、安全区、组件、事件目标及字体图集，并运行验证窗口往返、教程滚动翻页、难度确认、返回取消及窄屏安全区。工作证据保存在忽略目录 `.codex-work/Reports/`。

## 后续扩展

- 将UI注册表的资源提供方式抽象为Prefab和Addressables两种实现。
- 为Toast、浮层和列表项接入现有 `ObjectPoolManager`。
- 增加输入焦点、模态遮罩、重复打开策略和异步打开回调。
- 为每个窗口提供独立的 `UIAnimation`配置，并补充动画中断与反向播放处理。
