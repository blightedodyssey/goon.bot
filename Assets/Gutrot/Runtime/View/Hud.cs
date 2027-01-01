using UnityEngine;
using UnityEngine.UIElements;

namespace Gutrot
{
    /// <summary>As few words as possible. A hint goes away once you have done the thing.</summary>
    public sealed class Hud : MonoBehaviour
    {
        public PanelSettings Panel { get; private set; }
        Label _hint, _big, _small, _corner, _list, _goal;
        string _goalName;
        VisualElement _cover;
        VisualElement _bar, _fill, _shade;
        string _hintText = "";
        float _fade;

        public void Build(int seed, string goalName)
        {
            Panel = Instantiate(Resources.Load<PanelSettings>("Panel"));
            var doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = Panel;
            VisualElement root = doc.rootVisualElement;
            root.style.flexGrow = 1;
            root.pickingMode = PickingMode.Ignore;
            if (Letters() != null) root.style.unityFontDefinition = FontDefinition.FromSDFFont(Letters());

            _shade = Box(root, 0, 0, 0, 0, new Color(0.1f, 0.14f, 0.18f, 0.55f));
            _shade.style.opacity = 0;

            _cover = Box(root, 0, 0, 0, 0, new Color(0.13f, 0.03f, 0.08f, 1f));
            _cover.style.opacity = 0;

            _hint = Text(root, 26, Look.Butter);
            Plate(_hint, StyleKeyword.Auto, 54);
            _big = Text(root, 64, Look.Butter);
            Place(_big, 0, 0, Length.Percent(9), StyleKeyword.Auto);
            _small = Text(root, 26, Look.Bone);
            Plate(_small, Length.Percent(20), StyleKeyword.Auto);
            _list = Text(root, 20, Look.Bone);
            Place(_list, 24, StyleKeyword.Auto, 60, StyleKeyword.Auto);
            _list.style.unityTextAlign = TextAnchor.UpperLeft;
            _list.style.whiteSpace = WhiteSpace.Pre;
            _corner = Text(root, 15, Look.Bone);
            Place(_corner, 16, StyleKeyword.Auto, StyleKeyword.Auto, 12);
            _corner.style.opacity = 0.55f;
            _corner.text = "world " + seed;

            _bar = new VisualElement();
            _bar.style.position = Position.Absolute;
            _bar.style.top = 26;
            _bar.style.left = Length.Percent(38);
            _bar.style.right = Length.Percent(38);
            _bar.style.height = 10;
            _bar.style.backgroundColor = new Color(0.1f, 0.14f, 0.18f, 0.4f);
            Round(_bar, 5);
            root.Add(_bar);
            _fill = new VisualElement();
            _fill.style.height = Length.Percent(100);
            _fill.style.backgroundColor = Look.Skin;
            Round(_fill, 5);
            _bar.Add(_fill);
            _goal = Text(_bar, 16, Look.Bone);
            _goalName = "big enough for " + goalName;
            Place(_goal, 0, 0, 14, StyleKeyword.Auto);
        }

        /// <summary>What the bar counts. Null is how big you are.</summary>
        public void Bar(string name) { name ??= _goalName; if (_goal.text != name) _goal.text = name; }

        static UnityEngine.TextCore.Text.FontAsset _letters;

        /// <summary>Every letter the game uses, drawn once at the start. Letters added one by one sometimes went missing.</summary>
        static UnityEngine.TextCore.Text.FontAsset Letters()
        {
            if (_letters != null) return _letters;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _letters = UnityEngine.TextCore.Text.FontAsset.CreateFontAsset(font, 64, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
            if (_letters == null) { Debug.LogWarning("PILOT: no font atlas"); return null; }
            var all = new System.Text.StringBuilder("·");
            for (char c = ' '; c <= '~'; c++) all.Append(c);
            if (!_letters.TryAddCharacters(all.ToString(), out string missing)) Debug.LogWarning("PILOT: letters missing: " + missing);
            _letters.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return _letters;
        }

        static void Round(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        }

        static VisualElement Box(VisualElement parent, StyleLength l, StyleLength r, StyleLength t, StyleLength b, Color c)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.backgroundColor = c;
            parent.Add(e);
            Place(e, l, r, t, b);
            return e;
        }

        static Label Text(VisualElement parent, int size, Color c)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.color = c;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.unityTextOutlineWidth = size > 20 ? 0.6f : 0f;
            l.style.unityTextOutlineColor = new Color(0.12f, 0.08f, 0.16f, 0.9f);
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 5, color = new Color(0.1f, 0.15f, 0.18f, 0.85f) };
            parent.Add(l);
            return l;
        }

        /// <summary>A soft dark plate behind small words, so they read on a bright sky too.</summary>
        static void Plate(Label l, StyleLength t, StyleLength b)
        {
            Place(l, Length.Percent(50), StyleKeyword.Auto, t, b);
            l.style.translate = new Translate(Length.Percent(-50), 0);
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.backgroundColor = new Color(0.1f, 0.05f, 0.12f, 0.5f);
            l.style.paddingLeft = l.style.paddingRight = 16;
            l.style.paddingTop = l.style.paddingBottom = 4;
            Round(l, 14);
        }

        static void Place(VisualElement e, StyleLength l, StyleLength r, StyleLength t, StyleLength b)
        {
            e.style.position = Position.Absolute;
            e.style.left = l; e.style.right = r; e.style.top = t; e.style.bottom = b;
        }

        /// <summary>0 shows the world, 1 hides it. Words stay on top.</summary>
        public void Cover(float much) => _cover.style.opacity = much;
        public void Tint(Color c) => _big.style.color = c;
        public void List(string lines) { if (_list.text != lines) _list.text = lines; }

        public void Tick(float dt, string hint, float progress, string big, string small, bool dim)
        {
            if (hint != _hintText)
            {
                _fade -= dt * 5f;
                if (_fade <= 0f) { _hintText = hint; _hint.text = hint; }
            }
            else _fade = Mathf.Min(1f, _fade + dt * 3f);
            _hint.style.opacity = _hintText.Length > 0 ? Mathf.Clamp01(_fade) : 0f;
            _fill.style.width = Length.Percent(Mathf.Clamp01(progress) * 100f);
            _fill.style.backgroundColor = progress >= 1f ? Look.Honey : Look.Skin;
            _big.text = big;
            _small.text = small;
            _small.style.opacity = small.Length > 0 ? 1f : 0f;
            _bar.style.opacity = big.Length > 0 || progress < 0f ? 0 : 1;
            _shade.style.opacity = dim ? 1 : 0;
        }
    }
}
