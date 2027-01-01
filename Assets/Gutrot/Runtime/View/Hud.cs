using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Color = UnityEngine.Color;
using Image = UnityEngine.UIElements.Image;

namespace Gutrot
{
    /// <summary>As few words as possible, cut in pixel bone. A hint goes away once you have done the thing.</summary>
    public sealed class Hud : MonoBehaviour
    {
        const int BarBlocks = 24;
        static readonly Color BarEmpty = new Color(0.1f, 0.14f, 0.18f, 0.4f);

        public PanelSettings Panel { get; private set; }
        PixelText _hint, _big, _small, _corner, _list;
        string _hintText = "", _goalName;
        VisualElement _shade, _bar, _blocks;
        readonly VisualElement[] _barBlock = new VisualElement[BarBlocks];
        Image _goalImage;
        Sprite _goalSprite;
        BlockCurtain _curtain;
        int _filled = -1;
        Color _fillColor;
        float _hintOpacity = -1f, _smallOpacity = -1f, _barOpacity = -1f, _shadeOpacity = -1f;

        public void Build(int seed, string goalName)
        {
            _goalName = goalName ?? "";
            Panel = Instantiate(Resources.Load<PanelSettings>("Panel"));
            var doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = Panel;
            VisualElement root = doc.rootVisualElement;
            root.style.flexGrow = 1;
            root.pickingMode = PickingMode.Ignore;

            _shade = Box(root, 0, 0, 0, 0, new Color(0.1f, 0.14f, 0.18f, 0.55f));
            _shade.style.opacity = 0;

            _curtain = new BlockCurtain();
            _curtain.style.position = Position.Absolute;
            _curtain.style.left = 0; _curtain.style.right = 0; _curtain.style.top = 0; _curtain.style.bottom = 0;
            _curtain.pickingMode = PickingMode.Ignore;
            root.Add(_curtain);

            _hint = Text(root, 3f, Look.Butter, TextAnchor.MiddleCenter, true);
            Place(_hint, 0, 0, StyleKeyword.Auto, 44);
            _hint.style.height = 64;

            _big = Text(root, 8f, Look.Butter, TextAnchor.UpperCenter, true);
            Place(_big, 0, 0, Length.Percent(9), StyleKeyword.Auto);
            _big.style.height = 160;

            _small = Text(root, 3f, Look.Bone, TextAnchor.UpperCenter, true);
            Place(_small, 0, 0, Length.Percent(20), StyleKeyword.Auto);
            _small.style.height = 90;

            _list = Text(root, 2f, Look.Bone, TextAnchor.UpperLeft, false);
            Place(_list, 24, StyleKeyword.Auto, 60, StyleKeyword.Auto);
            _list.style.width = 1000;
            _list.style.height = 420;

            _corner = Text(root, 1.2f, new Color(Look.Bone.r, Look.Bone.g, Look.Bone.b, 0.65f), TextAnchor.LowerLeft, false);
            Place(_corner, 16, StyleKeyword.Auto, StyleKeyword.Auto, 12);
            _corner.style.width = 340;
            _corner.style.height = 24;
            bool hasSeed = Array.IndexOf(Environment.GetCommandLineArgs(), "-seed") >= 0;
            if (hasSeed) _corner.Text = "world " + seed;

            // The growth bar: small square blocks filling up, with the evening's goal as a tiny picture at the end.
            _bar = new VisualElement { pickingMode = PickingMode.Ignore };
            _bar.style.position = Position.Absolute;
            _bar.style.top = 22;
            _bar.style.left = 0;
            _bar.style.right = 0;
            _bar.style.height = 34;
            _bar.style.flexDirection = FlexDirection.Row;
            _bar.style.justifyContent = Justify.Center;
            _bar.style.alignItems = UnityEngine.UIElements.Align.Center;
            root.Add(_bar);

            _blocks = new VisualElement { pickingMode = PickingMode.Ignore };
            _blocks.style.flexDirection = FlexDirection.Row;
            _blocks.style.alignItems = UnityEngine.UIElements.Align.Center;
            _bar.Add(_blocks);
            for (int i = 0; i < BarBlocks; i++)
            {
                var b = new VisualElement { pickingMode = PickingMode.Ignore };
                b.style.width = 10;
                b.style.height = 10;
                b.style.marginRight = 2;
                b.style.backgroundColor = BarEmpty;
                _blocks.Add(b);
                _barBlock[i] = b;
            }

            _goalImage = new Image { pickingMode = PickingMode.Ignore };
            _goalImage.style.height = 28;
            _goalImage.style.marginLeft = 8;
            _goalImage.style.display = DisplayStyle.None;
            _bar.Add(_goalImage);
            string pic = GoalPicture(_goalName);
            if (pic != null)
            {
                Texture2D tex = Resources.Load<Texture2D>("Paint/" + pic + "_0");
                if (tex == null) tex = Resources.Load<Texture2D>("Paint/" + pic + "_2");
                if (tex == null && pic != "puffcap") tex = Resources.Load<Texture2D>("Paint/puffcap_0");
                if (tex != null && tex.height > 0)
                {
                    _goalSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    _goalImage.sprite = _goalSprite;
                    _goalImage.style.width = 28f * tex.width / tex.height;
                    _goalImage.style.display = DisplayStyle.Flex;
                }
            }
            _bar.style.opacity = 0;
        }

