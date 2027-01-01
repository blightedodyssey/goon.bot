using UnityEngine;

namespace Gutrot
{
    /// <summary>Five petals in the corner. A lost one goes grey. Never a number.</summary>
    public sealed class PetalBar : MonoBehaviour
    {
        PaintBill[] _petal;
        Vector3 _full;
        Camera _cam;
        float _aspect = -1f, _size = -1f;
        int _shown = -1;

        public void Build()
        {
            Texture2D tex = Resources.Load<Texture2D>("Paint/petal_0");
            if (tex == null) tex = Resources.Load<Texture2D>("Paint/puffcap_0");
            _cam = GetComponent<Camera>();
            float k = _cam != null && _cam.orthographic ? _cam.orthographicSize / 0.2867f : 1f;
            _full = new Vector3(0.04f * k, 0.055f * k, 1f);
            _petal = new PaintBill[Hero.Full];
            for (int i = 0; i < _petal.Length; i++)
            {
                _petal[i] = PaintBill.Make(transform, tex, 0.055f * k);
                _petal[i].transform.localRotation = Quaternion.identity;
            }
            Layout();
        }

        public void Sync(int petals)
        {
            if (_petal == null || petals == _shown) return;
            _shown = petals;
            Apply();
        }

        void LateUpdate() { Layout(); }

        void Layout()
        {
            if (_petal == null || _cam == null || !_cam.orthographic) return;
            if (Mathf.Abs(_cam.aspect - _aspect) < 0.001f && Mathf.Abs(_cam.orthographicSize - _size) < 0.001f) return;
            _aspect = _cam.aspect;
            _size = _cam.orthographicSize;
            float k = _size / 0.2867f;
            _full = new Vector3(0.04f * k, 0.055f * k, 1f);
            float halfH = _size, halfW = _size * _aspect;
            float margin = 0.06f * halfH;
            float x0 = -halfW + margin + _full.x * 0.5f;
            float y0 = halfH - margin - _full.y;
            float stepX = 0.055f * k;
            for (int i = 0; i < _petal.Length; i++)
                _petal[i].transform.localPosition = new Vector3(x0 + i * stepX, y0, 1.15f);
            Apply();
        }

        void Apply()
        {
            if (_petal == null) return;
            for (int i = 0; i < _petal.Length; i++)
            {
                bool live = i < _shown;
                _petal[i].Grey(_shown < 0 || live ? 0f : 1f);
                _petal[i].transform.localScale = _shown < 0 || live ? _full : _full * 0.72f;
            }
        }
    }
}
