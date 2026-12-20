# 视觉资产清单

## 0.7.3-alpha.6 引用核对

[资产引用表](plan/archive/0.7.3/acceptance/integration/art.csv)列出 Assets/Art 下的 PNG、GUID、直接引用文件数与样例路径。零直接引用需结合动态路径、编辑器源图与测试确认，详见[联合验收](plan/archive/0.7.3/acceptance/integration/README.md)。

## 0.7.3-alpha.5 战斗栏与窗口

[界面实景与检查](plan/archive/0.7.3/acceptance/ui/README.md)记录 8 张框体、8 张棋盘道具和 9 张状态图标的原位更新。图标沿用物品与状态配置中的 GUID。界面通过样式加载两张独立装饰，`ui_crown.png` 为透明翼饰，`ui_street.png` 复用已确认的街角原画。后者只用于启动背景。

## 0.7.3-alpha.4 角色与战斗表现

[实景与逐方向预览](plan/archive/0.7.3/acceptance/actors/README.md)覆盖 388 张角色帧及 26 张战斗素材。原 52 个角色源图路径和 GUID 保持，原有 21 个片段继续控制动作时间。玩家及三类怪物各有 12 个姿势，每个姿势 8 个朝向。守卫与铁壳尸傀共用帧表，商人使用 4 帧待机。商摊人物及描边共用 Merchant 控制器。

## 0.7.3-alpha.2 地表

[四类地表](maps/terrain-materials.md)各有两张 1254×1254 独立源图。原位替换后重新编译 256 个基础地块和 8 个变体。资源发布沿用 `maps/terrain/basic`。见[首件、拼缝与实景](plan/archive/0.7.3/acceptance/terrain/README.md)。

## 0.7.3-alpha.1 城镇试样

`Assets/Art/Sprites/Environment/Isometric/` 的四向石板、柱和通用墙拱见[拼装记录](plan/alpha-0.7.3/modules/README.md)。[实景与导入检查](plan/archive/0.7.3/acceptance/town/README.md)记录新图的尺寸、轴心及可见范围。两图均以 Sprite Single、Point、Clamp、无压缩、关闭 Mipmap 导入。

| 地图对象 | 资源与用途 |
| --- | --- |
| exit | TownGate 的两段通用拱换成 town_arch，保留出口旗帜。通用拱仍供独立模块使用 |
| tent、stock_rock | 沿用火盆石柱，移除横向偏移 |
| merchant | TownMerchant 复用商人与轮廓，后方新增 stall。原商人资源保留 |
| 玩家、掉落、界面 | 角色动画和物品图标复用，红蓝资源球由 HudController 实时绘制 |

## 0.7.2-alpha.4 HUD 图标

新增 `ui_icon_talent.png` 与 `ui_icon_pause.png`，用于天赋与暂停入口；背包 / 属性复用已有图标。两张均为透明96×96、Sprite Single / Full Rect、PPU64、Center、Point、无压缩 / Mipmap，固定 USS 引用。由1254原图按同一全画布LANCZOS规则导出，不按主体修剪；可见主体分别64×68与49×68px，中心偏差低于3px、四边至少12px，逐张审计无错误。见[生成记录](plan/archive/0.7.2/acceptance/compact-hud/art/generation-record.md)与[运行验收](plan/archive/0.7.2/acceptance/compact-hud/README.md)。

历史 `DarkFlare/Alpha 0.1.7` 菜单（视觉迁移预检、世界排序验证、应用特效导入合同、构建候选动画）已移除。对应脚本方法及自动特效导入处理仍保留，迁移记录不作为当前菜单操作指南。

## Alpha 0.3.4 装备增量

新增十三件装备独立图标与头部、手部、腿部、副手、项链、腰带六个空槽图标，正式装备池共二十件，固定 UI 图标共十八张。新图均为 96×96、Single / Full Rect、PPU 64、中心 Pivot、Point、无压缩 / Mipmap；装备最长可见边保持 72–80 px。十九张图片分别导入 Addressables，装备配置引用各自图标，空槽由 Theme.uss 绑定。完整 GUID、哈希及源图 / 成品审计见[资源审计](plan/archive/0.3.4/acceptance/equipment/art-audit.json)。下方旧批次数字仍为历史记录。

## Alpha 0.3.3 组件增量

新增 `ui_control_base.png` 与 `ui_slot_base.png`：1254×1254 完整原图、Sprite Single / Full Rect、PPU 100、中心 Pivot、Point、无压缩 / Mipmap，Border 32、Slice Scale 0.125。`Components.uss` 为 Main / Shell 共用按钮与物品槽皮肤入口；外框、详情和提示复用现有两张大底板。每张新图均有真实消费者，固定形状状态由 tint / border 表达。

