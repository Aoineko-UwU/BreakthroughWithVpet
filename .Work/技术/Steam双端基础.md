# Steam 发行与双端基础

Windows 通过 Steam 分发本地程序和本地 Addressables 的方案已完成第一轮资源、存档和切场接入。Android 复用存档格式和游戏代码，构建各自的平台资源。此轮不包含 Steamworks 登录、云存档、安装包或上传。正式模式仍在开发中。

## 资源交接

[SceneContent](../../Assets/Script/Core/SceneContent.cs) 描述目标场景及资源地址。[AddressableManager](../../Assets/Script/Core/AddressableManager.cs) 按地址合并请求，使用具体类型区分精灵和音频，同地址必须始终对应同一类型。[SceneTransit](../../Assets/Script/UI/System/SceneTransit.cs) 保留两秒加载展示与进出渐变。切换时先停止旧音源，预热下一场资源。资源全部就绪后才能激活，新场景接管再释放旧引用。失败会清除失败句柄，等 0.3 秒自动重试一次。仍失败时点按或回车重试，Esc 或 Android 返回键尝试回营地。

| 生命周期 | 实际分组和持有者 | 回收规则 |
| --- | --- | --- |
| 常驻 | Audio Group 中 `button_` 开头的已请求音效 | 管理器销毁时释放 |
| 菜单 | Camp Forest 的远山、湖、松林和日照稿同包。Camp Vistas 的沙漠、山地、雪地各自独立。主题来自最近抵达的正式关卡 | 菜单只选择一个主题，教学不会覆盖已经记录的正式进度。进入森林时保留共用的 Lake 和 LakeDay，释放菜单专用句柄 |
| 主题 | Forest Shared 的湖岸及日照稿、地表变体、挂灯光斑、图集和植被材质 | 同主题续关复用，切换主题或回菜单时释放 |
| 单关 | Tutorial Route 的 `Level/Tutorial/Grove` 与按需音效 | 旧场景卸载后释放。不同玩法段不可在全局配置中硬引用独占精灵 |

森林关卡另预热菜单同址的湖面，近岸单独遮挡倒影。新地貌接入后已对照 47 个场景和 Resources 入口，未发现与 Addressables 重合的非脚本资源。下文包大小和加载记录属于先前的 P0 构建，使用已有包模式前须重建内容并复查报告。

`SceneContent.ForLevel` 为将来的正式壳场景提供入口。`LevelRoute` 挂在单关预制体根部，绑定出生点、终点、地图配置及背景渲染器。`GameManager` 只复制该关配置，进度范围来自标记点。正式场景尚未创建，给下面示例中的关卡配置、场景和地址登记好资源后才可使用。

```csharp
var route = SceneContent.ForLevel("Classic", "Forest/1-1", "Theme/Forest/Shore", "Level/Forest/1-1", "GameMusic");
SceneTransit.Go(route);
```

## 存档、旧记录和背包

本节记录当前单档实现及验证结果。[下一版存档设计](营地与存档.md#已确定的存档规则)改用三个独立存档位。切换格式时直接淘汰旧开发档，下面的单档迁移流程仅供维护旧版本时查阅。

[GameProgress](../../Assets/Script/Core/GameProgress.cs) 默认使用 `Application.persistentDataPath/Saves/local/progress.json`。接入平台后在进入菜单前调用 `GameProgress.SelectAccount`，传入十进制平台 ID。平台不可用时保留 local。账号切换应先退出本局。账号选择目前是接口，未接入 Steam 登录。

- 第 2 版记录账号、修订号、正文和 SHA-256 完整性摘要。校验用于识别意外损坏。正文只含教学进入与完成、正式关卡编号、永久小背包。画质、窗口、帧率和一次性重生记录仍在本机。
- 兼容旧版 PlayerPrefs 的 `Tutorial.Entered` 和 `Tutorial.Completed`。只有 local 可以迁移，确认文件提交后才删除旧键。兼容仅含教学字段的版本 1 JSON。
- 同目录写入 `.tmp`，刷新到磁盘后轮转 `.bak` 和主文件。启动时按修订号选择可校验的最新记录，备用副本可自动回写。无法安全读取或发现更高版本会阻止覆盖。编辑器「清理存档」仅删除当前账号的进度副本和重生信息，不清理设备设置。
- 教学赠品和格内物品随教学收回。正式首关使用 [SmallBagPickup](../../Assets/Prefabs/Map/SmallBagPickup.prefab)，只有 `Forest/1-1` 的桌宠进入触发器才可解锁。保存成功后开启单格，后续正式局自动启用。正式 HUD 需要一个索引等于普通栏格数的背包格。地面道具优先入空背包，再尝试普通栏。两者都满时保留在地面。

## 已验证和待验证

| 检查 | 结果 |
| --- | --- |
| 独立存档读写 | 编辑器「Tools / 暮色营地 / 检查存档读写」18 项通过，覆盖迁移、账号隔离、异常路径、永久背包、三种中断、文件损坏、版本升级与未来版本保护。使用独立临时目录 |
| Windows 本地内容 | Unity 2022.3.62f3c1，StandaloneWindows64，Addressables 1.22.3。报告 `buildlayout_2026.12.31.15.06.56.json`，构建摘要 `f33dec40fd14349917b283abfc4b6c5a`。共 60 个包，合计 5,961,498 字节，DuplicatedAssets 为 0 |
| 依赖交叉检查 | 菜单和教学场景加上 Resources 共 47 个根资源，和各组递归依赖对照后没有重叠的非脚本资源。已清理教学场景 7 个池化音源上的出水音效。单关布景包 15,667 字节，依赖森林共用包 124,954 字节。森林菜单包 29,006 字节 |
| 编辑器 Play | 选择 Use Existing Build，以隔离进度进入菜单、开始教学、返回菜单。实载 84 个子节点、12 段碰撞，检查无空精灵或缺失材质。核对教学背包放入与归还，测试进度切到 Desert 后菜单仅显示沙漠远景。随后微调少量树木、石头位置与远景接缝，重新构建并复查报告 |
| 资源生命周期 | 使用现有包和模拟清单切换 Forest/1-1、Forest/1-2、Desert/2-1。两次同键请求收到两个回调，续关取到同一湖岸实例，旧关独占音频释放，切主题后森林背景释放，按钮音效保留。故意缺失地址产生两次预期加载失败，换回有效地址后成功预热 |
| 后续实测 | 正式首关及第二关还没搭建。需用实际关卡验证拾取、跨局保留、续关、回菜单和双端峰值内存，补测低存储、断电、移动端切后台与返回键。尚未进行 Android 真机或 Steam 客户端验证 |

报告位于本地 `Library/com.unity.addressables/BuildReports`。本机编辑器实际目标为 Windows Player，构建窗口选项曾停在 Dedicated Server。本轮临时选用 Player 后恢复原选项。若出现 SBP 配置错误，先核对 Build Settings 的子目标。报告可视化窗口曾在生成时提示无法读取头部，已通过 `BuildLayout.Open(path, true, true)` 重开完整文件，和独立 JSON 解析结果一致。用于测试的内容状态文件不作为线上增量更新基线。