        static string GoalPicture(string goal)
        {
            if (string.IsNullOrEmpty(goal)) return null;
            // The last evening's kin goal keeps the picture Meadow.GoalPicture gives it (PictureOf(Kind) = puffcap).
            if (goal.IndexOf("raised", StringComparison.OrdinalIgnoreCase) >= 0) return "puffcap";
            if (goal.IndexOf("Tooth", StringComparison.OrdinalIgnoreCase) >= 0) return "oldtooth";
            if (goal.IndexOf("Drop", StringComparison.OrdinalIgnoreCase) >= 0) return "olddrop";
            if (goal.IndexOf("Rib", StringComparison.OrdinalIgnoreCase) >= 0) return "oldrib";
            if (goal.IndexOf("Lamp", StringComparison.OrdinalIgnoreCase) >= 0) return "oldlamp";
            return "puffcap";
        }

        /// <summary>What the bar counts. Null is how big you are. The picture at its end says what for.</summary>
        public void Bar(string name) { }

        static VisualElement Box(VisualElement parent, StyleLength l, StyleLength r, StyleLength t, StyleLength b, Color c)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.backgroundColor = c;
            parent.Add(e);
            Place(e, l, r, t, b);
            return e;
        }

        static PixelText Text(VisualElement parent, float pixelSize, Color c, TextAnchor align, bool wraps)
        {
            var t = new PixelText
            {
                PixelSize = pixelSize,
                Color = c,
                Align = align,
                Wraps = wraps,
                pickingMode = PickingMode.Ignore
            };
            t.style.position = Position.Absolute;
            parent.Add(t);
            return t;
        }

        static void Place(VisualElement e, StyleLength l, StyleLength r, StyleLength t, StyleLength b)
        {
            e.style.position = Position.Absolute;
            e.style.left = l; e.style.right = r; e.style.top = t; e.style.bottom = b;
        }

        /// <summary>0 shows the world, 1 hides it. Words stay on top.</summary>
        public void Cover(float much) => _curtain.SetCover(much);
        public void Tint(Color c) => _big.Color = c;
        public void List(string lines) => _list.Text = lines ?? "";

