# Forest 美术制作

[浏览 28 个切片、洞口和平台](森林小样/评审.html)　｜　[打开教学预览](森林小样/森林教学一览.png)　｜　[小样试验记录](森林小样/说明.md)

![营地、林坡、梯子和终点](森林小样/森林教学一览.png)

## 定稿依据

以通过评审的第二版「林灯湖岸」为准。森林十关共用环境美术，通过地形长度、障碍组合和布景变化调整节奏。营地沿用菜单帐篷、篝火帧和暮色天空。终点固定为金色杆头、珊瑚色三角旗和奶白猫脸，旗杆根部对齐终点标记。保留走到终点的判定。中途检查点避免使用同一面大旗。

四格图来自 Unity 教学关相机预览，隐藏 HUD，放入同一行走帧比较角色比例。上排是帐篷营火和连续下坡，下排是梯子长台和终点。关卡内的挂灯树、桦木、灌木、菌菇、倒木和苔石共用一套笔触。角色前后留出可读的轮廓，树干避开弹簧、交互物和梯子。跨越高差的树根和整块石头移到平地，避免悬空。

## 画法和色板

- **轮廓**　先用原生像素画行走线和大形。树冠分成错位的前后叶团，枝条从主干伸进叶团。亮叶只放在迎光面和叶束转折处。柳条长短疏密错开，冷杉枝叶向下分层。树干和岩石先分出暗面，再补树结、切口和根须。
- **用色**　以暮色暖天衬冷色森林。岩层阴影 `#19182E`、`#25223E`、`#392B49`，树干 `#593551` 与 `#794058`，树叶 `#20374A`、`#26505A`、`#347468`、`#659361`。仅在红叶、旗面、灯和蘑菇上点 `#CF5845`、`#FFB461`、`#FFDC83`。草面比下方岩层亮，近景避免均匀描亮边。
- **远景**　山峦、湖水、林线保持低对比，湖岸两端逐行同色。天空与日轮独立，远景随镜头轻微平移。菜单森林远山、湖泊、松林仍分层，日月在它们后方移动。其他三主题的菜单使用原有风景裁出的过渡远景。
- **统一网格**　Forest 新近景每世界单位 24 像素，Point 过滤、无压缩、无 mipmap。禁止将同一地面横向压短，禁止给像素块补半透明抗锯齿。主菜单素材沿用自身导入设置，移至教学按 1/24 等比换算。教学木板、梯子、树梢长台单独画，子精灵抵消父物体的历史缩放，原触发器和站立面不动。
- **头像**　`cat.cjs` 每张 40 × 40。五张最后七行共用下颌与衣领。惊讶用短小开口，困倦用闭合弧线。检查眼、嘴、下巴间的肤色留白。见[表情表](新手教学/神秘猫表情.png)。

## 资源与碰撞

| 入口 | 内容 |
| --- | --- |
| [Forest 原图](../Assets/Textures/Map/01%20Forest) | 512 × 512 透明图集，28 个紧凑切片，沿用原切片 ID。另有小灌木、480 × 300 湖岸、木梯、木板和长台 |
| [环境预制体](../Assets/Prefabs/Map/EnvAtlas/Forest) | 28 种摆件，各有普通与镜像版。02 已换成 TrailFlag。旗杆和苔石固定，树叶和蕨类使用植被材质 |
| [连续路面](../Assets/Prefabs/Map/Modules) | Glade、Meadow、Bank 分别长 12、10、9。Rise 升 3，Hollow 下凹 1.5，Descent 降 3。入口原点对齐上一段出口，根缩放 1 |
| [洞口与平台](../Assets/Prefabs/Map/Modules/Forest) | Arch 是石拱洞顶，洞下另配平地。Step、Ledge 是大小单向落脚面。Canopy 是 11.5 宽的树梢木台。Ladder 提供梯子触发器。LanternGrove 保留定稿样板 |
| [教学布景](../Assets/Prefabs/Map/TutorialGrove.prefab) | 72 个环境实例与 12 段地面。槽位、教学道具、梯台触发器、相机、帐篷和火留在教学场景。编辑时把预制体临时拖到原点对位，勿把副本保存回场景 |
| [校验工具](../Tools/CampArt/verify.cjs) | 四主题 18 段基础路面，Forest 6 × 6 加另三主题各 4 × 4，共 84 种同主题拼接 |

所有地面用手配矩形或多边形。平台的碰撞、梯子触发器和布景分别维护。藤蔓、伞盖、蘑菇和树梢不参与地表判定。复制模块时显式检查入口出口、净空、角色飘落和放置提示。

## 可重复制作

在仓库根目录使用 Node 24。工具只装在工作目录，Windows 和 Android 均直接使用导出的精灵。

```powershell
$work = '.codex-work/Previews/Grove10'
npm install --prefix $work --ignore-scripts --no-audit --no-fund --save-exact fast-pixelizer@1.5.0 @xprite/pixelate@0.2.3
$env:NODE_PATH = (Resolve-Path "$work/node_modules").Path
node Tools/CampArt/finish-grove.cjs "$work/art"
node Tools/CampArt/forest.cjs
node Tools/CampArt/verify.cjs
```

1. [pixel.cjs](../Tools/CampArt/pixel.cjs) 提供整数点、折线、多边形和 PNG 读写。[grove.cjs](../Tools/CampArt/grove.cjs) 共享叶团、苔面、树藤、灯具和石块。先在网格上构图，固定种子决定细节分布，避免从大图降采样得到宽窄不一的像素块。
2. [finish-grove.cjs](../Tools/CampArt/finish-grove.cjs) 把头像和样板写入指定的临时目录。[fast-pixelizer](https://github.com/handsupmin/fast-pixelizer) 整理头像轮廓、统计孤点，[Xprite](https://github.com/rhinoc/xprite-pixelate) 清除场景孤点并按 OKLab 贴合调色板。显式保护表情、花蕊、叶尖和透明轮廓。单像素数量只用于定位问题。
3. [forest.cjs](../Tools/CampArt/forest.cjs) **会重写正式图集、切片坐标与枢轴、六段路面、湖岸、三件木构件和两份交互分镜的坐标表**。图集按现有导入表的 01–28 顺序重排。重画前先检查本地差异，导出后复核 prefab 的 sprite ID。保留无损 PNG，禁用任意比例打包。[vistas.cjs](../Tools/CampArt/vistas.cjs) 单独导出其他三主题的菜单远景。旧 `render.cjs` 已跳过 Forest。
4. 在原尺寸及 2×、4× 上检查横向亮条、竖向断色、悬枝、重复碎色、裁边与透明像素。再用同一相机查看起点、坡面、平台与终点，确认树桩和火焰留出间隔、旗尖和柳枝分离。已核对 1920 × 1080 编辑器画面。Android 真机、Windows 可调窗口和整关连走需另测。
