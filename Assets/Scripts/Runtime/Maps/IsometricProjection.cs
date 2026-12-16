using System;
using UnityEngine;

namespace DarkFlare
{
    // 输入为相对原点的格数，输出为向右、向上的显示偏移。相机平移不参与方向换算。
    public sealed class IsometricProjection
    {
        readonly float _halfWidth;
        readonly float _halfHeight;
        public Matrix4x4 Matrix => new Matrix4x4(
            new Vector4(_halfWidth, _halfHeight, 0, 0), new Vector4(-_halfWidth, _halfHeight, 0, 0),
            new Vector4(0, 0, 1, 0), new Vector4(0, 0, 0, 1));

        public void ProjectGrid(Transform grid)
        {
            // 父级缩放与子级旋转合成投影，保持地表原点的半格偏移。
            var plane = new GameObject("Terrain projection").transform;
            plane.SetParent(grid.parent, false);
            grid.SetParent(plane, false);
            Quaternion rotation = Quaternion.Euler(0, 0, 45);
            grid.localPosition = rotation * grid.localPosition;
            grid.localRotation = rotation;
            plane.localScale = new Vector3(_halfWidth * Mathf.Sqrt(2f), _halfHeight * Mathf.Sqrt(2f), 1f);
        }

        public IsometricProjection(float tileWidth, float tileHeight)
        {
            _halfWidth = tileWidth * 0.5f;
            _halfHeight = tileHeight * 0.5f;
            if (!(_halfWidth > 0f) || float.IsInfinity(_halfWidth))
            {
                throw new ArgumentOutOfRangeException(nameof(tileWidth));
            }
            if (!(_halfHeight > 0f) || float.IsInfinity(_halfHeight))
            {
                throw new ArgumentOutOfRangeException(nameof(tileHeight));
            }
        }

        public Vector2 Project(Vector2 grid)
        {
            return new Vector2((grid.x - grid.y) * _halfWidth, (grid.x + grid.y) * _halfHeight);
        }

        public Vector2 Unproject(Vector2 display)
        {
            float difference = display.x / _halfWidth;
            float sum = display.y / _halfHeight;
            return new Vector2((sum + difference) * 0.5f, (sum - difference) * 0.5f);
        }

        public Vector2 LogicalDirection(Vector2 input)
        {
            return Unproject(input).normalized * input.magnitude;
        }

        public Vector2Int Pick(CompiledMapDocument map, Vector2 display)
        {
            Vector2 world = Unproject(display);
            return DualGridCoordinates.WorldToLogical(map, world.x, world.y);
        }
    }
}
