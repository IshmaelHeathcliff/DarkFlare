using UnityEditor;
using UnityEngine;

namespace DarkFlare.Editor
{
    public sealed class StreetCornerPreview : EditorWindow
    {
        const string Folder = "Assets/Art/Editor/StreetCorner/";
        const float Width = 1672f;
        const float Height = 941f;
        static readonly IsometricProjection Projection = new IsometricProjection(128f, 64f);
        static readonly Vector2 Origin = new Vector2(850f, 680f);
        static readonly Vector2 Drop = new Vector2(997f, 650f);
        Texture2D _street;
        Texture2D _hero;
        Texture2D _amulet;
        Vector2 _grid;
        bool _bag;
        bool _picked;

        [MenuItem("DarkFlare/地图/等距街角样板")]
        public static void Open()
        {
            GetWindow<StreetCornerPreview>("等距街角样板").minSize = new Vector2(680f, 420f);
        }

        void OnEnable()
        {
            _street = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "street.png");
            _hero = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "hero.png");
            _amulet = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sprites/Items/Equipment/amber_amulet.png");
        }

        // 样板底图按整幅宽度映射到 1920，GUI 的 Y 轴向下。
        static Vector2 ToCanvas(Vector2 grid)
        {
            Vector2 offset = Projection.Project(grid) * (Width / 1920f);
            return Origin + new Vector2(offset.x, -offset.y);
        }

        static Vector2 ToGrid(Vector2 delta)
        {
            return Projection.Unproject(new Vector2(delta.x, -delta.y) * (1920f / Width));
        }

        static bool Walkable(Vector2 p)
        {
            if (p.x < 425f || p.x > 1390f || p.y > 861f) { return false; }
            if (new Rect(515f, 443f, 62f, 123f).Contains(p)) { return true; }
            if (new Rect(537f, 515f, 108f, 51f).Contains(p)) { return true; }
            if (p.y < 400f + Mathf.Abs(p.x - 838f) * 0.5f) { return false; }
            if (p.x < 630f && p.y > 555f && p.y < 715f - (p.x - 490f) * 0.38f) { return false; }
            return Mathf.Abs(p.x - 784f) + 2f * Mathf.Abs(p.y - 519f) > 57f;
        }

        void Move(Vector2 delta)
        {
            // 拖动时逐小步检查，避免一步跨过火盆。
            int steps = Mathf.CeilToInt(delta.magnitude / 0.05f);
            for (int i = 0; i < steps; i++)
            {
                Vector2 next = _grid + delta / steps;
                if (!Walkable(ToCanvas(next))) { break; }
                _grid = next;
            }
            Repaint();
        }

        void HandleInput(Event input, Rect view, float scale)
        {
            if (input.type == EventType.KeyDown && !input.alt && !input.control && !input.command)
            {
                switch (input.keyCode)
                {
                    case KeyCode.B: _bag = !_bag; break;
                    case KeyCode.R: _grid = Vector2.zero; _picked = false; _bag = false; break;
                    case KeyCode.E: _picked |= Vector2.Distance(ToCanvas(_grid), Drop) <= 88f; break;
                    case KeyCode.W: case KeyCode.UpArrow: Move(ToGrid(Vector2.down).normalized * 0.32f); break;
                    case KeyCode.S: case KeyCode.DownArrow: Move(ToGrid(Vector2.up).normalized * 0.32f); break;
                    case KeyCode.A: case KeyCode.LeftArrow: Move(ToGrid(Vector2.left).normalized * 0.32f); break;
                    case KeyCode.D: case KeyCode.RightArrow: Move(ToGrid(Vector2.right).normalized * 0.32f); break;
                    default: return;
                }
                input.Use();
                Repaint();
            }
            if ((input.type == EventType.MouseDown || input.type == EventType.MouseDrag)
                && input.button == 0 && view.Contains(input.mousePosition))
            {
                Vector2 destination = (input.mousePosition - view.position) / scale;
                Move(ToGrid(destination - ToCanvas(_grid)));
                input.Use();
            }
        }

        void OnGUI()
        {
            if (!_street || !_hero || !_amulet)
            {
                EditorGUILayout.HelpBox("街角样板缺少底图、人物或护符。", MessageType.Warning);
                return;
            }
            float scale = Mathf.Min(position.width / Width, (position.height - 26f) / Height);
            var size = new Vector2(Width, Height) * scale;
            var view = new Rect((position.width - size.x) / 2f, (position.height - 26f - size.y) / 2f, size.x, size.y);
            HandleInput(Event.current, view, scale);
            GUI.DrawTexture(view, _street);
            Vector2 foot = ToCanvas(_grid);
            Rect At(float x, float y, float w, float h)
            {
                return new Rect(view.position + new Vector2(x, y) * scale, new Vector2(w, h) * scale);
            }
            if (!_picked) { GUI.DrawTexture(At(Drop.x - 24, Drop.y - 24, 48, 48), _amulet); }
            GUI.DrawTexture(At(foot.x - 34, foot.y - 15, 68, 20), Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0f, new Color(0, 0, 0, 0.55f), 0f, 12f * scale);
            GUI.DrawTexture(At(foot.x - 0.47f * 172, foot.y - 0.938f * 172, 172, 172), _hero);

            // 仅在静态样板内按底图轮廓盖回前景，正式对象使用分段排序。
            void Cover(float x, float y, float w, float h)
            {
                GUI.DrawTextureWithTexCoords(At(x, y, w, h), _street,
                    new Rect(x / Width, 1f - (y + h) / Height, w / Width, h / Height));
            }
            if (foot.y < 519f && Mathf.Abs(foot.x - 784f) < 125f)
            {
                Cover(750, 450, 68, 77);
                Cover(756, 407, 55, 44);
                Cover(770, 378, 28, 30);
            }
            if (foot.x < 600f && foot.y <= 535f)
            {
                Cover(494, 260, 117, 72);
                Cover(585, 327, 59, 157);
                Cover(458, 322, 42, 137);
                Cover(468, 466, 57, 67);
            }
            if (_bag)
            {
                Rect panel = At(1328, 46, 300, 156);
                EditorGUI.DrawRect(panel, new Color(0.48f, 0.38f, 0.23f));
                EditorGUI.DrawRect(At(1330, 48, 296, 152), new Color(0.045f, 0.04f, 0.05f));
                GUI.Box(panel, "背包");
                if (_picked) { GUI.DrawTexture(At(1438, 99, 80, 80), _amulet); }
                else { GUI.Label(At(1360, 110, 240, 56), "尚未拾取护符"); }
            }
            GUI.Label(new Rect(10, position.height - 24, position.width - 16, 22),
                "单击或拖动移动    WASD / 方向键微调    E 拾取护符    B 背包    R 重置    " +
                (_picked ? "已拾取" : Vector2.Distance(foot, Drop) <= 88f ? "可拾取" : ""));
        }
    }
}
