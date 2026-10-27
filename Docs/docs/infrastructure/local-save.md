# 本地存档与 Session 恢复

Alpha 0.5.5 已联验 Schema 5 导航意图、城镇 / 野外跨进程继续与真实 Schema 4 夹具恢复，原输入保持不变；1000 单位的快照 / 序列化 / 持久保存 / 继续恢复耗时和托管内存观察峰值见 [I 保存测量](../plan/archive/0.5.5/acceptance/maps/i/performance.md)。

> 状态：已实现本地存档闭环；`alpha 0.4.0` 增加数量及金币物品迁移
> 最近更新：2026-10-27；接入core15紧凑地图与历史实例兼容，Save Schema 12 保持，普通 Play 与自动化测试路径分离

## 模块目标

本模块为当前 Main 玩法 Session 提供可验证的本地存档闭环：运行中捕获一致快照、提交 `auto` 槽位、在加载 Main 前完成读档预检、以独立 Restore 事务建立 Session，并在返回前台或应用退出前完成受控保存。

正式存档只写入 `Application.persistentDataPath/DarkFlare/Saves`。玩法 Model、System、Command、Controller 和 Session Initializer 不直接访问文件；UI 只调用当前 Session 的 `SessionSaveFacade`。

### Editor 试玩与测试隔离

2026-10-25 修复了普通 Play 被测试初始化切换到随机临时路径的问题。`PlayModeDataRunSetup` 通过 Test Framework 的程序集级 PrebuildSetup 声明当前测试运行；只有此标记有效时，早期运行时入口才安装临时设置 / 存档路径。普通 Play 使用固定正式路径，测试程序集加载本身不表示正在跑测试。

测试结束、错误或退出测试 Play 时解除标记并释放本轮路径安装；没有测试身份时，显式重装拒绝执行。普通 Play 两轮“保存 → 返回主菜单 → 停止 → 再进入 → 继续”已验证同一路径和物品实例身份，原正式文件已恢复并核对 SHA-256。实现与阶段总验收见[前置记录](../plan/archive/0.7.2/plans/save-path-isolation-plan.md)。不自动认领或覆盖历史临时档；直接点击 Unity Stop 不保证等待异步保存的边界保持不变。

## 分层与职责

| 层 | 主要类型 | 职责 |
| --- | --- | --- |
| 数据合同 | `SaveDtos`、`SaveDataValidator` | 定义 Header、Profile、Run、摘要、集合上限与跨字段校验 |
| 序列化 | `NewtonsoftSaveSerializer` | 规范 JSON、严格 UTF-8、Payload SHA-256、Schema 迁移和强类型映射 |
| 路径 | `PersistentSavePathProvider` | 唯一读取 `Application.persistentDataPath` 并生成受控根目录 |
| 存储 | `LocalSaveStorage` | 单操作门禁、临时文件、持久写、提交代际、读后验证、备份回退和清理 |
| 快照 | `SessionSnapshotSource` | 在 Unity 主线程从精确 architecture generation 捕获冻结 DTO |
| 恢复预检 | `SaveRestorePreparer` | 使用当前 `ContentCatalog` 解析稳定 ID，构造不接触旧 Session 的 `PreparedRestore` |
| 恢复提交 | `RestoreGameSessionInitializer` | 预热资源、重建状态、提交新 Session；失败时按初始化事务回滚 |
| 协调 | `SaveCoordinator` | Profile 级单写者、Dirty revision、请求合并、PrepareContinue 和退出 Flush |
| 玩家入口 | `SessionSaveFacade`、`GameMenuController`、`ApplicationFrontEndController` | 对当前 generation 暴露保存；在 FrontEnd 二次确认删除 `auto`；跨 Session 操作由 Scene Flow 负责 |

`ApplicationHost` 拥有 PathProvider、Serializer、Storage 和 Profile 级 Coordinator；每个 Running Session 只绑定一个 generation-bound Snapshot Source 与 Facade。Session 停止时先解绑这些入口，再释放场景与架构。

## 恢复后的物品图标

资源预热包含当前正式目录的物品图标，与新建Session共用收集入口。存档未包含的道具在继续后掉落或购买时，也能直接在现有物品UI显示；原有资源校验和Session owner释放合同保持。修复不修改Save / Settings Schema或core内容版本，见[物品UI图标合同](../item-ui-workbench.md)。

