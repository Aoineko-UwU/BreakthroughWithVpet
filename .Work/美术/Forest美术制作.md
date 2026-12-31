# Forest 美术制作

[浏览 28 个切片、石桥和平台](森林小样/评审.html)　｜　[打开教学预览](森林小样/森林教学一览.png)　｜　[小样试验记录](森林小样/说明.md)

![营地、林坡、梯子和终点](森林小样/森林教学一览.png)

## 定稿依据

以通过评审的第二版「林灯湖岸」为准。森林十关共用环境美术，通过地形长度、障碍组合和布景变化调整节奏。营地沿用菜单帐篷、篝火帧和昼夜天空。首次进入营地与教学从明亮的午后开始。终点固定为金色杆头、珊瑚色三角旗和奶白猫脸，旗杆根部对齐终点标记。保留走到终点的判定。中途检查点避免使用同一面大旗。

四格图来自 Unity 教学关相机预览，隐藏 HUD，放入同一行走帧比较角色比例。上排是帐篷营火和连续下坡，下排是梯子长台和终点。关卡内的挂灯树、桦木、灌木、菌菇、倒木和苔石共用一套笔触。角色前后留出可读的轮廓，树干避开弹簧、交互物和梯子。跨越高差的树根和整块石头移到平地，避免悬空。

## 地貌与日照校订

[原生像素对照](森林小样/地貌对照.png)　[连续拼接](森林小样/组合模块.png)　[菜单与教学昼夜](森林小样/森林昼夜.png)

