using UnityEngine;

namespace Gutrot
{
    /// <summary>Five petals in the corner. A lost one goes grey. Never a number.</summary>
    public sealed class PetalBar : MonoBehaviour
    {
        PaintBill[] _petal;
        Vector3 _full;
        int _shown = -1;

        public void Build()
        {
            Texture2D tex = Resources.Load<Texture2D>("Paint/petal_0");
            if (tex == null) tex = Resources.Load<Texture2D>("Paint/puffcap_0");
            float k = 1f;
            Camera cam = GetComponent<Camera>();
            if (cam != null && cam.orthographic) k = cam.orthographicSize / 0.2867f;
            _full = new Vector3(0.04f * k, 0.055f * k, 1f);
            _petal = new PaintBill[Hero.Full];
            for (int i = 0; i < _petal.Length; i++)
            {
                _petal[i] = PaintBill.Make(transform, tex, 0.055f * k);
                _petal[i].transform.localPosition = new Vector3((-0.46f + i * 0.055f) * k, 0.25f * k, 1.15f);
                _petal[i].transform.localRotation = Quaternion.identity;
                _petal[i].transform.localScale = _full;
            }
        }

        public void Sync(int petals)
        {
            if (_petal == null || petals == _shown) return;
            _shown = petals;
            for (int i = 0; i < _petal.Length; i++)
            {
                bool live = i < petals;
                _petal[i].Grey(live ? 0f : 1f);
                _petal[i].transform.localScale = live ? _full : _full * 0.72f;
            }
        }
    }
}