## 双地图保存与兼容

Schema 4 起保存当前 `ActiveMapId / MapRevision / MapRandom` 和非活动 `FrozenMaps`；当前图使用原怪物、掉落、刷怪与状态字段。物品保持唯一总表，冻结图参与全局身份、分配器、归属和容量校验。core 5→6 追加正式地图；Schema 3→4 将历史 Main 映射到野外，Schema 4→5 补充导航意图，保留原地图随机流和商人库存。恢复预检拒绝未知地图、修订冲突和无通行净空的位置，不改写源文件。

Schema 7 在活动图与冻结图各加入 Boss 名额，并在 Boss 怪物记录中保存阶段、动作、锁向、剩余距离与冷却。Schema 6→7 将所有旧版已访问图标记 `LegacyAbsent`，不会回图时意外补 Boss；未知地图修订仍拒绝，野外旧 r1 仅按已登记的 Boss 点位新增映射升为 r4。core 7→8 是守卫 Boss 追加内容迁移，不改旧实例、掉落或随机流。

Schema 8 为有限刷怪保存计划种子、批次激活、怪物预选类型与种子、Pending / Alive / Defeated 名额和存活实例映射。Schema 7→8 把旧已访问图标记 `LegacyPreserved` 并停止补满，不推测历史击杀；首次访问新图建立有限计划。野外已知 r1 / r4 按语义哈希升为 r9，r7 的有限计划扩容时保留已有 12 名额及进度，其他旧修订拒绝。core 8→9→10 升级内容目录，保留旧怪物、Boss、掉落与随机流。

Schema 9 为活动图新增 `ActiveMapEpoch`、冻结图新增 `InstanceEpoch`。8→9 迁移将已访问图代次置 0，不改变怪物、Boss、掉落或随机通道。只有明确手动重置才开启下一代次：候选图与源图组成一份完整快照，在保存协调器排他门禁下提交。落盘前失败恢复旧状态；落盘后清理失败按 Fatal 处理。详见[手动重置模块](../behavior/map-reset.md)。

Schema 10 将[棋盘道具](../skill-board/items-installation.md)实际变体放入统一 Items 表，Profile.SkillBoard 引用柴薪安装、连接、嵌入与[瓶专栏](../skill-board/energy-bottles.md)。棋盘和背包共同进行唯一所有权预检；瓶内能量、节点效果、坐标、方向及生成合同按实际结果恢复。9→10 初始化空棋盘（所有者为 Profile.PlayerId）与空专栏，旧物品扩展为 null，保留单技能、冷却、资源和 RNG，不重掷或补发。core 10→11 仅追加内容兼容，Settings Schema 1 / 地图 V4 不变。

长期夹具 `save-v9-migrated-player.json` 从已发布真实 Schema 5 玩家档 `save-v5-navigation.json` 经原有 5→9 迁移导出，不是 Schema 9 原生捕获。其校验值使用原规范 JSON / SHA-256 算法重新计算，来源见迁移 manifest；测试验证 9→10 与完整恢复 / 再保存往返。

Schema 11 保存 Profile.Growth 的成本合同、余额、累计与可用点数、三属性分配及激活实花点数。10→11 添加空成长，不改旧棋盘 / 瓶能量 / 技能冷却；core 11→12 接入角色引用的非独立成长配置。恢复先建立成长来源、装备与状态的属性，再恢复绝对资源，防止按旧上限裁掉生命 / 法力；临时中心选择不入档。

Schema 12 将玩家六火焰槽和普通技能剩余冷却放入 `Run.Player.Skills`，火焰实例冷却在统一物品扩展中保存。11→12 只映射已发布 `skill:basic_projectile` 到当前武器普通技能入口，保留原等待时间、空六槽，不补道具或成长点；未知历史技能明确拒绝。core 12→13 追加两种武器普通技能。恢复预检先验证火焰唯一槽 / 所有权 / 点亮和有限非负冷却，Detached 火焰在预热期间冻结剩余时间，最终提交才启动；当前 Schema 缺失字段不回退旧迁移。详见[手动技能模块](../skill-board/manual-skills.md)。

保存捕获等待切图稳定，再取得状态时钟；切图等待既有状态捕获完成。写盘只使用已冻结 DTO，允许与后续模拟并行。返回前台先等既有保存结束，再提交退出检查点。FrontEnd 摘要预检与 Continue 共用协调器，继续请求等待摘要预检结束。完整冻结和所有权合同见[双地图模块](../maps/world-map-lifecycle.md)。