详见[资产合同与验收](plan/archive/0.3.3/acceptance/ui-style/README.md)及[生成记录](plan/archive/0.3.3/acceptance/ui-style/generation-record.md)。本增量不改变下方历史迁移计数。

## Alpha 0.3.2 HUD 增量

新增 `Assets/Art/Sprites/UI/Frames/ui_hud_resource_base.png`，供生命 / 法力仪表共用。原生 1254×1254、Sprite Single、Full Rect、PPU 100、中心 Pivot、Point、无压缩 / Mipmap，Border 96、Slice Scale 0.125。由 `Hud.uss` 引用并通过原 GameRoot 依赖加载，不新增资源句柄；输入 Glyph 复用已有 8 张图片，样式抽到 `InputGlyphs.uss` 供 HUD 与 Shell 共用。

正式资源底板见[资产合同](plan/archive/0.3.2/acceptance/hud/asset-contract.md)及[审计与运行验收](plan/archive/0.3.2/acceptance/hud/README.md)。下方数量是 alpha 0.1.7 历史批次，alpha 0.3 底板增量单独记录。

## Alpha 0.3.0 窗口底板增量

新增 `Assets/Art/Sprites/UI/Frames/ui_item_window_base.png`，供背包、商店和打造共用：1254×1254 原生画布，Sprite Single、Full Rect、PPU 100、中心 Pivot、Point、None、Mipmap Off；四边 Border 96，USS Slice Scale 0.125。由 `Theme.uss` 引用，经 `GameRoot.uxml` 的依赖链加载，无独立 Addressables 句柄或新命中节点。

[组件规范](./ui-component-style.md)、[生成提示](plan/archive/0.3.0/acceptance/visual-pilot/generation-prompt.md)、[合同与验收](plan/archive/0.3.0/acceptance/visual-pilot/README.md)。旧四个 UI Frame 保留为历史独立资产；当前 GameRoot 的依赖扫描不再引用旧面板 / 槽位 Frame，下文关于旧绑定的记录仅代表 alpha 0.1 迁移时状态，不据此删除可能被其他工具使用的资源。

## 当前状态

- 状态：alpha 单图迁移、双层地表 Tile、掉落稀有度环与 alpha 0.1.7 多帧战斗特效已完成；该批次共 121 个独立 PNG，旧 SpriteSheet 与旧静态投射物已清理。
- 生产规范：[美术资产生成规范](./visual-asset-generation.md)
- 视觉规范：[视觉规范](./visual-style.md)
- 已归档计划：[alpha 0.1 美术资产单图迁移计划](plan/archive/0.1/plans/alpha-0.1-art-asset-migration-plan.md)
- 地表模块：[双层地表 Tilemap](./ground-tilemap.md)
- 初版返工历史：[阶段 5 美术资产规范收缩与返工](plan/archive/prototype/plans/initial-experience-optimization/phase-5-visual-asset-correction-plan.md)

项目自有运行时栅格资产统一为“一张 PNG、一个主 Sprite”。生产资产使用 `Sprite Mode: Single`，不再维护 SpriteSheet、人工 Rect、人工 Pivot 或 sub-sprite fileID。

## 生产资产

