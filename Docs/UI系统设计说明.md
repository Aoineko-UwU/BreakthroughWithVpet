# UI系统设计说明

## 目标

新UI系统只管理非HUD界面。游戏中的角色血条、道具栏、地图进度等HUD继续由游戏场景和HUD脚本管理，不进入UI栈。

## 核心结构

- `UIManager`：全局常驻入口，提供 `OpenUI`、`CloseUI`、`CloseTopUI`、`CloseAllUI` 和 `GetOpenUI`。
- `UIRoot`：运行时创建的常驻Canvas，按 `Screen`、`Modal`、`Popup`、`Toast` 分层。
- `UIRegistry`：ScriptableObject注册表，保存UI Key、Prefab、层级、实例策略和场景切换行为。
- `UIWindow`：所有窗口的生命周期基类，业务窗口只实现自身内容逻辑。
- `UIStack`：每个层级独立维护窗口栈，`CloseTopUI` 按 Toast、Popup、Modal、Screen 的优先级关闭。
- `UIAnimation`：窗口打开和关闭的统一动画组件，支持淡入、缩放和四方向滑入；使用DOTween Pro执行。
- `UIMessageService`：气泡、提示和通知的统一调用入口。

## 调用示例

```csharp
UIManager.OpenUI("Settings");
UIManager.CloseTopUI();
UIMessageService.ShowToast("Saved", 2f);
```

业务脚本不应通过 `GameObject.Find`、场景路径或层级引用查找普通UI。需要新增界面时，创建挂载 `UIWindow` 的Prefab，再在 `UIRegistry` 中登记即可。

## 生命周期约定

1. `UIWindow.OnOpening`：打开动画开始前刷新数据。
2. `UIWindow.OnOpened`：打开动画完成后开始交互逻辑。
3. `UIWindow.OnClosing`：关闭动画开始前停止交互或异步任务。
4. `UIWindow.OnClosed`：窗口隐藏后清理临时状态。
5. `UIWindow.OnFocused`：复用已打开窗口或重新置顶时刷新数据。

## 当前实现范围

当前已接入全局UI根、注册表、分层栈、基础动画和Toast消息闭环。`Assets/Prefabs/UI/System/Toast.prefab` 已登记为 `Toast` 示例。

主菜单、设置、关于、引导、暂停和结算界面暂未迁移，HUD明确保持独立。下一阶段先制作一个可复用的设置窗口作为迁移样板，再按同一规则迁移其他窗口。

## 后续扩展

- 将UI注册表的资源提供方式抽象为Prefab和Addressables两种实现。
- 为Toast、浮层和列表项接入现有 `ObjectPoolManager`。
- 增加输入焦点、模态遮罩、重复打开策略和异步打开回调。
- 为每个窗口提供独立的 `UIAnimation`配置，并补充动画中断与反向播放处理。
