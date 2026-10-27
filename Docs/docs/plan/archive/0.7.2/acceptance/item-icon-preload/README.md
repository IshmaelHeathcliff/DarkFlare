# 背包物品图标预热修复验收

2026-10-27，基线 `main / e7444b3`，运行 `0.7.2-alpha.5`。此次补修物品图标加载；core15 / Save12 / Settings1 / 地图V4保持。

## 原因与改动

实际玩家会话的19个背包条目中，铁手甲、银吊坠、皮带、铁戒指和余烬共5种基底缺图标。这些独立Sprite及Addressables引用有效，遗漏发生在Session图标预热范围。恢复入口原来只加载存档已有物品，读档后新获得的物品不能从同步缓存取得图标。

新建与恢复统一使用GameplaySceneConfiguration收集正式物品目录及原场景来源，按GUID去重。资源加载、取消和释放沿用原SpriteAssetLoader / Session owner。问号保留为真正缺资源时的诊断；不修改图标资产或物品规则。

## 验证

- [现场诊断](live-diagnosis.json)：原5种缺失，当前会话补齐后为0。只记录统计，不包含玩家存档。
- [新增定向回归](future-loot.xml)：1/1通过。在已有SaveCaptureRestorePlayModeTests补充新建及继续入口；保存时没有的道具在新Session获得后，背包实际绑定正确Sprite且无缺图标样式。没有为本次修复新建长期测试套件。
- [EditMode全量](edit-full.xml)：993/993通过，无失败或跳过。

- [PlayMode全量](play-full.xml)：119/120通过，无跳过。原有EquipmentPhase2PlayModeTests的InventorySlots_SupportKeyboardGamepadLayoutAndProjectileSnapshot首次在Legs动作菜单打开断言失败；[保持实现和用例不变单项重跑](equipment-retry.xml)为1/1通过。本次没有修改或删除该输入测试，不将重跑记作全量120/120通过。新增图标回归在全量中通过。

- [普通继续后的资源及界面核对](restored-session.json)：正式目录34种物品的独立Sprite及Addressables有效；当前Session缓存覆盖全部目录，背包19/19绑定图标、缺失为0。普通Play使用PersistentSavePathProvider，游戏时间暂停，画面3840×2160；正常继续后Console错误与警告均为0。
- [进度核对](progress-preserved.json)：测试与重跑期间正式玩家保存文件2个逐字节不变；正常继续后的全部物品数据、背包布局、装备、成长及完整Run数据与修复前一致。当前窗口恢复背包。
- [实际背包画面](after.png)：在EndOfFrame用ScreenCapture采集运行时UI。没有保留有效的修复前UI截图，修复前以现场诊断记录为准；相机单独截图不作为UI证据。

## 范围与收尾

使用原生Test Runner和隔离测试数据；不构建Player。真实玩家会话在停止前通过正式返回入口保存，原存档仅在Temp私有备份用于核对，不进入验收目录。临时测试桥已从Assets移除，编译通过；截图脚本和私有备份已清理。字体恢复本轮开始时字节，Reload Scene Only和自动补帧关闭状态恢复。正式新增测试长期保留，见[源码身份与收尾](source-identity.json)。以上为2026-10-27验收记录；2026-10-28按用户要求提交同一份源码。提交前核对源码哈希与原验收一致，未重跑Unity测试。source-identity.json中的gitCommitCreated保留验收时的历史状态。

[实施计划](../../plans/item-icon-preload-fix.md) · [物品UI说明](../../../../../item-ui-workbench.md) · [本地存档说明](../../../../../infrastructure/local-save.md)