## 消耗品保存与兼容

core 13→14 接受默认大剑技能的三投射物 / 穿透配置增强，所有已登记早期内容版本可接续到 14。保持原物品、槽位、成长、冷却与随机状态，不修改 Save Schema 12；输入保持状态和飞行中投射物继续不入档。

统一使用事务只保存已提交的物品余量、角色资源和状态快照，不持久化半完成请求，也不会在读取时重放即时回血 / 回蓝。来源物品用尽后，其临时状态仍独立保存恢复。core v4 → v5 是追加内容迁移，保持 Schema 3，旧商人库存原样恢复，不补发新增药水。独立 Player 的退出重启与真实历史文件验收见[alpha 0.4.2 综合验收](../plan/archive/0.4.2/acceptance/item-use-acceptance/README.md)。

## 文件格式与 Schema

V1 文件格式固定为：

- `formatId = "darkflare-save"`
- `formatVersion = 1`
- `saveSchemaVersion = 12`
- 最大文档 16 MiB，最大 JSON 深度 64
- 最大物品 8192、每图怪物名额及存活对象 1024 / 全档 2048、世界掉落 4096
- Header 包含游戏版本、内容目录 ID / 版本、槽位、提交序号、UTC 创建 / 更新时间、Payload SHA-256 和显示摘要
- Payload 分为 `ProfileSaveData` 与 `RunSaveData`，所有引用使用稳定 ContentId 或强类型实例 ID

Serializer 使用项目已有 `Unity.Newtonsoft.Json`。写出前先把 Payload 转为按属性名 Ordinal 排序的规范 JSON，并把 Single 数值归一为 double 表示，再计算小写 SHA-256；这避免同一浮点值在 Single / Double 文本往返后产生伪校验失败。Header 不参与校验值。读取顺序为格式 / 槽位 / 提交序号检查、Payload 校验、Schema 兼容与逐级迁移、强类型验证。当前登记了历史 `0 → 1 → 2 → 3 → 4 → 5 → 6 → 7 → 8 → 9 → 10 → 11 → 12` 迁移，依次补充旧结构、物品数量、空状态图、双地图身份、默认导航意图、怪物行为、Boss 名额、有限刷怪、地图代次和空棋盘 / 专栏；未来 Schema 会被安全拒绝。

Schema 5 → 6 为当前及冻结地图怪物初始化行为版本 1：旧位置作为锚点、默认朝右、安全休眠态和原实例根种子，不推进任何既有 RNG。原攻击冷却保留。新快照保存前摇 / 后摇剩余时间及结算标记，恢复后摇不会重复命中；未知版本、非法阶段、非有限数和跨图目标在预检拒绝。core 6 → 7 仅更新追加配置的目录版本。真实历史输入为 `Assets/Scripts/Tests/Fixtures/Migration/save-v5-navigation.json`，来源及完整链见同目录 manifest。

禁止把 `UnityEngine.Object`、Asset GUID、Addressables 地址、资源路径、场景对象引用、显示文本或本地化 Key 写入存档身份。

## 存储布局与提交语义

```text
Application.persistentDataPath/
└── DarkFlare/Saves/
    └── auto/
        ├── <commitSequence>.save
        └── <commitSequence>-<unique>.tmp
```

- 槽位目录由 `SaveSlotId` 生成并再次验证不能越出存档根目录。
- 提交序号必须严格递增；目标文件使用 `CreateNew`，不覆盖已有代际。
- 数据先写入同目录唯一 `.tmp`，Flush 到持久介质，反序列化验证成功后再以不覆盖方式重命名为 `.save`。
- 启动加载先清理陈旧 `.tmp`，再从高到低验证代际；最高有效代际为 Current，次高有效代际为 Backup。
- 正常清理保留两份有效代际；无效代际只保留最高一份用于诊断。任何失败都不删除上一份有效存档。
- 当前代际损坏时可以从 Backup 恢复，并通过 `SaveRecoverySource.Backup` 明确告知调用方；全部损坏时返回 `NoValidGeneration`。

`LocalSaveStorage` 本身同步执行，Coordinator 把序列化和文件 IO 切到线程池。测试通过注入 `ILocalSaveFileOperations` 和临时根目录演练故障，不读取或覆盖真实玩家存档。