| 观察依据 | 本轮处理和复核方式 |
| --- | --- |
| SLYNYRD [侧视地形](https://www.slynyrd.com/blog/2020/5/21/pixelblog-28-side-view-tiles)和[岩石刻面](https://www.slynyrd.com/blog/2019/1/22/pixelblog-13-rocks) | 大块面先定走势，断角顺受力方向，草根从表土绕石下探。Glade 有 5 种，Meadow 有 2 种。试铺连续 3 段看裸岩位置、亮带长度和根系间隔，再叠树木 |
| 美国国家公园管理局的[天然拱形成](https://www.nps.gov/arch/learn/nature/geologicformations.htm)和 [Wood Database 木纹](https://www.wood-database.com/wood-grain-texture/) | 岩体沿裂隙风化，桥腹留出透景区，两端岩脚承重。大小台各有独立重心。木梯和台面沿材质走向画年轮、节疤和绑扎处暗面 |
| SLYNYRD [风景分层](https://www.slynyrd.com/blog/2018/11/16/pixelblog-11-landscape-pixeling)和[水面倒影](https://www.slynyrd.com/blog/2018/10/12/pixelblog-10-water-in-motion) | 两侧峰高错开，远层压低反差。波纹按水深切断山影。日月和反光独立，只让亮纹落在两岸之间 |

白天从浅青天顶 `#52BDD3` 过渡到浅金地平线 `#FFF2BB`，以雾绿 `#96C8A2`、松绿 `#34614D` 和碧水 `#74C7BE` 承接原版暖色帐篷、草地金边和树干。黄昏与夜间保留暖灰山脉和蓝紫背光。四对远景逐像素复核透明遮罩，避免日照过渡重影。近景不套全屏色滤镜。微光的 41 × 41 软遮罩保留 32 档透明度，其余硬边稿只允许全透明或实色。

### 草土与石桥

[石拱改前与改后](森林小样/石拱对照.png)　[桥下与桥顶](森林小样/桥上下层.png)　[苔山预制体](../../Assets/Prefabs/Map/Modules/Forest/Forest_MossHill.prefab)

- 参考[澳大利亚国家植物园的苔藓生长形态](https://www.anbg.gov.au/bryophyte/what-is-moss.html)和上表的侧视地形。苔藓成片聚成软垫，先画大小不一的弧面，再画几片草尖。光从右上方来，按坡向、植被密度和遮挡分配亮度。低处从 `#355B49` 的苔根过渡到 `#42303F` 的腐殖土，湿岸留更厚的暗部。先铺土，后画根，最后盖住根部。保留原来的岩块和木构硬边。
- 11 款正式地表按 24 PPU 绘制。画布上下各加 4 像素，图心、原点和实体折线保持原位。草垫高 0 至 2 像素，少量叶尖最高 4 像素。原生平地高度从 240 变为 248，坡面按高差另算。两端回到原高，检查整列颜色及 240 像素连续实心区域。样板地表和浮台使用原有留白。
- `Hollow.png` 仍是 `Forest_Arch` 的桥拱精灵。去掉了朝纵深的台阶和假出口，桥腹直接显示实际的湖岸和昼夜背景。只保留顶部原有碰撞。`Forest_Hollow` 另指下凹地形，二者不要混用。
- `MossHill.png` 用固定种子 9415 画出三道错开的岩脊，顶部以暗绿灌丛打破轮廓。`Forest_MossHill` 为独立布景，底部中心落地，使用 EnvAtlas 层、排序 −8。灯树小径用半尺寸实例，其余关卡可按视距等比缩放。
- 对照基线为 `d9b20af`。源稿沿用下文的 Xprite 和 fast-pixelizer 流程，按原尺寸和整数倍检查。Unity 静帧使用同一行走帧，在桥下、桥顶分别摆放作比例参考。走面由隔离的 2D 胶囊模拟复核。

## 画法和色板

- **轮廓**　先用原生像素画行走线和大形。树冠分成错位的前后叶团，枝条从主干伸进叶团。亮叶只放在迎光面和叶束转折处。柳条长短疏密错开，冷杉枝叶向下分层。树干和岩石先分出暗面，再补树结、切口和根须。
- **用色**　以暮色暖天衬冷色森林。岩层阴影 `#19182E`、`#25223E`、`#392B49`，树干 `#593551` 与 `#794058`，树叶 `#20374A`、`#26505A`、`#347468`、`#659361`。仅在红叶、旗面、灯和蘑菇上点 `#CF5845`、`#FFB461`、`#FFDC83`。草面比下方岩层亮，近景避免均匀描亮边。
- **远景**　山峦、湖水、林线保持低对比，湖岸两端逐行同色。天空与日轮独立，远景随镜头轻微平移。菜单森林远山、湖泊、松林仍分层，日月在它们后方移动。其他三主题的菜单使用原有风景裁出的过渡远景。
- **统一网格**　Forest 新近景每世界单位 24 像素，Point 过滤、无压缩、无 mipmap。禁止将同一地面横向压短，禁止给像素块补半透明抗锯齿。主菜单素材沿用自身导入设置，移至教学按 1/24 等比换算。教学木板、梯子、树梢长台单独画，子精灵抵消父物体的历史缩放，原触发器和站立面不动。
- **头像**　`cat.cjs` 每张 40 × 40。五张最后七行共用下颌与衣领。惊讶用眼线色的短弧，嘴部不填红色，困倦用闭合弧线。检查眼、嘴、下巴间的肤色留白。见[表情表](../关卡/新手教学/神秘猫表情.png)。

## 林木校订记录

[逐张对照](森林小样/评审.html#review)可切换原稿、灰度和浅色底。第一行是曾通过整图检查的量产稿，第二行是这次校订。成组缩略图容易掩盖树皮、暗部和重复笔触的问题。以后每个切片都按[项目图像规范第 9 节](../规范/AI图像生成与验收规范.txt)检查。

![上排校订前，下排校订后。依次为双桦、倒木、柳树、冷杉](森林小样/林木校订对照.png)

| 观察参考 | 在图中怎么处理 |
| --- | --- |
| 北卡州立大学 [纸皮桦](https://plants.ces.ncsu.edu/plants/betula-papyrifera/) | 桦树有单干和多干，树皮呈纸片状剥落。13 和 23 各画一套枝轴，保留短皮孔和翻皮，把等宽长条改成顺着分叉和树节的断痕。双桦保留一组绿叶，橙叶放到独立幼树上 |
| [The Wood Database 木纹](https://www.wood-database.com/wood-grain-texture/) | 枝节和分叉会改变纤维走向。08 倒木的裂缝弯过断枝和凹节，洞口下沿留冷色反光，侧皮和断口分开。06、21 两种树桩分别画腐空与锯切的端面 |
| 北卡州立大学 [垂柳](https://plants.ces.ncsu.edu/plants/salix-babylonica/) | 14 的主干先分叉，细枝从各自枝端垂落，远侧柳条沉入冠影，外侧叶片从右上受光。长短和透光缝按组安排 |
| 北卡州立大学 [香脂冷杉](https://plants.ces.ncsu.edu/plants/abies-balsamea/) | 15 保留尖顶、窄锥轮廓，左右主枝分别安排长度和下垂弧度，背面与近侧短枝穿插。第二轮去掉按列填色引出的竖纹，沿侧枝画成簇针叶 |
| Derek Yu 的[像素基础](https://www.derekyu.com/makegames/pixelart.html)与[常见错误](https://www.derekyu.com/makegames/pixelart2.html)、SLYNYRD 的[树木教程](https://www.slynyrd.com/blog/2023/5/22/pixelblog-44-top-down-trees) | 眯眼先读大明暗。控制叶簇尺寸，调整交接处的零散像素。俯视教程只参考叶束组织，侧视树冠逐株设计。相邻树脚不再重复同一丛花。挂灯树用方灯，树洞橡木用带提环的圆灯 |
| Proko 的[明暗与体积](https://www.proko.com/course-lesson/shading-light-and-form-basics) | 区分转折暗面、遮挡投影和反光。主光来自右上，在亮部保留密度变化。背光面合并色块，局部灯光只影响邻近枝干 |

### 复核范围

- [woodland.cjs](../工具/CampArt/woodland.cjs) 维护八株树和倒木。[understory.cjs](../工具/CampArt/understory.cjs) 维护林下物件、木箱、灌木和石块。采用原生网格坐标、逐物体骨架和固定种子。参考资料用于观察，未引入第三方美术原图。
- 28 个切片中重绘 27 个。02 终点旗逐像素不变。09 灌木的两个预制体指向独立 37 × 24 版本，同步绘制。所有切片尺寸、枢轴、ID 和碰撞保持不变。校订前图集仅放在本地评审目录中，不参与 Unity 打包。
- 使用 Xprite Pixelate 0.2.3 清理孤点并按 OKLab 限色，fast-pixelizer 1.5.0 分析色数及零散像素。单个颜色点可能是眼睛、高光或针叶，额外检查透明底上与周围八格均断开的像素。保留手工检查。
- Unity 编辑器抽查营地、林坡、梯台、终点及双桦林间五个视角。加载教学布景，绑定湖岸，固定一帧行走姿势核对尺度。隐藏 HUD 和运行时才赋图的拾取占位，未修改场景。56 个普通及镜像预制体引用与 72 个教学布景实例均核对。当前记录限于编辑器预览，移动端真机、植被动态与发布包需另验。

## 资源与碰撞

| 入口 | 内容 |
| --- | --- |
| [Forest 原图](../../Assets/Textures/Map/01%20Forest) | 512 × 512 透明图集，28 个紧凑切片，沿用原切片 ID。另有小灌木、480 × 300 湖岸、木梯、木板和长台 |
| [环境预制体](../../Assets/Prefabs/Map/EnvAtlas/Forest) | 28 种摆件，各有普通与镜像版。02 已换成 TrailFlag。旗杆和苔石固定，树叶和蕨类使用植被材质 |
| [连续路面](../../Assets/Prefabs/Map/Modules) | Glade、Meadow、Bank 分别长 12、10、9。Rise 升 3，Hollow 下凹 1.5，Descent 降 3。入口原点对齐上一段出口，根缩放 1 |
| [石桥与平台](../../Assets/Prefabs/Map/Modules/Forest) | Arch 仅有桥顶，桥下另配平地。MossHill 是无碰撞苔山。Step、Ledge 是大小单向落脚面。Canopy 是 11.5 宽的树梢木台。Ladder 提供梯子触发器。LanternGrove 保留定稿样板 |
| [教学布景](../../Assets/Prefabs/Map/TutorialGrove.prefab) | 72 个环境实例与 12 段地面。槽位、教学道具、梯台触发器、相机、帐篷和火留在教学场景。编辑时把预制体临时拖到原点对位，勿把副本保存回场景 |
| [校验工具](../工具/CampArt/verify.cjs) | 四主题 23 款路面，Forest 11 × 11 加另三主题各 4 × 4，共 169 种同主题拼接。另测两种样板地表的 4 种接法 |

所有地面用手配矩形或多边形。平台的碰撞、梯子触发器和布景分别维护。藤蔓、伞盖、蘑菇和树梢不参与地表判定。复制模块时显式检查入口出口、净空、角色飘落和放置提示。

## 只更新地貌

[地貌入口](../工具/CampArt/landforms.cjs)统一调用 [岩土](../工具/CampArt/strata.cjs)、[石桥与平台](../工具/CampArt/outcrops.cjs)、[木构](../工具/CampArt/joinery.cjs)、[湖岸与日照](../工具/CampArt/lake.cjs)和[挂灯树](../工具/CampArt/alder.cjs)。原生稿经 Xprite 0.2.3 清理离群像素并对齐色板，再用 fast-pixelizer 1.5.0 分析。固定的地表构图与种子在 `designs` 里，新增款式追加到末尾，以免改动原有种子序号。菜单背景与教学共用 [Environment](../../Assets/Textures/Map/01%20Forest/Environment)，湖面和前岸分层存放。

```powershell
node .Work/工具/CampArt/landforms.cjs --preview .codex-work/ForestPreview
# 检查预览和接缝后再写入工程
node .Work/工具/CampArt/landforms.cjs --write
node .Work/工具/CampArt/verify.cjs
```

## 可重复制作

在仓库根目录使用 Node 24。依赖按 [package-lock.json](../工具/CampArt/package-lock.json) 固定版本。定稿工具只装在工作目录，Windows 和 Android 均直接使用导出的精灵。

```powershell
npm ci --prefix .Work/工具/CampArt --ignore-scripts --no-audit --no-fund
node .Work/工具/CampArt/finish-grove.cjs .codex-work/Previews/Forest
```

先生成临时图。确认后用第二条命令只更新图集及独立花灌木。最后一步检查接缝和切片。

```powershell
node .Work/工具/CampArt/forest.cjs --preview .codex-work/Previews/Forest/atlas.png
node .Work/工具/CampArt/forest.cjs --atlas-only
node .Work/工具/CampArt/verify.cjs
```

1. [pixel.cjs](../工具/CampArt/pixel.cjs) 提供整数点、折线、多边形和 PNG 读写。[grove.cjs](../工具/CampArt/grove.cjs) 共享基础色板、灯具与石块，树冠复用 [woodland.cjs](../工具/CampArt/woodland.cjs)。先在网格上构图，固定种子决定细节分布，避免从大图降采样得到宽窄不一的像素块。
2. [finish-grove.cjs](../工具/CampArt/finish-grove.cjs) 把头像和样板写入指定的临时目录。[fast-pixelizer](https://github.com/handsupmin/fast-pixelizer) 整理头像轮廓、统计孤点，[Xprite](https://github.com/rhinoc/xprite-pixelate) 清除场景孤点并按 OKLab 贴合调色板。显式保护表情、花蕊、叶尖和透明轮廓。单像素数量只用于定位问题。
3. [forest.cjs](../工具/CampArt/forest.cjs) 按原有导入表绘制，保留切片坐标和枢轴。**无参数运行时还会重写所有森林地貌、日照和样板**。修改图集时使用 `--atlas-only`。`verify.cjs` 核查分镜、评审页坐标、透明留边和孤立像素，并比对八种树木中包含多色细节的 12 × 12 完全相同片段。它无法判断近似重复、光照、材质或接枝合理性。其他三主题的菜单远景由 [vistas.cjs](../工具/CampArt/vistas.cjs) 单独导出。
4. 在原尺寸及 2×、4× 上检查横向亮条、竖向断色、悬枝、重复碎色、裁边与透明像素。再用同一相机查看起点、坡面、平台与终点，确认树桩和火焰留出间隔、旗尖和柳枝分离。本轮按 1440 × 810 检查编辑器预览，含教学开场、坡、梯子、终点与固定机位的昼夜对照。Android 真机、Windows 可调窗口和整关连走需另测。
