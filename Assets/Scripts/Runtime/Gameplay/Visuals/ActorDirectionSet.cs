using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace DarkFlare
{
    [CreateAssetMenu(menuName = "DarkFlare/Visuals/角色八向帧")]
    public sealed class ActorDirectionSet : ScriptableObject
    {
        const int Directions = 8;

        [SerializeField, LabelText("动画原帧")] Sprite[] _sources = Array.Empty<Sprite>();
        [SerializeField, LabelText("每帧从下向右依次八向")] Sprite[] _frames = Array.Empty<Sprite>();
        readonly Dictionary<Sprite, int> _offsets = new Dictionary<Sprite, int>();

        void OnEnable()
        {
            _offsets.Clear();
            for (int i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null) { _offsets[_sources[i]] = i * Directions; }
            }
        }

        public Sprite Resolve(Sprite source, int direction)
        {
            if ((uint)direction >= Directions || source == null || !_offsets.TryGetValue(source, out int offset)) { return source; }
            int index = offset + direction;
            return (uint)index < _frames.Length && _frames[index] != null ? _frames[index] : source;
        }

        public static int Facing(Vector2 screenDirection, int previous)
        {
            if (screenDirection.sqrMagnitude < .0001f) { return previous; }
            // 地面纵轴在显示时缩短一半。还原角度后才能选取对应的模型视图。
            float angle = Mathf.Atan2(screenDirection.x, -2f * screenDirection.y) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(previous * 45f, angle)) < 25f) { return previous; }
            return (Mathf.RoundToInt(angle / 45f) + Directions) % Directions;
        }
    }
}