## 持久化状态

当前快照覆盖：

- Profile：玩家 ID、金币数量摘要、物品数量及完整关系图、背包尺寸 / 位置、十槽装备。默认背包 10×6，历史金币迁移可按需扩行。已发布四槽 `core` v1 存档经分离 DTO 内容兼容转换后恢复；新槽为空，不改写源档或重掷数值，未知未来内容仍拒绝。
- Run：Run ID 与怪物 / 世界掉落下一序号、全部登记随机通道及其消费位置。
- 玩家：内容 ID、位置、生命 / 法力、存活状态和有效属性。
- 怪物：实例 ID、内容、随机种子、词条实例、基础 / 有效属性、位置、资源、接触攻击剩余时间与导航意图。导航仅保存配置默认 / 模式覆盖、玩家 / 同图 Actor / 固定点 / None 目标和停止距离，不保存任何搜索缓存。
- 世界掉落：世界实体 ID、所含物品实例 ID 和位置。
- 商人：内容 ID、有序库存和买卖倍率。
- 刷怪器：地图模式、计划种子、批次激活及 Pending / Alive / Defeated 名额；旧示例场景仍使用运行标记与下一次生成剩余时间。
- 状态：玩家 / 存活怪物的冻结效果、来源、层数、逻辑时钟和周期相位；先恢复属性投影再恢复绝对资源，不重复抵抗或首跳。完整合同见[状态生命周期](../status-lifecycle-ui.md)。

不持久化 UI 焦点、Hover、拖拽状态、展开页、动画播放进度、在途投射物、特效、音频实例或纯缓存。恢复后由持久状态和当前配置重建这些瞬态表现。

## 运行流程

### 保存

1. `SessionSaveFacade.SaveAutoAsync` 校验自己仍属于当前 Running Session。
2. `SaveCoordinator` 在主线程调用 `CaptureAsync`，以短暂暂停租约分帧结清状态积压并捕获一致快照；取消时释放租约，IO 阶段不暂停玩法。兼容不需要准备的同步快照源。
3. 同槽位当前写事务继续运行；密集请求最多形成一次待重捕获，每个调用者保留独立且恰好一次的完成结果。
4. 线程池读取上一有效代际、生成严格递增序号并提交新文件。
5. 只有当前 generation 的成功提交才更新已持久化 Dirty revision。

### 继续游戏

1. Coordinator 先等待已经接受的写事务收敛，再在线程池加载、校验、迁移并准备恢复图。
2. 文件、Schema、Payload 或 ContentId 预检失败时，Scene Flow 留在 FrontEnd，不加载 Main。
3. 预检成功后，Scene Flow additive 加载 Main，并让 `ApplicationHost` 使用 `RestoreGameSessionInitializer` 创建 Session。
4. Restore 事务预热资源、重建玩家 / 怪物 / 掉落 / 商人 / 随机 / 生成器状态，最后提交刷怪器并进入 Running。
5. 初始化取消或失败沿用 Session 事务回滚，不能部分提交或回写旧 generation。

### 新游戏

FrontEnd 通过 Scene Flow 使用 Main 场景配置创建 NewGame Session。新游戏不会预先删除或覆盖 `auto` 槽位，因此新 Run 在第一次成功保存前仍可继续旧档。

### 退出

正常桌面退出由 `Application.wantsToQuit` 门禁拦住第一次请求。`ApplicationHost` 依次关闭新请求入口、等待读取、捕获最终快照并在 5 秒内 Flush，然后才停止 Session、Profile 和 Application 作用域。Flush 失败或超时会进入结构化关闭结果，但不能无限阻塞退出。

`OnDestroy` / 应急关闭不等待，只关闭入口并保留已经原子提交的代际有效性；不承诺尚未提交的临时文件成为正式存档。

### 删除自动档

FrontEnd 只在无活动 Session、Coordinator 空闲且 Flow 为 `FrontEnd` 时开放删除。玩家二次确认后，`SaveCoordinator.DeleteSlotAsync` 只删除 `auto` 槽位内的 `.save` 与 `.tmp` 所有文件；槽位不存在按幂等成功处理。IO 部分失败返回结构化结果，Shell 重新 Probe 真实磁盘状态后再决定 Continue 是否可用，不显示虚假成功。删除存档不会修改 Settings。

