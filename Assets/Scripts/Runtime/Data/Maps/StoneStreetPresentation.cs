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
            public GameObject Prefab => _prefab;

            public void Decorate(Transform instance)
            {
                // 地图根保持原来的位置，交互和碰撞仍使用原坐标。
                foreach (Transform part in instance) { part.localPosition += (Vector3)_offset; }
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

        public Landmark FindLandmark(string id)
        {
            foreach (Landmark landmark in _landmarks)
            {
                if (landmark.Id == id) { return landmark; }
            }
            return null;
        }

        public void Populate(MapGeometryInput input, Transform parent, Material material)
        {
            CompiledMapDocument map = input.Map;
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
            grid.transform.localPosition = new Vector3((float)map.OriginX, (float)map.OriginY, 0);
            var tiles = new GameObject("Paving", typeof(Tilemap), typeof(TilemapRenderer));
            tiles.transform.SetParent(grid.transform, false);
            Tilemap layer = tiles.GetComponent<Tilemap>();
            TilemapRenderer renderer = tiles.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 1;
            // 同一行的菱形中心相隔两格，相邻行错开一格。只覆盖可走地面。
            for (int row = 1; row < map.Height * 2; row++)
            {
                for (int x = 1 + (row & 1); x < map.Width; x += 2)
                {
                    int y = row / 2;
                    int south = (row - 1) / 2;
                    if (!input.Terrains[map.GetTerrainId(x, y)].Walkable || !input.Terrains[map.GetTerrainId(x - 1, y)].Walkable
                        || !input.Terrains[map.GetTerrainId(x, south)].Walkable || !input.Terrains[map.GetTerrainId(x - 1, south)].Walkable)
                    {
                        continue;
                    }
                    var point = new Vector2(x, row * 0.5f);
                    if ((point - center).sqrMagnitude > _radius * _radius && map.GetTerrain(x, y) != "terrain:road")
                    {
                        continue;
                    }
                    int variant = (int)(unchecked((uint)(x * 73856093 ^ row * 19349663 ^ map.Seed)) % _paving.Length);
                    layer.SetTile(new Vector3Int((row - 1 + x) / 2, (row - 1 - x) / 2, 0), _paving[variant]);
                }
            }
            layer.CompressBounds();
        }
    }
}