        public void Tick(float dt, string hint, float progress, string big, string small, bool dim)
        {
            hint ??= ""; big ??= ""; small ??= "";
            if (hint != _hintText) { _hintText = hint; _hint.Text = hint; }
            float ho = _hintText.Length > 0 || _hint.Busy ? 1f : 0f;
            if (ho != _hintOpacity) { _hintOpacity = ho; _hint.style.opacity = ho; }

            _big.Text = big;
            _small.Text = small;
            float so = small.Length > 0 || _small.Busy ? 1f : 0f;
            if (so != _smallOpacity) { _smallOpacity = so; _small.style.opacity = so; }

            int filled = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(progress) * BarBlocks), 0, BarBlocks);
            Color fill = progress >= 1f ? Look.Honey : Look.Skin;
            if (filled != _filled || fill != _fillColor)
            {
                _filled = filled;
                _fillColor = fill;
                for (int i = 0; i < BarBlocks; i++)
                    _barBlock[i].style.backgroundColor = i < filled ? fill : BarEmpty;
            }

            float bo = big.Length > 0 || progress < 0f ? 0f : 1f;
            if (bo != _barOpacity) { _barOpacity = bo; _bar.style.opacity = bo; }

            float sh = dim ? 1f : 0f;
            if (sh != _shadeOpacity) { _shadeOpacity = sh; _shade.style.opacity = sh; }

            _curtain.Advance(dt);
        }

        void OnDestroy()
        {
            if (_goalSprite != null) Destroy(_goalSprite);
        }

        /// <summary>
        /// The black cards: the last picture is captured, torn into rows of blocks that fall to dark,
        /// and when the cover lifts the next scene is built up out of blocks the same way. One 1.2 s effect.
        /// </summary>
        sealed class BlockCurtain : VisualElement
        {
            enum Mode { None, TearOut, Uncover }
            const float Duration = 1.2f;
            static readonly Color Dark = new Color(0.13f, 0.03f, 0.08f, 1f);

            static bool _pendingCover;
            readonly System.Collections.Generic.List<Vertex> _verts = new System.Collections.Generic.List<Vertex>(1024);
            readonly System.Collections.Generic.List<int> _inds = new System.Collections.Generic.List<int>(1536);
            Mode _mode;
            float _t, _cover, _lastCover;
            bool _first = true;
            Texture2D _shot;

            public BlockCurtain()
            {
                if (_pendingCover)
                {
                    // The last scene ended on a black card: the new scene builds up out of blocks.
                    _pendingCover = false;
                    _first = false;
                    _cover = _lastCover = 1f;
                    MarkDirtyRepaint();
                }
                generateVisualContent += Generate;
                RegisterCallback<DetachFromPanelEvent>(e => DropShot());
            }

            public void SetCover(float c)
            {
                c = Mathf.Clamp01(c);
                if (_first)
                {
                    _first = false;
                    _lastCover = c;
                    _cover = c;
                    if (c > 0.001f) MarkDirtyRepaint();
                    return;
                }
                bool dirty = false;
                if (c > _lastCover + 0.0005f)
                {
                    if (_mode != Mode.TearOut && _lastCover < 0.05f && c > 0.0005f)
                    {
                        Snap();
                        _mode = Mode.TearOut;
                        _t = 0f;
                        dirty = true;
                    }
                    else if (_mode == Mode.Uncover)
                    {
                        _mode = Mode.None;
                        _t = 0f;
                        dirty = true;
                    }
                }
                else if (c < _lastCover - 0.0005f)
                {
                    if (_mode != Mode.Uncover)
                    {
                        _mode = Mode.Uncover;
                        _t = 0f;
                        _pendingCover = false;
                        DropShot();
                        dirty = true;
                    }
                }
                if (Mathf.Abs(c - _cover) > 0.0001f) dirty = true;
                if (c >= 0.999f) _pendingCover = true;
                _cover = c;
                _lastCover = c;
                if (dirty) MarkDirtyRepaint();
            }

            public void Advance(float dt)
            {
                if (_mode == Mode.None) return;
                _t += dt;
                if (_t >= Duration)
                {
                    _t = Duration;
                    if (_mode == Mode.TearOut) DropShot();
                    _mode = Mode.None;
                }
                MarkDirtyRepaint();
            }

            void DropShot()
            {
                if (_shot != null) { UnityEngine.Object.Destroy(_shot); _shot = null; }
            }

            void Snap()
            {
                DropShot();
                Camera cam = Camera.main;
                if (cam == null) return;
                int w = Screen.width, h = Screen.height;
                if (cam.targetTexture != null) { w = cam.targetTexture.width; h = cam.targetTexture.height; }
                if (w <= 0 || h <= 0) return;
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                bool ok = false;
                try
                {
                    var req = new RenderPipeline.StandardRequest { destination = rt };
                    RenderPipeline.SubmitRenderRequest(cam, req);
                    ok = true;
                }
                catch (Exception) { ok = false; }
                if (ok)
                {
                    RenderTexture prev = RenderTexture.active;
                    try
                    {
                        RenderTexture.active = rt;
                        var tex = new Texture2D(w, h, TextureFormat.RGB24, false, false);
                        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                        tex.Apply(false, true);
                        tex.wrapMode = TextureWrapMode.Clamp;
                        _shot = tex;
                    }
                    catch (Exception) { _shot = null; }
                    finally { RenderTexture.active = prev; }
                }
                RenderTexture.ReleaseTemporary(rt);
            }

            void Generate(MeshGenerationContext mgc)
            {
                Rect rect = contentRect;
                if (rect.width <= 0f || rect.height <= 0f) return;
                float ppu = 1f;
                IPanel panel = this.panel;
                if (panel != null)
                {
                    float s = panel.scaledPixelsPerPoint;
                    if (s > 0.01f) ppu = s;
                }
                Matrix4x4 m = worldTransform;
                float sx = m.m00 * ppu, sy = m.m11 * ppu;
                if (Mathf.Abs(sx) < 1e-5f) sx = ppu;
                if (Mathf.Abs(sy) < 1e-5f) sy = ppu;
                float ox = m.m03 * ppu, oy = m.m13 * ppu;
                float wPx = rect.width * Mathf.Abs(sx), hPx = rect.height * Mathf.Abs(sy);
                int originX = Mathf.RoundToInt(ox + rect.x * sx), originY = Mathf.RoundToInt(oy + rect.y * sy);

                if (_mode == Mode.None)
                {
                    if (_cover > 0.001f) DrawSolid(mgc, originX, originY, wPx, hPx, sx, sy, ox, oy, new Color(Dark.r, Dark.g, Dark.b, _cover));
                    return;
                }

                if (_mode == Mode.TearOut && _cover > 0.001f)
                    DrawSolid(mgc, originX, originY, wPx, hPx, sx, sy, ox, oy, new Color(Dark.r, Dark.g, Dark.b, _cover));

                int cell = Mathf.Max(4, Mathf.RoundToInt(hPx / 72f));
                int cols = Mathf.CeilToInt(wPx / cell), rows = Mathf.CeilToInt(hPx / cell);
                float p = Mathf.Clamp01(_t / Duration);
                _verts.Clear();
                _inds.Clear();

                for (int r = 0; r < rows; r++)
                {
                    float rowDelay = Hash(r, 3.17f) * 0.35f;
                    for (int c = 0; c < cols; c++)
                    {
                        float local = Mathf.Clamp01((p - rowDelay) / Mathf.Max(0.01f, 1f - rowDelay));
                        if (local >= 1f) continue;
                        float h = Hash(c * 7.13f + r * 31.7f, 1.91f);
                        float fall = local * local;
                        int yOff = Mathf.RoundToInt(fall * hPx * (0.15f + 0.55f * h));
                        int xOff = Mathf.RoundToInt((Hash(c * 3.1f + r * 5.7f, 8.3f) - 0.5f) * cell * 2f * local);
                        int x = originX + c * cell + xOff, y = originY + r * cell + yOff;
                        if (y >= originY + hPx) continue;
                        float alpha = 1f - Mathf.SmoothStep(0.65f, 1f, local);
                        if (alpha <= 0.01f) continue;

                        if (_mode == Mode.TearOut && _shot != null)
                        {
                            float u0 = c / (float)cols, u1 = (c + 1) / (float)cols;
                            float v1 = 1f - r / (float)rows, v0 = 1f - (r + 1) / (float)rows;
                            float k = Mathf.Lerp(1f, 0.28f, local);
                            var tint = new Color(k, Mathf.Lerp(1f, 0.16f, local), Mathf.Lerp(1f, 0.20f, local), alpha);
                            AddQuad(x, y, cell, sx, sy, ox, oy, tint, u0, v0, u1, v1);
                        }
                        else if (_mode == Mode.Uncover)
                        {
                            AddQuad(x, y, cell, sx, sy, ox, oy, new Color(Dark.r, Dark.g, Dark.b, alpha), 0f, 0f, 0f, 0f);
                        }
                    }
                }
                if (_verts.Count == 0) return;
                Upload(mgc, _mode == Mode.TearOut && _shot != null ? _shot : null);
            }

            static float Hash(float a, float b)
            {
                float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f;
                return v - Mathf.Floor(v);
            }

            void AddQuad(int x, int y, int size, float sx, float sy, float ox, float oy, Color tint, float u0, float v0, float u1, float v1)
            {
                float x0 = (x - ox) / sx, y0 = (y - oy) / sy;
                float x1 = (x + size - ox) / sx, y1 = (y + size - oy) / sy;
                Color32 t = tint;
                int b = _verts.Count;
                _verts.Add(new Vertex { position = new Vector3(x0, y0, 0f), tint = t, uv = new Vector2(u0, v0) });
                _verts.Add(new Vertex { position = new Vector3(x1, y0, 0f), tint = t, uv = new Vector2(u1, v0) });
                _verts.Add(new Vertex { position = new Vector3(x1, y1, 0f), tint = t, uv = new Vector2(u1, v1) });
                _verts.Add(new Vertex { position = new Vector3(x0, y1, 0f), tint = t, uv = new Vector2(u0, v1) });
                _inds.Add(b); _inds.Add(b + 1); _inds.Add(b + 2);
                _inds.Add(b); _inds.Add(b + 2); _inds.Add(b + 3);
            }

            void DrawSolid(MeshGenerationContext mgc, int x, int y, float w, float h, float sx, float sy, float ox, float oy, Color tint)
            {
                float x0 = (x - ox) / sx, y0 = (y - oy) / sy;
                float x1 = (x + w - ox) / sx, y1 = (y + h - oy) / sy;
                float u0 = 0.5f - 0.25f / sx, u1 = 0.5f + 0.25f / sx;
                float v0 = 0.5f - 0.25f / sy, v1 = 0.5f + 0.25f / sy;
                Color32 t = tint;
                _verts.Clear(); _inds.Clear();
                _verts.Add(new Vertex { position = new Vector3(x0, y0, 0f), tint = t, uv = new Vector2(u0, v0) });
                _verts.Add(new Vertex { position = new Vector3(x1, y0, 0f), tint = t, uv = new Vector2(u1, v0) });
                _verts.Add(new Vertex { position = new Vector3(x1, y1, 0f), tint = t, uv = new Vector2(u1, v1) });
                _verts.Add(new Vertex { position = new Vector3(x0, y1, 0f), tint = t, uv = new Vector2(u0, v1) });
                _inds.Add(0); _inds.Add(1); _inds.Add(2); _inds.Add(0); _inds.Add(2); _inds.Add(3);
                Upload(mgc, null);
            }

            void Upload(MeshGenerationContext mgc, Texture2D tex)
            {
                const int MaxVerts = 60000;
                int vStart = 0, iStart = 0;
                while (vStart < _verts.Count)
                {
                    int vCount = Mathf.Min(MaxVerts, _verts.Count - vStart);
                    vCount -= vCount % 4;
                    if (vCount <= 0) break;
                    int iCount = (vCount / 4) * 6;
                    MeshWriteData wd = tex != null ? mgc.Allocate(vCount, iCount, tex) : mgc.Allocate(vCount, iCount);
                    for (int k = 0; k < vCount; k++) wd.SetNextVertex(_verts[vStart + k]);
                    for (int k = 0; k < iCount; k++) wd.SetNextIndex((ushort)(_inds[iStart + k] - vStart));
                    vStart += vCount;
                    iStart += iCount;
                }
            }
        }
    }
}