## 错误与调用约束

玩家入口统一返回 `SaveOperationResult`，包含 operation、slot、`SaveErrorCode`、恢复来源、是否可重试、内部异常和提交序号。UI 只显示稳定错误语义，不展示完整存档内容或用户绝对路径。

主要错误类别包括：请求 / Session 不可用、取消、路径 / 权限 / 空间 / IO、提交失败、槽位不存在、格式 / Header / 校验失败、无有效代际、未来 Schema、迁移失败、内容版本 / 内容缺失、Payload 无效、Restore 预检 / 提交失败和 Flush 超时。

后续代码必须遵守：

- Controller 不得直接访问 Storage、Serializer、DTO 或保存根路径。
- Capture 必须在主线程无 await 完成；后台只处理冻结纯数据。
- 任何异步存档操作必须由 Application / Profile 生命周期 TaskGroup 拥有，禁止裸 `Forget()`。
- Session-bound 入口必须校验精确 host、Session、architecture generation；旧 continuation 不得更新新 Session UI。
- Load 与 Save 不并行操作同一 Storage；Continue 必须先完成预检，再停止当前 Session。
- 新增持久字段必须同时更新 DTO、Validator、Snapshot、PreparedRestore、Restore 提交、迁移夹具、测试和本文档。

## 运行时入口

当前玩家入口分为两处：

- Main 游戏菜单保存按钮通过 `SessionSaveFacade` 写入 `auto`。
- FrontEnd 的 Continue 只有 Profile 级预检确认 `auto` 有效时可用；NewGame 不删除旧档。
- FrontEnd 的删除自动档按钮必须经过共用 Modal 二次确认；删除后立即按 Probe 结果刷新 Continue。
- 返回 FrontEnd 必须先完成 `SaveBeforeExitAsync`；失败时保留当前 Session，并由 Application Shell 提供重试 / 取消。

这些按钮同时支持鼠标、键盘和手柄焦点，文本来自 Unity Localization String Table。

## 验证证据

- Unity `6000.4.3f1` 重编译：0 error。
- 封板 EditMode：`443/443` 通过。
- 项目自有 PlayMode：`56/56` 通过。
- 完整 PlayMode：60 项中 58 项通过、0 失败；2 项 Input System 包集成测试因既有 issue 1252825 跳过。
- 存档专项覆盖 DTO / 校验、确定性序列化 / SHA-256 / 迁移、Storage 中断 / 损坏 / 备份、恢复准备、Coordinator 合并 / 超时 / 异常结算，以及 Main Session 捕获与恢复。
- 两次真实 Play 均达到 Application `Ready`、Session `Running`、存档 Facade 有效、玩家 1 个、菜单绑定 1 次；第二次退出后 Console Error 为 0。

玩家丢弃复用现有世界拾取物快照，不新增存档结构。丢弃后只有世界归属，重新拾取后只有背包归属；完整 Main 捕获 / 恢复回归覆盖世界 ID、物品 ID、种子、真实词缀掷值及拾取事件重入。

## 当前边界

- UI 只有一个 `auto` 槽位及其删除入口，没有手动槽位列表、重命名、Profile 选择或云同步。
- Bootstrap / Main Scene Flow 与 Application Shell 已落地；仍没有 Profile 选择、手动槽位或云同步。
- Settings、Locale、Toast / Modal / Fatal 错误外壳、统一 Logger 和平台挂起恢复均已落地。
- 退出门禁覆盖当前桌面流程；平台差异由 Platform Lifecycle 统一编排。
- Settings 已使用独立路径域、Schema 和服务，未写入游戏存档；存档 Storage 原语继续只服务 Save Domain。

商店主动刷新通过 `MerchantStockRefreshedEvent` 标记待保存。当前剩余商品身份、顺序、稀有度与词条数值沿既有物品数据恢复，不重新抽样或补货；见[商店与随机库存](../trading-system.md)。

core14→15 接入紧凑地图和新300名额。先复制输入文档，再接续真实旧布局及历史名额合同，转换活动 / 冻结地图的有效空间点；旧实例仍保留100或LegacyPreserved，资源 / 冷却 / 随机数与实例代次保持，失败不改原档。Save12 / Settings1保持，详见[紧凑地图兼容](../maps/compact-map-compatibility.md)。
