using System;
using UnityEngine;

namespace DarkFlare
{
    // 输入为相对原点的格数，输出为向右、向上的显示偏移。相机平移不参与方向换算。
    public sealed class IsometricProjection
    {
        readonly float _halfWidth;
        readonly float _halfHeight;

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