| 家族 | 数量 | 画布 / PPU | 路径 | 运行时用途 |
| --- | ---: | --- | --- | --- |
| 玩家动画帧 | 12 | 192×192 / 64 | `Assets/Art/Sprites/Characters/Player/` | Player Idle / Move / Attack / Hit / Death |
| 荒原游魂动画帧 | 12 | 192×192 / 64 | `Assets/Art/Sprites/Monsters/Basic/` | Monster Basic Animator |
| 裂爪猎犬动画帧 | 12 | 192×192 / 64 | `Assets/Art/Sprites/Monsters/Swift/` | Monster Swift Animator |
| 铁壳尸傀动画帧 | 12 | 192×192 / 64 | `Assets/Art/Sprites/Monsters/Heavy/` | Monster Heavy Animator |
| 八向补充帧 | 336 | 192×192 / 64 | `Assets/Art/Sprites/IsometricActors/` | 玩家与三类怪物的其余七向 |
| 商人动画帧 | 4 | 192×192 / 64 | `Assets/Art/Sprites/NPCs/Merchant/` | Merchant Idle Animator |
| 投射物与受击特效 | 23 | 96×96 / 64 | `Assets/Art/Sprites/Effects/Projectile/Arcane/`、`Assets/Art/Sprites/Effects/Hit/` | 飞行循环、独立命中、普通受击与暴击受击 |
| 掉落稀有度环 | 1 | 96×96 / 100 | `Assets/Art/Sprites/Effects/effect_loot_rarity_ring.png` | 世界掉落旋转圆环，由运行时按稀有度着色 |
| 装备图标 | 7 | 96×96 / 64 | `Assets/Art/Sprites/Items/Equipment/` | Addressables、世界掉落和全部物品 UI |
| 固定 UI 图标 | 12 | 96×96 / 64 | `Assets/Art/Sprites/UI/Icons/` | HUD、菜单、装备空槽、缺失图标 |
| UI 面板 / 槽位状态 | 4 | 独立精确画布 / 100 | `Assets/Art/Sprites/UI/Frames/` | 背包面板、默认、焦点、禁用状态 |
| 世界物件 | 12 | 384×384 / 181 | `Assets/Art/Sprites/Environment/WorldProps/` | 营地、道路、岩石、树木与打造区装饰 |
| 基础地表 Tile | 3 | 512×512 / 64 | `Assets/Art/Sprites/Environment/GroundTiles/Base/` | `GroundBaseTilemap` 5×5 全覆盖 |
| 地表细节 Tile | 3 | 512×512 / 64 | `Assets/Art/Sprites/Environment/GroundTiles/Details/` | `GroundDetailTilemap` 稀疏裂纹、碎石与灰烬 |
| 旧地表风格参考 | 1 | 512×512 / 64 | `Assets/Art/Sprites/Environment/VisualSlice/ground_slice.png` | 无运行时消费者，仅保留为风格参考 |
| 世界血条 | 2 | 64×8 / 64 | `Assets/Art/Sprites/UI/Phase5/` | 三种怪物的世界空间血条 |

`Assets/Art/Textures/Prototype/PrototypeSquare.png` 保留为 64×64、100 PPU 的非生产回退纹理；正式场景和 Prefab 不得依赖它。

## 家族合同

### 角色与 NPC

- 388 帧共用 192×192、64 PPU、Pivot `(0.5, 59/192)`。脚底投影中心位于距底 51 像素处，对应角色根下方 0.125 单位的原排序点。
- 同一姿势按固定俯角从模型渲染不同方向，光源不随朝向翻转。
- 画布为抬手、出手与倒地留出空间。遮挡判断使用玩家身体范围，避免扩大画布后误触发淡出。
- Player、Basic、Swift、Heavy、Merchant 根 Scale 继续保留 `0.80 / 0.75 / 0.90 / 0.75 / 0.80`，因为根节点同时承载 Collider 和子节点。该例外不能用于新资产。
- 历史文件名中的 `_se_` 表示动画源帧。荒原游魂源图仍朝左下，其他源图朝右下。等距显示按帧表选方向，平面预览保留原翻转规则。

### 投射物、图标与 UI

- 投射物交付画布固定 96×96；飞行主体 60×26，保持原显示尺寸。Projectile Prefab 根 Scale 0.25 保持不变。
- 掉落稀有度环交付画布固定 96×96、100 PPU、Center Pivot；可见圆环为 86×86 px，四边透明留白 5 px。运行时保持 Transform Scale 1，以 55°/s 匀速顺时针旋转，不再复用 UI 槽位框或缩放脉冲。
- 稀有度环使用同一张中性灰白 Sprite 着色：普通 `rgb(153,158,168)`、魔法 `rgb(92,138,220)`、稀有 `rgb(220,176,63)`、独特 `rgb(211,105,48)`，与 UI 稀有度语义一致。
- 12 个固定 UI 图标交付画布固定 96×96；全家族统一使用 0.30 导出因子，再按 Alpha 加权中心放置，不按单图缩放。
- 七件装备保持 96×96；只对战斧做整数平移以修正视觉中心，原路径、GUID 和 Addressables 所有权不变。
- 四个 UI Frame 保留原生像素与独立画布：面板 `534×527 / Border 98`，默认槽 `436×465 / 78`，焦点槽 `479×469 / 157`，禁用槽 `436×469 / 157`。
- `Theme.uss` 与 `Inventory.uss` 只引用独立主 Sprite；九宫格 Slice 继续由已冻结的组件 Border 驱动。

### 世界资产

