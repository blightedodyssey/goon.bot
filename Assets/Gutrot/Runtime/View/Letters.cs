using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UColor = UnityEngine.Color;

namespace Gutrot
{
    /// <summary>Our own pixel lettering: a 7 by 11 bitmap table cut like bone, drawn as quads in UI Toolkit.</summary>
    public sealed class PixelText : VisualElement
    {
        const int Rows = 11, LineGap = 2, LineStep = Rows + LineGap;
        const float TearTime = 0.35f;
        static readonly int RotId = Shader.PropertyToID("_GutRot");
        static readonly UColor RawRed = new UColor(0.80f, 0.12f, 0.08f, 1f);
        static readonly UColor Outline = new UColor(0.10f, 0.055f, 0.085f, 0.95f);

        struct Glyph
        {
            public int W;
            public ushort[] Rows;
        }

        struct Cell
        {
            public int X, Y;
            public Color32 C;
        }

        struct Seg
        {
            public int Start, End, Width;
        }

        static readonly Glyph[] Ascii = new Glyph[128];
        static readonly Dictionary<char, Glyph> Extra = new Dictionary<char, Glyph>();
        static readonly Glyph Fallback = new Glyph { W = 6, Rows = new ushort[Rows] };
        static bool _fontBuilt;
        static int _counter;

        readonly int _id = ++_counter;
        readonly List<Cell> _under = new List<Cell>(256), _over = new List<Cell>(512);
        readonly List<Seg> _segs = new List<Seg>(16);
        readonly List<Vertex> _verts = new List<Vertex>(2048);
        readonly List<int> _indices = new List<int>(3072);

        string _text = "", _outText = "";
        float _inTear, _outTear = 1f;
        bool _animIn, _animOut;
        float _pixelSize = 2f;
        UColor _color = UColor.white;
        TextAnchor _align = TextAnchor.MiddleCenter;
        bool _wraps;
        bool _lossOn;
        float _lossSeed = 1.7f, _lossTimer, _gradeK, _lastTime;

        public PixelText()
        {
            if (!_fontBuilt) BuildFont();
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Generate;
            RegisterCallback<GeometryChangedEvent>(OnGeometry);
            _lastTime = Time.unscaledTime;
            schedule.Execute(Step).Every(16);
        }

        public string Text
        {
            get => _text;
            set
            {
                value ??= "";
                if (value == _text) return;
                _outText = _text;
                _outTear = _text.Length > 0 ? 0f : 1f;
                _animOut = _text.Length > 0;
                _text = value;
                _inTear = value.Length > 0 ? 1f : 0f;
                _animIn = value.Length > 0;
                _lastTime = Time.unscaledTime;
                MarkDirtyRepaint();
            }
        }

        /// <summary>0 is clean and still, 1 has come apart sideways into square trails.</summary>
        public float Tear
        {
            get => _inTear;
            set
            {
                float v = Mathf.Clamp01(value);
                if (v == _inTear) return;
                _inTear = v;
                _animIn = false;
                MarkDirtyRepaint();
            }
        }

        public bool Busy => _animIn || _animOut;

        public float PixelSize
        {
            get => _pixelSize;
            set { value = Mathf.Max(0.5f, value); if (value == _pixelSize) return; _pixelSize = value; MarkDirtyRepaint(); }
        }

        public UColor Color
        {
            get => _color;
            set { if (value == _color) return; _color = value; MarkDirtyRepaint(); }
        }

        public TextAnchor Align
        {
            get => _align;
            set { if (value == _align) return; _align = value; MarkDirtyRepaint(); }
        }

        public bool Wraps
        {
            get => _wraps;
            set { if (value == _wraps) return; _wraps = value; MarkDirtyRepaint(); }
        }

        void OnGeometry(GeometryChangedEvent e) => MarkDirtyRepaint();

