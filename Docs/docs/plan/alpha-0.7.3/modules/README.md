# 首批等距石路与建筑模块

2026-12-13，基于提交 `04942e8` 的[街角样板](../street/concept.png)。Unity 独立预览使用无光照材质检查接缝，建筑预制体沿用项目受光材质。

![四向石路和两向拱门的 Unity 拼装预览](assembly.png)

## 取用与拼装

- 石路位于 `Assets/Art/Tiles/Environment/Isometric/`。四个 Tile 取自同一材质的四个旋转方向，均无碰撞。Grid 选 Isometric，Cell Size 为 (2, 1, 1)，每单位 64 像素。沿 X、Y 前进一格，分别位移 (+64,+32)、(−64,+32) 像素。
- 建筑位于 `Assets/Prefabs/World/Isometric/`。两格长、半格厚的直墙 `wall_x`、`wall_y` 与 `arch_x`、`arch_y` 可原位互换。转角柱 `pier` 占 0.875×0.875 格，高 188 像素，墙高 160 像素。各模块锚点均在占地中心。预制体根默认停用，装配后启用。
- 从转角柱中心沿任一轴量 1.4375 格放第一段墙中心，继续每 2 格接一段。两柱夹一段拱门时柱间中心距 2.875 格。预览两翼均按柱、墙、墙、柱、拱、柱、墙、柱排列。
- 单图位于 `Assets/Art/Sprites/Environment/Isometric/`。地块 128×64，中心锚点。建筑 160×256，锚点距左 80、距底 40 像素。采用 Single、Full Rect、Point、无压缩、无多级纹理。材质源位于 `Assets/Art/Editor/IsometricSources/`。

## 验证与边界

通过官方 MCP 执行 `DarkFlare.Editor.IsometricStoneBuilder.Build("Temp/IsometricStone")` 可重新导出九张 PNG。复测九张均与导入文件逐字节相同。单图检查使用[石材](paving.json)、[墙面](masonry.json)、[地块](road.json)、[墙柱](stone.json)、[拱门](arch.json)清单，均无错误，满幅材质与拼接件触及画布边缘属预期。

Unity 6000.7.0f1 实测四种地块混铺，512×512 中心区 262144 个像素全部恰好覆盖一次。独立预览铺设 45×45 格，1920×1080 成图无测试底色泄漏。五个建筑均通过 MapObjectVisualPart.ValidatePrefab。EditMode 定向回归 MapObjectPresentationTests 8/8、TerrainResolverTests 42/42、TerrainTextureCompilerTests 4/4。

本轮预览手动指定分段绘制顺序，拱门开口只表示画面空隙。后续正式城镇接入见 [Main 实景](../live/README.md)。
