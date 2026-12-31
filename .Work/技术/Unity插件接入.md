# Unity 插件接入

[工作入口](../README.md)　[功能待办](../任务看板.md#插件相关功能)　[双端基础](Steam双端基础.md)

六个插件使用本地资源包，仓库保留版本校验、安装脚本、编辑器初始化工具和双端项目设置。第三方文件留在本机，换机后从有权使用的同版资源包恢复。已有的 DOTween Pro 沿用工程版本。场景、预制体和存档格式不依赖本轮新增组件。

## 换机恢复

在项目根目录执行。使用 Python 3.12 标准库，不需要安装依赖。资源包目录可以有子目录。关闭本工程的 Unity 编辑器再安装，确保插件文件和配套 `.meta` 都写完再导入。

```powershell
$source = Read-Host 'Unity 资源包所在目录'
python -X utf8 .Work/工具/接入Unity插件.py $source
python -X utf8 .Work/工具/接入Unity插件.py $source --install
```

1. [安装脚本](../工具/接入Unity插件.py)按文件名和 SHA-256 核对缺少的包，检查 GUID 后才写入 `Assets`。已存在的目录只检查标志文件，不覆盖、不自动升级。脚本跳过示例、旧版升级器、可选集成及包内项目清单，保留 `Assets/Plugins.meta`。同名包不一致时先核对来源。
2. 用 [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt) 指定的编辑器打开本工程。等脚本编译完毕，先确认 `Application.dataPath` 和活动场景。若有插件欢迎窗口，可关闭介绍页。按供应商要求处理授权。
3. 首次执行 **Tools → 暮色营地 → 插件 → 初始化六个插件**。它会补建 Text Animator 数据、调用 Shapes 的 URP 生成器、配置两套 Inspector。插件自身的生成流程会保存资源，先处理未保存的改稿。生成材质可能需要一些时间。
4. 等重编译完成，再执行 **Tools → 暮色营地 → 插件 → 检查六个插件**。控制台应显示「暮色营地六个插件检查通过」。核对普通 `ItemData` 仍由 EditorAttributes 绘制。如有疑问，重启编辑器后再查。已配置的工程日常只需执行检查。
5. [初始化工具源文件](../工具/CampPluginSetup.cs)安装到 `Assets/Plugins/CampPluginSetup/Editor`。如需更新，先比较本机副本。升级插件时重新核对内部接口、目录、哈希和下表的适配，再复测两端。不要将多个版本或同源 ZIP 和导入包一起装入工程。

## 本地版本与分工

| 插件及安装位置 | 接入方式 |
| --- | --- |
| Graphy 3.0.5，`Assets/Plugins/Graphy` | 使用 `Prefab/[Graphy].prefab`。运行时程序集限 `UNITY_EDITOR \|\| DEVELOPMENT_BUILD`，沿用旧输入，移除未安装的 Input System 引用。发行代码不得无条件引用 Graphy |
| EditorAttributes 2.9.2，`Assets/Plugins/EditorAttributes` | 普通 Inspector 的属性绘制和字段检查。`ProjectSettings/EditorAttributes` 关闭构建前自动扫描，按需从 `Tools → EditorValidation` 手工检查 |
| UI Particle Image 1.2.2，`Assets/AssetKits/ParticleImage` | `AssetKits.ParticleImage.ParticleImage` 接入 UGUI。现有依赖解析为 Burst 1.8.21、Collections 1.2.4、Mathematics 1.2.6，不另装一套 |
| Text Animator，`Assets/Plugins/Febucci/Text Animator` | 文件名及安装脚本标记 2.3.0，包头标记 2.2.1，以安装工具锁定的原件为准。沿用 TMP 3.0.7。`Data` 下生成行为、出现效果、动作库、样式和 `Resources/TextAnimatorSettings.asset` |
| Odin Inspector and Serializer 3.3.1.12，`Assets/Plugins/Sirenix` | 使用 Editor Only 模式，`InspectorConfig.DefaultEditorBehaviour` 为 `None`。专用窗口显式使用 `OdinEditorWindow`。保留属性定义与 Addressables 扩展，游戏存档继续使用原读写流程 |
| Shapes 4.1.3，`Assets/Shapes` | 两个程序集根据 URP 版本启用 `SHAPES_URP`，移除 HDRP 引用，关闭自动管线切换。使用本包生成的 URP 材质。保留原 2D Renderer，未增加 Renderer Feature。先用组件式线段，需要即时绘制时再单独测试渲染通道 |

### 对游戏脚本的约束

- 开发工具和正式玩法分开。Graphy 自身也会统计和排序样本，性能复测须有关闭面板的对照。内存异常用真机快照定位，不能只看面板读数。
- 粒子和部分文字动效会消耗 `UnityEngine.Random`。正式随机模式按[关卡约定](../关卡/关卡设计与精灵模块.md#后续的两种模式)隔离玩法随机序列。奖励、金币和背包以业务操作成功为准，动画被中断也不得丢失或重发。
- 教学冻结时使用非缩放时间。[TutorialHUD](../../Assets/Script/Tutorial/TutorialHUD.cs) 继续控制打字、确认与翻页。新增效果不得拦截指针、改变安全区或修改原文计时。UI 改动同步更新预制体。
- EditorAttributes 和 Odin 不叠加到同一字段。保留 Unity 原生序列化、稳定 ID、现有 `Tooltip` 和 `.meta`。Odin 的仅编辑器设置不保证所有属性定义和模块都从 Player 中剔除。

## 已验证范围

基线为 Unity 2022.3.62f3c1、URP 14.0.12 的 2D Renderer、Addressables 1.22.3。使用本机同版包和当前工作树。

| 检查 | 结果 |
| --- | --- |
| 安装与复装 | 空插件目录首次安装 6 项，再运行新增 0 项，两次文件内容一致。现有插件目录和同名原件不被替换 |
| 主工程重载 | 六项检查通过。普通道具 `Food_Earth` 实际使用 `EditorAttributes.Editor.EditorExtension`。Odin 仅编辑器模式生效，默认接管范围为 `None` |
| 隔离预览 | Graphy 面板和管理器可加载，能创建 UI 粒子、TMP 动画和 Shapes 线段组件。Windows 编辑器报告 154 个生成着色器均支持，未发现着色器错误 |
| Player 脚本 | 在独立副本使用 `PlayerBuildInterface.CompilePlayerScripts` 编译 Android 和 StandaloneWindows64 的开发与发行配置。四组通过，每端开发版 40 个程序集，发行版 39 个，差异为 `Tayx.Graphy` |
| 限制 | 初次编译出现粒子旧纹理接口和 Shapes 旧 ShaderKeyword 接口的弃用警告。此次未构建完整安装包，未测 Android GPU、实际帧耗、触屏、长时间切场和真实包体。新增效果落地后按看板验收 |
