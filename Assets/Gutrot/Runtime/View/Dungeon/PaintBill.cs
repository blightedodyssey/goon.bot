using UnityEngine;

namespace Gutrot
{
    /// <summary>One painted quad with its feet on the ground. Callers aim it. Nothing is allocated after setup.</summary>
    public sealed class PaintBill : MonoBehaviour
    {
        static Mesh _quad;
        static Material _mat;
        static readonly int AspectId = Shader.PropertyToID("_Aspect"), TurnId = Shader.PropertyToID("_Turn"),
            PartId = Shader.PropertyToID("_Part"), GreyId = Shader.PropertyToID("_Grey"), FadeId = Shader.PropertyToID("_Fade");

        MeshRenderer _r;
        MaterialPropertyBlock _block;
        Texture2D _a, _c, _show;
        float _height = 1f, _aspect = 1f, _turn = -1f, _grey = -1f, _fade = 1f;
        bool _on = true, _flash;

        public static Mesh SharedQuad()
        {
            if (_quad != null) return _quad;
            _quad = new Mesh { name = "DungeonQuad" };
            _quad.SetVertices(new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(0.5f, 1f, 0f), new Vector3(-0.5f, 1f, 0f) });
            _quad.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            _quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            _quad.RecalculateNormals();
            _quad.RecalculateBounds();
            return _quad;
        }

        public static PaintBill Make(Transform parent, Texture2D picture, float height)
        {
            var go = new GameObject("Bill");
            go.transform.SetParent(parent, false);
            var bill = go.AddComponent<PaintBill>();
            bill.Setup(picture, height);
            return bill;
        }

        public void Setup(Texture2D picture, float height)
        {
            _r = gameObject.AddComponent<MeshRenderer>();
            gameObject.AddComponent<MeshFilter>().sharedMesh = SharedQuad();
            _block = new MaterialPropertyBlock();
            if (_mat == null)
            {
                Shader shader = Resources.Load<Shader>("GutCard");
                if (shader != null) _mat = new Material(shader) { name = "Dungeon bill" };
            }
            _r.sharedMaterial = _mat;
            _r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _r.receiveShadows = false;
            _r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            Picture(picture, picture, height);
            if (picture == null || _mat == null) _r.enabled = false;
        }

        public void Picture(Texture2D a, Texture2D c, float height)
        {
            if (a == null || _block == null) return;
            if (a == _a && c == _c && Mathf.Abs(height - _height) < 0.001f && !_flash) return;
            _a = a;
            _c = c != null ? c : a;
            _height = height;
            _aspect = a.width / (float)Mathf.Max(1, a.height);
            _show = _a;
            _flash = false;
            _block.SetTexture("_A", _a);
            _block.SetTexture("_B", _a);
            _block.SetTexture("_C", _c);
            _block.SetFloat("_HasB", 0f);
            _block.SetFloat("_HasC", 1f);
            _block.SetFloat(AspectId, _aspect);
            _r.SetPropertyBlock(_block);
        }

        public void Show(bool on)
        {
            if (_r == null || on == _on) return;
            _on = on;
            _r.enabled = on && _mat != null && _a != null;
        }

        public void Flash(bool on, Texture2D white)
        {
            if (_block == null || _a == null || on == _flash) return;
            _flash = on;
            Texture2D tex = on && white != null ? white : _a;
            _show = tex;
            _block.SetTexture("_A", tex);
            _block.SetTexture("_B", tex);
            _block.SetTexture("_C", on && white != null ? white : _c);
            _r.SetPropertyBlock(_block);
        }

        public void Turn(float turn)
        {
            if (_block == null || Mathf.Abs(turn - _turn) < 0.01f) return;
            _turn = turn;
            _block.SetFloat(TurnId, turn);
            _r.SetPropertyBlock(_block);
        }

        public void Grey(float grey)
        {
            if (_block == null || Mathf.Abs(grey - _grey) < 0.01f) return;
            _grey = grey;
            _block.SetFloat(GreyId, grey);
            _r.SetPropertyBlock(_block);
        }

        public void Fade(float fade)
        {
            if (_block == null || Mathf.Abs(fade - _fade) < 0.01f) return;
            _fade = fade;
            _block.SetFloat(FadeId, fade);
            _r.SetPropertyBlock(_block);
        }

        public void Part()
        {
            if (_block == null) return;
            _block.SetFloat(PartId, 1f);
            _r.SetPropertyBlock(_block);
        }

        /// <summary>Billboard about Y, then pitch and lean. In an orthographic room the card tilts half the camera pitch and sits a little closer.</summary>
        public void Aim(Camera cam, float flip, float squashX, float squashY, float pitch, float lean)
        {
            if (!_on || cam == null) return;
            Vector3 p = transform.position;
            Vector3 to = cam.transform.position - p;
            to.y = 0f;
            if (to.sqrMagnitude < 1e-6f) to = Vector3.back;
            if (cam.orthographic)
            {
                transform.rotation = Quaternion.LookRotation(-to) * Quaternion.Euler(pitch + PaintedRoom.Pitch * 0.5f, 0f, lean);
                transform.position = p - cam.transform.forward * 0.14f;
            }
            else
            {
                transform.rotation = Quaternion.LookRotation(-to) * Quaternion.Euler(pitch, 0f, lean);
                transform.position = p;
            }
            float sign = flip < 0f ? -1f : 1f;
            transform.localScale = new Vector3(_height * _aspect * squashX * sign, _height * squashY, 1f);
        }
    }
}