        void Step()
        {
            float now = Time.unscaledTime;
            float dt = now - _lastTime;
            _lastTime = now;
            if (dt < 0f) dt = 0f;
            if (dt > 0.1f) dt = 0.1f;
            bool changed = false;
            if (_animOut)
            {
                _outTear = Mathf.Min(1f, _outTear + dt / TearTime);
                if (_outTear >= 1f) { _animOut = false; _outText = ""; }
                changed = true;
            }
            if (_animIn)
            {
                _inTear = Mathf.Max(0f, _inTear - dt / TearTime);
                if (_inTear <= 0f) _animIn = false;
                changed = true;
            }
            float rot = Mathf.Clamp01(Shader.GetGlobalFloat(RotId));
            if (rot > 0.7f)
            {
                if (!_lossOn) { _lossOn = true; _lossTimer = 0f; changed = true; }
                _lossTimer -= dt;
                if (_lossTimer <= 0f && !_animIn && !_animOut && _text.Length > 0)
                {
                    _lossTimer = Random.Range(0.22f, 0.55f);
                    _lossSeed = Random.value * 97f + 1.3f;
                    changed = true;
                }
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, rot));
                if (Mathf.Abs(k - _gradeK) > 0.01f) { _gradeK = k; changed = true; }
            }
            else if (_lossOn || _gradeK != 0f)
            {
                _lossOn = false; _gradeK = 0f; changed = true;
            }
            if (changed) MarkDirtyRepaint();
        }

        void Generate(MeshGenerationContext mgc)
        {
            Rect rect = contentRect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            _under.Clear();
            _over.Clear();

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
            int cellPx = Mathf.Max(1, Mathf.RoundToInt(_pixelSize * ppu));

            UColor baseCol = _color;
            if (_gradeK > 0f) baseCol = UColor.Lerp(baseCol, RawRed, _gradeK * 0.18f);

            if (_outText.Length > 0 && _outTear < 1f)
                Layout(_outText, _outTear, false, baseCol, cellPx, rect, ox, oy, sx, sy);
            if (_text.Length > 0)
                Layout(_text, _inTear, _lossOn && _inTear <= 0f && !_animOut, baseCol, cellPx, rect, ox, oy, sx, sy);
            if (_under.Count == 0 && _over.Count == 0) return;

            _verts.Clear();
            _indices.Clear();
            for (int pass = 0; pass < 2; pass++)
            {
                List<Cell> list = pass == 0 ? _under : _over;
                for (int i = 0; i < list.Count; i++)
                {
                    Cell c = list[i];
                    float x0 = (c.X - ox) / sx, y0 = (c.Y - oy) / sy;
                    float x1 = (c.X + cellPx - ox) / sx, y1 = (c.Y + cellPx - oy) / sy;
                    float u0 = 0.5f - 0.25f / sx, u1 = 0.5f + 0.25f / sx;
                    float v0 = 0.5f - 0.25f / sy, v1 = 0.5f + 0.25f / sy;
                    int b = _verts.Count;
                    var v = new Vertex { position = new Vector3(x0, y0, 0f), tint = c.C, uv = new Vector2(u0, v0) };
                    _verts.Add(v);
                    v.position = new Vector3(x1, y0, 0f); v.uv = new Vector2(u1, v0); _verts.Add(v);
                    v.position = new Vector3(x1, y1, 0f); v.uv = new Vector2(u1, v1); _verts.Add(v);
                    v.position = new Vector3(x0, y1, 0f); v.uv = new Vector2(u0, v1); _verts.Add(v);
                    _indices.Add(b); _indices.Add(b + 1); _indices.Add(b + 2);
                    _indices.Add(b); _indices.Add(b + 2); _indices.Add(b + 3);
                }
            }

            const int MaxVerts = 60000;
            int vStart = 0, iStart = 0;
            while (vStart < _verts.Count)
            {
                int vCount = Mathf.Min(MaxVerts, _verts.Count - vStart);
                vCount -= vCount % 4;
                if (vCount <= 0) break;
                int iCount = (vCount / 4) * 6;
                MeshWriteData wd = mgc.Allocate(vCount, iCount);
                for (int k = 0; k < vCount; k++) wd.SetNextVertex(_verts[vStart + k]);
                for (int k = 0; k < iCount; k++) wd.SetNextIndex((ushort)(_indices[iStart + k] - vStart));
                vStart += vCount;
                iStart += iCount;
            }
        }

        void Layout(string text, float tear, bool allowLoss, UColor baseCol, int cellPx, Rect rect, float ox, float oy, float sx, float sy)
        {
            float contentWpx = rect.width * Mathf.Abs(sx), contentHpx = rect.height * Mathf.Abs(sy);
            float leftPx = ox + rect.x * sx, topPx = oy + rect.y * sy;
            int maxCells = Mathf.Max(1, Mathf.FloorToInt(contentWpx / cellPx));
            BuildSegments(text, maxCells);

            int lines = _segs.Count;
            if (lines == 0) return;
            float totalCells = lines * LineStep - LineGap;
            float yCells;
            int v = Vertical(_align);
            if (v < 0) yCells = 0f;
            else if (v > 0) yCells = contentHpx / cellPx - totalCells;
            else yCells = (contentHpx / cellPx - totalCells) * 0.5f;
            int startY = Mathf.RoundToInt(topPx + yCells * cellPx);

            Color32 baseC32 = baseCol;
            Color32 outlineC32 = Outline;
            float seed = 1.31f + _id * 0.071f;

            for (int li = 0; li < lines; li++)
            {
                Seg seg = _segs[li];
                int h = Horizontal(_align);
                float xCells;
                if (h < 0) xCells = 0f;
                else if (h > 0) xCells = contentWpx / cellPx - seg.Width;
                else xCells = (contentWpx / cellPx - seg.Width) * 0.5f;
                int startX = Mathf.RoundToInt(leftPx + xCells * cellPx);
                int lineTop = li * LineStep;
                int cursor = 0;

                for (int ci = seg.Start; ci < seg.End; ci++)
                {
                    char ch = text[ci];
                    Glyph g = GetGlyph(ch);
                    if (g.W > 0 && g.Rows != null)
                    {
                        for (int r = 0; r < Rows; r++)
                        {
                            ushort bits = g.Rows[r];
                            if (bits == 0) continue;
                            for (int col = 0; col < g.W; col++)
                            {
                                if ((bits & (1 << col)) == 0) continue;
                                int gx = cursor + col, gy = lineTop + r;
                                if (allowLoss && Hash(gx, gy, _lossSeed) < 0.055f) continue;
                                EmitCell(g, col, r, gx, gy, tear, seed, startX, startY, cellPx, baseC32, outlineC32);
                            }
                        }
                    }
                    cursor += g.W + 1;
                }
            }
        }

        void EmitCell(Glyph g, int col, int row, int gx, int gy, float tear, float seed, int startX, int startY, int cellPx, Color32 baseC32, Color32 outlineC32)
        {
            float h = Hash(gx, gy, seed);
            float rowH = Hash(0, gy, seed + 5.17f);
            int dir = rowH > 0.5f ? 1 : -1;
            float vt = 0.16f + 0.74f * h;
            int reach = Mathf.RoundToInt(tear * tear * (1.5f + 4.5f * h));
            int dx = dir * reach;
            bool mainOn = tear <= vt;

            if (mainOn)
            {
                // One dark outline pixel around the letter, under every fill.
                for (int ny = -1; ny <= 1; ny++)
                    for (int nx = -1; nx <= 1; nx++)
                    {
                        if (nx == 0 && ny == 0) continue;
                        int nc = col + nx, nr = row + ny;
                        if (nc >= 0 && nc < g.W && nr >= 0 && nr < Rows && (g.Rows[nr] & (1 << nc)) != 0) continue;
                        AddCell(_under, startX + (gx + dx + nx) * cellPx, startY + (gy + ny) * cellPx, outlineC32);
                    }
                AddCell(_over, startX + (gx + dx) * cellPx, startY + gy * cellPx, baseC32);
            }

            int trails = Mathf.FloorToInt(tear * (2f + 4f * rowH));
            for (int k = 1; k <= trails; k++)
            {
                if (tear >= 0.999f || tear >= vt + 0.11f * k) continue;
                UColor tc = baseC32;
                int tone = k % 3;
                if (tone == 1) tc = UColor.Lerp(tc, UColor.white, 0.18f);
                else if (tone == 2) tc = UColor.Lerp(tc, Outline, 0.30f);
                else tc = UColor.Lerp(tc, Outline, 0.55f);
                AddCell(_over, startX + (gx + dx - dir * k) * cellPx, startY + gy * cellPx, tc);
            }
        }

        static void AddCell(List<Cell> list, int x, int y, Color32 c)
        {
            list.Add(new Cell { X = x, Y = y, C = c });
        }

        static int Horizontal(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft:
                case TextAnchor.MiddleLeft:
                case TextAnchor.LowerLeft: return -1;
                case TextAnchor.UpperRight:
                case TextAnchor.MiddleRight:
                case TextAnchor.LowerRight: return 1;
                default: return 0;
            }
        }

        static int Vertical(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft:
                case TextAnchor.UpperCenter:
                case TextAnchor.UpperRight: return -1;
                case TextAnchor.LowerLeft:
                case TextAnchor.LowerCenter:
                case TextAnchor.LowerRight: return 1;
                default: return 0;
            }
        }

        void BuildSegments(string text, int maxCells)
        {
            _segs.Clear();
            int n = text.Length, i = 0;
            while (i < n)
            {
                int lineEnd = i;
                while (lineEnd < n && text[lineEnd] != '\n') lineEnd++;
                int s = i;
                while (true)
                {
                    int e, width;
                    if (_wraps)
                    {
                        e = s; width = 0; int lastSpace = -1;
                        while (e < lineEnd)
                        {
                            int adv = Advance(text[e]);
                            if (width + adv > maxCells && e > s) break;
                            width += adv;
                            if (text[e] == ' ') lastSpace = e;
                            e++;
                        }
                        if (e < lineEnd && text[e] != ' ' && lastSpace > s)
                        {
                            e = lastSpace;
                            width = Measure(text, s, e);
                        }
                    }
                    else
                    {
                        e = lineEnd;
                        width = Measure(text, s, e);
                    }
                    if (width > 0) width -= 1;
                    _segs.Add(new Seg { Start = s, End = e, Width = Mathf.Max(0, width) });
                    s = e;
                    while (s < lineEnd && text[s] == ' ') s++;
                    if (s >= lineEnd) break;
                }
                i = lineEnd + 1;
            }
            if (n == 0) return;
            if (_segs.Count == 0) _segs.Add(new Seg { Start = 0, End = 0, Width = 0 });
        }

        static int Measure(string text, int s, int e)
        {
            int w = 0;
            for (int i = s; i < e; i++) w += Advance(text[i]);
            return w;
        }

        static int Advance(char c)
        {
            Glyph g = GetGlyph(c);
            return g.W + 1;
        }

        static float Hash(int x, int y, float seed)
        {
            float v = Mathf.Sin(x * 12.9898f + y * 78.233f + seed * 37.719f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        // ---- The bitmap table: 7 by 11 cells, proportional widths ----

        static Glyph GetGlyph(char c)
        {
            if (!_fontBuilt) BuildFont();
            if (c < 128)
            {
                Glyph g = Ascii[c];
                if (g.W > 0) return g;
            }
            if (Extra.TryGetValue(c, out Glyph e)) return e;
            return Ascii['?'].W > 0 ? Ascii['?'] : Fallback;
        }

        static void Add(char c, params string[] rows)
        {
            int w = 0;
            for (int r = 0; r < rows.Length; r++) if (rows[r].Length > w) w = rows[r].Length;
            if (w > 7) w = 7;
            if (w <= 0) return;
            var g = new Glyph { W = w, Rows = new ushort[Rows] };
            for (int r = 0; r < Rows && r < rows.Length; r++)
            {
                string s = rows[r];
                ushort bits = 0;
                for (int x = 0; x < s.Length && x < w; x++)
                    if (s[x] == '#' || s[x] == 'X' || s[x] == 'O') bits |= (ushort)(1 << x);
                g.Rows[r] = bits;
            }
            if (c < 128) Ascii[c] = g; else Extra[c] = g;
        }

        static void BuildFont()
        {
            _fontBuilt = true;
            Ascii[' '] = new Glyph { W = 3, Rows = new ushort[Rows] };

            Add('A', "..##..", ".#..#.", "#....#", "#....#", "#....#", "######", "#....#", "#....#", "#....#");
            Add('B', "#####.", "#....#", "#....#", "#....#", "#####.", "#....#", "#....#", "#....#", "#####.");
            Add('C', ".####.", "#....#", "#.....", "#.....", "#.....", "#.....", "#.....", "#....#", ".####.");
            Add('D', "#####.", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", "#####.");
            Add('E', "######", "#.....", "#.....", "#.....", "#####.", "#.....", "#.....", "#.....", "######");
            Add('F', "######", "#.....", "#.....", "#.....", "#####.", "#.....", "#.....", "#.....", "#.....");
            Add('G', ".####.", "#....#", "#.....", "#.....", "#.....", "#..###", "#....#", "#....#", ".####.");
            Add('H', "#....#", "#....#", "#....#", "#....#", "######", "#....#", "#....#", "#....#", "#....#");
            Add('I', "###", ".#.", ".#.", ".#.", ".#.", ".#.", ".#.", ".#.", "###");
            Add('J', "..###", "....#", "....#", "....#", "....#", "....#", "....#", "#...#", ".###.");
            Add('K', "#....#", "#...#.", "#..#..", "#.#...", "##....", "#.#...", "#..#..", "#...#.", "#....#");
            Add('L', "#....", "#....", "#....", "#....", "#....", "#....", "#....", "#....", "#####");
            Add('M', "#.....#", "##...##", "#.#.#.#", "#..#..#", "#.....#", "#.....#", "#.....#", "#.....#", "#.....#");
            Add('N', "#.....#", "##....#", "#.#...#", "#.#...#", "#..#..#", "#..#..#", "#...#.#", "#...#.#", "#....##");
            Add('O', ".####.", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", ".####.");
            Add('P', "#####.", "#....#", "#....#", "#....#", "#####.", "#.....", "#.....", "#.....", "#.....");
            Add('Q', ".####.", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", "#..#.#", ".##..#", ".....#", "......");
            Add('R', "#####.", "#....#", "#....#", "#....#", "#####.", "#.#...", "#..#..", "#...#.", "#....#");
            Add('S', ".####.", "#....#", "#.....", "#.....", ".####.", ".....#", ".....#", "#....#", ".####.");
            Add('T', "######", "..##..", "..##..", "..##..", "..##..", "..##..", "..##..", "..##..", "..##..");
            Add('U', "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", ".####.");
            Add('V', "#.....#", "#.....#", "#.....#", "#.....#", ".#...#.", ".#...#.", "..#.#..", "..#.#..", "...#...");
            Add('W', "#.....#", "#.....#", "#.....#", "#.....#", "#..#..#", "#..#..#", "#.#.#.#", "#.#.#.#", ".#...#.");
            Add('X', "#.....#", "#.....#", ".#...#.", ".#...#.", "..#.#..", ".#...#.", ".#...#.", "#.....#", "#.....#");
            Add('Y', "#.....#", "#.....#", ".#...#.", ".#...#.", "..#.#..", "...#...", "...#...", "...#...", "...#...");
            Add('Z', "######", ".....#", "....#.", "...#..", "..#...", ".#....", "#.....", "#.....", "######");

            Add('a', ".....", ".....", ".###.", "....#", ".####", "#...#", "#...#", "#...#", ".####", ".....", ".....");
            Add('b', "#....", "#....", "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.", ".....", ".....");
            Add('c', ".....", ".....", ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###.", ".....", ".....");
            Add('d', "....#", "....#", ".####", "#...#", "#...#", "#...#", "#...#", "#...#", ".####", ".....", ".....");
            Add('e', ".....", ".....", ".###.", "#...#", "#...#", "#####", "#....", "#...#", ".###.", ".....", ".....");
            Add('f', "..##", ".#..", "####", ".#..", ".#..", ".#..", ".#..", ".#..", ".#..", "....", "....");
            Add('g', ".....", ".....", ".####", "#...#", "#...#", "#...#", "#...#", "#...#", ".####", "....#", ".###.");
            Add('h', "#....", "#....", "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".....", ".....");
            Add('i', ".#.", "...", ".#.", ".#.", ".#.", ".#.", ".#.", ".#.", ".#.", "...", "...");
            Add('j', "...#", "....", "...#", "...#", "...#", "...#", "...#", "...#", "...#", "#..#", ".##.");
            Add('k', "#....", "#....", "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#", ".....", ".....");
            Add('l', ".#.", ".#.", ".#.", ".#.", ".#.", ".#.", ".#.", ".#.", ".#.", "...", "...");
            Add('m', ".......", ".......", "#######", "#..#..#", "#..#..#", "#..#..#", "#..#..#", "#..#..#", "#..#..#", ".......", ".......");
            Add('n', ".....", ".....", "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".....", ".....");
            Add('o', ".....", ".....", ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.", ".....", ".....");
            Add('p', ".....", ".....", "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.", "#....", "#....");
            Add('q', ".....", ".....", ".####", "#...#", "#...#", "#...#", "#...#", "#...#", ".####", "....#", "....#");
            Add('r', "....", "....", "#.##", "##..", "#...", "#...", "#...", "#...", "#...", "....", "....");
            Add('s', ".....", ".....", ".####", "#....", "#....", ".###.", "....#", "....#", "####.", ".....", ".....");
            Add('t', ".#..", ".#..", "####", ".#..", ".#..", ".#..", ".#..", ".#..", "..##", "....", "....");
            Add('u', ".....", ".....", "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".####", ".....", ".....");
            Add('v', ".....", ".....", "#...#", "#...#", "#...#", "#...#", ".#.#.", ".#.#.", "..#..", ".....", ".....");
            Add('w', ".......", ".......", "#.....#", "#.....#", "#.....#", "#..#..#", "#..#..#", "#.#.#.#", ".#...#.", ".......", ".......");
            Add('x', ".....", ".....", "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#", ".....", ".....");
            Add('y', ".....", ".....", "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".####", "....#", ".###.");
            Add('z', ".....", ".....", "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####", ".....", ".....");

            Add('0', ".####.", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", "#....#", ".####.");
            Add('1', "..#.", ".##.", "..#.", "..#.", "..#.", "..#.", "..#.", "..#.", "####");
            Add('2', ".####.", "#....#", ".....#", "....#.", "...#..", "..#...", ".#....", "#.....", "######");
            Add('3', ".####.", "#....#", ".....#", ".....#", "..###.", ".....#", ".....#", "#....#", ".####.");
            Add('4', "....#.", "...#.#", "..#..#", ".#...#", "#....#", "######", ".....#", ".....#", ".....#");
            Add('5', "######", "#.....", "#.....", "#####.", ".....#", ".....#", ".....#", "#....#", ".####.");
            Add('6', ".####.", "#....#", "#.....", "#.....", "#####.", "#....#", "#....#", "#....#", ".####.");
            Add('7', "######", ".....#", ".....#", "....#.", "...#..", "..#...", "..#...", "..#...", "..#...");
            Add('8', ".####.", "#....#", "#....#", "#....#", ".####.", "#....#", "#....#", "#....#", ".####.");
            Add('9', ".####.", "#....#", "#....#", "#....#", ".#####", ".....#", ".....#", "#....#", ".####.");

            Add('.', "..", "..", "..", "..", "..", "..", "..", "##", "##", "..", "..");
            Add(',', "..", "..", "..", "..", "..", "..", "..", "##", "##", ".#", "#.");
            Add('\'', "##", "##", ".#", "..", "..", "..", "..", "..", "..", "..", "..");
            Add('!', "##", "##", "##", "##", "##", "##", "..", "..", "##", "..", "..");
            Add('?', ".####.", "#....#", ".....#", "....#.", "...#..", "...#..", "......", "...#..", "...#..", "......", "......");
            Add('-', ".....", ".....", ".....", ".....", "#####", ".....", ".....", ".....", ".....", ".....", ".....");
            Add(':', "..", "..", "..", "##", "..", "..", "..", "##", "..", "..", "..");
            Add('·', "..", "..", "..", "..", "##", "##", "..", "..", "..", "..", "..");

            Add('←', ".......", "..#....", ".#.....", "#......", "#######", "#......", ".#.....", "..#....", ".......");
            Add('→', ".......", "....#..", ".....#.", "......#", "#######", "......#", ".....#.", "....#..", ".......");
            Add('↑', "..#..", ".###.", "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#..");
            Add('↓', "..#..", "..#..", "..#..", "..#..", "..#..", "..#..", "#####", ".###.", "..#..");
        }
    }
}