- 12 个世界物件统一使用 384×384、181 PPU、Center Pivot；保留原主体像素，不按物件单独放大。
- 既有场景实例 Scale 属于布局意图，不在资产迁移中归一；场景位置、Collider、交互范围与排序保持不变。
- 三张基础地表 Tile 保持 512×512 Full-bleed，并通过共享边缘和对边一致性保证任意变体相邻；三张细节 Tile 使用同画布透明叠加。两层均不包含 Collider。
- 世界血条背景与 Fill 统一为 64×8。

## 当前审计

运行 `tools/visual_slice/run_asset_audits.ps1`。同名家族优先使用 [0.7.3 合同](assets/visual-assets/alpha-0.7.3/manifests/)，其余沿用原合同。报告写入 `Temp/VisualAssetAudits/current/reports/`。下列早期迁移结果只对应当时的素材，旧生成脚本不能用于覆盖本版角色帧。

## 早期迁移记录

- 确定性生成脚本：`tools/visual_slice/prepare_assets.py`
- 旧 GUID / fileID 与目标路径清单：`tools/visual_slice/asset_pipeline_manifest.json`
- 审计入口：`tools/visual_slice/run_asset_audits.ps1`
- 静态合同：`Docs/docs/assets/visual-assets/alpha-0.1/manifests/`
- 机器报告：运行审计时生成到 `Temp/VisualAssetAudits/alpha-0.1/reports/`，不纳入版本控制。

当时 20 份正式静态 family 合同覆盖 115/115 个非地表 Tile PNG，无重复、无遗漏；六张地表 Tile 使用独立 Pilot / Family 合同和边缘审计。alpha 0.1.7 另保留四份已确认 Pilot 合同作为逐帧生成依据，不重复计入正式覆盖；所有审计均未通过放宽阈值或逐图缩放资产。

关键量化结果：

- 固定 UI 图标视觉中心：x=48.116–48.283、y=48.110–48.397。
- 奥术投射物飞行帧可见范围为 52–60×18–26 px，视觉中心合同为 x=50–54、y=46–50，边缘留白不低于 12 px。
- 掉落稀有度环主体：80×80，视觉中心 `(48.016, 48.178)`，四边留白均为 8 px。
- 角色帧底部边距 3–5 px；Idle / Move 稳定组差异全部在冻结上限内。
- 世界物件最小边缘留白 12 px。
- 三张基础 Tile 的水平、垂直对边差值均为 0，跨变体共享边缘差值为 0；三张细节 Tile 的 Alpha 覆盖率为 13.7%–22.8%，四边留白均不低于 56 px。

## Unity 消费者

- 21 个 Animation Clip 引用 52 张独立角色 / NPC 帧；Animator Controller 的状态、参数和帧时间不变。
- Player、三类 Monster、Merchant Prefab 的根 Sprite 引用各自 Idle 00。
- `Projectile_Default.prefab` 原路径、Addressables key、物理根和 `0.25` 根 Scale 保持不变；飞行 Sprite 位于单位 Scale 的 `Visual` 子节点，由 6 帧循环 Controller 驱动。
- 投射物命中、普通受击和暴击受击使用三个独立特效 Prefab；`VisualEffectPool` 对每类预热 4 个、最多保留 24 个活动实例，0.25 秒后自动回收并在架构退出时统一释放。池根保持默认 `HideFlags.None`，由架构释放与场景卸载双重兜底；禁止使用会在 PlayMode 退出后进入无效场景的 `DontSave*` 标志。
- 玩家与三种怪物均通过独立 `HitEffectAnchor` 放置受击表现；五类主伤害 Tint 由统一色板解析，未命中、闪避、无伤害与治疗不会误播角色受击动画。
- 七个 Item ScriptableObject 与 Addressables 继续引用原装备图标 GUID。
- `SpriteAssetLoader` 通过 `Addressables.LoadAssetAsync()` 持有独立 OperationHandle，并用 `Addressables.Release()` 释放；`PrefabAssetLoader` 通过 `AssetReference.ReleaseAsset()` 释放并清空内部 OperationHandle。重复进入场景或复跑测试不会复用失效句柄。
- Addressables 编辑器 Fast Mode 的模拟加载延迟固定为 `0`；EditMode 集成测试先同步完成 Addressables 初始化，加载器也会在创建资源操作前检查已取消的 Token，避免非 PlayMode PlayerLoop 导致长时间等待。
- `LootPickup.prefab`、`CraftingStation.prefab`、三种怪物血条和 `Main.unity` 通过独立 Sprite 绑定。
- `LootPickup.prefab` 的 Halo 独立绑定掉落稀有度环，并由 `LootPickupVisual` 驱动持续旋转及四档稀有度着色。
- `Main.unity` 通过六个独立 `Tile` 资产构成 `GroundBaseTilemap` 与 `GroundDetailTilemap`；旧 `ground_slice.png` 不再参与运行时绑定。
- `Theme.uss` 使用 11 个已消费固定图标；`ui_icon_back.png` 作为当前未消费的语义资产保留。
- 12 个世界物件中的 ground cracked、ground dirt、stone path 和 ruined wall 当前未消费，仍按语义名保留。

