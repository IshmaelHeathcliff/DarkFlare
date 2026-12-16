using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DarkFlare
{
    [Serializable]
    public sealed class StoneStreetPresentation
    {
        [Serializable]
        public sealed class Landmark
        {
            [SerializeField, LabelText("地图对象 ID")] string _id;
            [SerializeField, LabelText("建筑表现")] GameObject _prefab;
            [SerializeField, LabelText("外观偏移")] Vector2 _offset;
            [SerializeField, LabelText("局部灯光")] GameObject _light;
            public string Id => _id;
            [SerializeField, LabelText("沿 Y 轴的立面")] GameObject _sidePrefab;
            [SerializeField, LabelText("分段使用逻辑坐标")] bool _logicalParts;

            [SerializeField, LabelText("交替外观")] GameObject _alternate;

            public GameObject PrefabFor(MapObjectRecord record)
            {
                if (_sidePrefab != null && record.Rotation % 180 != 0) { return _sidePrefab; }
                if (_alternate != null)
                {
                    // 同一对象在预览、读档和切图后保持同一外观。
                    uint hash = 0;
                    foreach (char c in record.ObjectId) { hash = unchecked(hash * 31 + c); }
                    if (hash % 3 == 0) { return _alternate; }
                }
                return _prefab;
            }

            public void Decorate(Transform instance, IsometricProjection projection, int rotation)
            {
                // 地图根保持原来的位置，交互和碰撞仍使用原坐标。
                foreach (Transform part in instance)
                {
                    if (_logicalParts)
                    {
                        part.localPosition = projection.Project(Quaternion.Euler(0, 0, rotation) * part.localPosition);
                    }
                    part.localPosition += (Vector3)_offset;
                }
                if (_light != null)
                {
                    Transform light = UnityEngine.Object.Instantiate(_light, instance, false).transform;
                    light.localPosition += (Vector3)_offset;
                }
            }
        }

        [SerializeField, LabelText("地图 ID")] string _mapId;
        [SerializeField, LabelText("石路地块")] Tile[] _paving = Array.Empty<Tile>();
        [SerializeField, LabelText("广场半径（格）"), Min(0)] float _radius;
        [SerializeField, LabelText("地标")] Landmark[] _landmarks = Array.Empty<Landmark>();
        [SerializeField, LabelText("镜头半高"), Min(0)] float _cameraSize;
        [SerializeField, LabelText("镜头上移")] float _cameraLift;
        public string MapId => _mapId;
        public float CameraSize => _cameraSize;
        public float CameraLift => _cameraLift;
        public IsometricProjection Projection { get; } = new IsometricProjection(2f, 1f);
        public Color TerrainTint => new Color(0.77f, 0.77f, 0.85f);

        // 地图外的逻辑默认值为泥土。若边界内侧全是水，向外延续水面，避免出现一圈假岸。
        public void ExtendWater(CompiledMapDocument map, Tilemap layer, TerrainTileCatalog catalog)
        {
            ContentId water = ContentId.Parse("terrain:water");
            TileBase surface = catalog.GetTile(new TerrainWangKey(water, water, water, water), null);
            float aspect = Mathf.Max(16f / 9f, (float)Screen.width / Mathf.Max(Screen.height, 1));
            float reach = CameraSize * (1f + aspect * 0.5f) + Mathf.Abs(CameraLift);
            int margin = Mathf.CeilToInt(reach / (float)map.CellSize) + 2;
            // 现有显示格从 -1 到宽高减一，只填外围四条，不覆盖已解析的变体。
            void Fill(int x, int y, int width, int height)
            {
                var tiles = new TileBase[width * height];
                Array.Fill(tiles, surface);
                layer.SetTilesBlock(new BoundsInt(x, y, 0, width, height, 1), tiles);
            }
            Fill(-margin, -margin, map.Width + margin * 2, margin - 1);
            Fill(-margin, map.Height, map.Width + margin * 2, margin);
            Fill(-margin, -1, margin - 1, map.Height + 1);
            Fill(map.Width, -1, margin, map.Height + 1);
            void Extend(int x, int y)
            {
                for (int j = Math.Max(0, y); j <= Math.Min(map.Height - 1, y + 1); j++)
                {
                    for (int i = Math.Max(0, x); i <= Math.Min(map.Width - 1, x + 1); i++)
                    {
                        if (map.GetTerrainId(i, j) != water) { return; }
                    }
                }
                layer.SetTile(new Vector3Int(x, y, 0), surface);
            }
            for (int x = -1; x < map.Width; x++)
            {
                Extend(x, -1);
                Extend(x, map.Height - 1);
            }
            for (int y = 0; y < map.Height - 1; y++)
            {
                Extend(-1, y);
                Extend(map.Width - 1, y);
            }
        }

        [SerializeField, LabelText("共用物件（按定义 ID）")] Landmark[] _props = Array.Empty<Landmark>();

        public Landmark FindLandmark(string mapId, MapObjectRecord record)
        {
            foreach (Landmark landmark in _landmarks)
            {
                if (mapId == _mapId && landmark.Id == record.ObjectId) { return landmark; }
            }
            if (!string.IsNullOrEmpty(record.AppearanceVariant)) { return null; }
            foreach (Landmark prop in _props)
            {
                if (prop.Id == record.DefinitionId) { return prop; }
            }
            return null;
        }

        public void Populate(MapGeometryInput input, Transform parent, Material material)
        {
            CompiledMapDocument map = input.Map;
            if (map.MapId != _mapId) { return; }
            if (_paving.Length == 0 || Array.Exists(_paving, tile => tile == null || tile.sprite == null))
            {
                throw new InvalidOperationException("街区缺少石路地块或贴图");
            }
            MapEntryRecord entry = Array.Find(map.CreateEditableCopy().Entries, e => e.Kind == MapEntryKind.NewGame);
            if (entry == null) { throw new InvalidOperationException("街区缺少新游戏入口"); }
            var center = new Vector2((float)(entry.Position.X / map.CellSize), (float)(entry.Position.Y / map.CellSize));
            var grid = new GameObject("Stone street", typeof(Grid)).GetComponent<Grid>();
            grid.transform.SetParent(parent, false);
            grid.cellLayout = GridLayout.CellLayout.Isometric;
            grid.cellSize = new Vector3(2, 1, 1);
            grid.transform.localScale = Vector3.one * (float)map.CellSize;
            grid.transform.localPosition = Projection.Project(new Vector2((float)map.OriginX, (float)map.OriginY));
            var tiles = new GameObject("Paving", typeof(Tilemap), typeof(TilemapRenderer));
            tiles.transform.SetParent(grid.transform, false);
            Tilemap layer = tiles.GetComponent<Tilemap>();
            TilemapRenderer renderer = tiles.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 1;
            // Grid 已把每个逻辑格的中心投影成菱形，不能再次换算格号。
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (!input.Terrains[map.GetTerrainId(x, y)].Walkable) { continue; }
                    var point = new Vector2(x + 0.5f, y + 0.5f);
                    uint hash = unchecked((uint)(x * 73856093 ^ y * 19349663 ^ map.Seed));
                    hash ^= hash >> 16;
                    float edge = _radius - Vector2.Distance(point, center) + (hash % 31) / 40f;
                    if (map.GetTerrain(x, y) == "terrain:road") { edge += 1.5f; }
                    if (edge <= 0)
                    {
                        continue;
                    }
                    var cell = new Vector3Int(x, y, 0);
                    layer.SetTile(cell, _paving[hash % _paving.Length]);
                    if (edge < 1.5f)
                    {
                        layer.SetTileFlags(cell, TileFlags.None);
                        layer.SetColor(cell, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, edge / 1.5f)));
                    }
                }
            }
            layer.CompressBounds();
        }
    }
}