## 迁移验收结果

`DarkFlare/美术资产迁移` 下的“仅校验”“应用导入与引用迁移”“校验并删除旧图集”菜单已移除。它们依赖 `tools/visual_slice/asset_pipeline_manifest.json` 的历史图集白名单；其中八张旧图集均已删除，而迁移预检仍要求旧图集存在并匹配 GUID，因此不能作为当前资产的常规校验入口。`VisualAssetSingleSpriteMigration` 代码与清单保留用于历史追溯，本次只清理菜单注册。

- `Assets/Art` 当前有 121 张 PNG、0 个 `Sprite Mode: Multiple`，`Assets/Art/SpriteSheets/` 已删除。
- 80 个旧 sub-sprite 的 75 个消费者已全部重绑，5 个未消费语义资产仍保留。
- 全部 PNG Importer 与画布、PPU、Pivot、Border、Point、None、Full Rect、Mipmap Off、Wrap 合同一致。
- 对 Animation、Prefab、Scene、USS、ScriptableObject 和 Addressables 的精准扫描未发现旧 Sheet GUID、路径或 fileID。
- 确定性生成检查为 `generated=80 changed=0`；16 份合同覆盖 92/92 个 PNG，结果为 0 errors / 0 warnings。
- 五个项目程序集均编译成功，Unity Console 清理后为 0 errors / 0 warnings；EditMode 104/104 通过。
- `Phase5VisualIntegrationTests` 17/17 通过；受 Addressables 加载器影响的 PlayMode 冒烟用例 1/1 通过。
- Addressables 加载器冷启动定向测试体耗时 `0.216s`，完整 EditMode 212/212 通过，总耗时 `9.08s`。
- 全量 PlayMode 的一次串行运行仍可触发既有测试顺序波动，失败用例单独复跑通过，不涉及旧 Sheet 引用。
- 运行时世界、角色、怪物、商人、打造台和 HUD 已在 16:9 画面复核；截图见 [`main-runtime-2560x1440.png`](./assets/visual-assets/alpha-0.1/acceptance/main-runtime-2560x1440.png)。
- 双层地表专项的 19 项 EditMode 与 1 项 PlayMode 验收通过；5×5 基础层、11 格细节层、无 Collider、排序和 40×40 视觉覆盖均由自动化校验。
- alpha 0.1.7 四个特效家族共 23 张 Sprite 的量化审计为 23 assets / 0 errors / 0 warnings；运行时定向合同验证飞行绑定、三个特效 Prefab、四个受击锚点、五类 Tint、命中语义和有界对象池均通过。正式 Main 中三类池预热 12 个，战斗后 18 个实例全部回收，退出后池根和实例均为 0；旧静态投射物与动态缩放冲击实现零依赖后已删除。
- 正式渲染已拆分为 `Ground`、`WorldObject`、`WorldEffect`、`WorldInfo`；七个世界 Prefab 与 Main 八个场景物件使用唯一 SortingGroup 和显式接地点，投射物 / 命中受击 / 战斗文字进入专用层，精准验证为 18 targets / 0 issues。完整合同见[世界渲染与稳定层级](./world-rendering.md)。
- alpha 0.1 综合验收为 EditMode 208/208、PlayMode 21 通过 / 0 失败 / 2 个上游忽略项；五个项目程序集均为 0 errors。三档 16:9 分辨率的 HUD、物品工作台、商店、打造与物品浮窗人工 / 自动边界验收通过。

## 掉落稀有度环生成记录

- 生成工具：内置 imagegen。
- Pilot 提示：单个深色奇幻掉落特效；中性灰白的细金属 / 奥术圆环，中心完全留空，四个方位带短尖角与少量不对称符文刻度，使旋转清晰可读；正交视图，无物品、无文字、无方框、无阴影；纯绿色色键背景。
- 处理：统一移除色键后，以完整源画布中心为基准使用 `0.875` 等比因子，再一次性导出 96×96；没有紧边裁切、逐图 fit、手工 Sprite Editor 调整或运行时比例补偿。
- 验收：`loot-rarity-effects.json` 为静态合同，结果为 1 asset / 0 errors / 0 warnings。
