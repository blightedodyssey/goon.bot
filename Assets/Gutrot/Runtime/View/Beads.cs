using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    /// <summary>The powers you hold, worn as glowing beads that drift round you. Bigger and brighter means rarer.</summary>
    public sealed class Beads
    {
        readonly Transform _parent;
        readonly List<Transform> _all = new List<Transform>();
        readonly List<Mesh> _meshes = new List<Mesh>();
        int _made = -1;

        public Beads(Transform parent) { _parent = parent; }

        public static Color Of(Tier tier) => tier == Tier.Raw ? Look.Bone : tier == Tier.Ripe ? Look.Leaf : tier == Tier.Rotten ? new Color(0.72f, 0.42f, 1f) : Look.Honey;

        /// <summary>Radius is the orb's, in the parent's units. Shown goes from 0 to 1.</summary>
        public void Tick(PowerSet powers, float radius, float shown)
        {
            int sign = 0;
            foreach (Power p in powers.Held) sign = sign * 31 + (int)p.Kind * 4 + (int)p.Tier + 1;
            if (sign != _made) { _made = sign; Make(powers); }
            for (int i = 0; i < _all.Count; i++)
            {
                float a = Time.time * 0.55f + i * 6.2832f / _all.Count, tier = (int)powers.Held[i].Tier;
                _all[i].localPosition = new Vector3(Mathf.Cos(a) * 1.28f, -0.3f + Mathf.Sin(a * 2f + i) * 0.12f, Mathf.Sin(a) * 1.28f) * radius;
                _all[i].localRotation = Quaternion.Euler(0f, Time.time * 50f, 20f);
                _all[i].localScale = Vector3.one * (radius * (0.085f + tier * 0.022f) * shown);
            }
        }

        void Make(PowerSet powers)
        {
            Clear();
            foreach (Power p in powers.Held)
            {
                Color tier = Of(p.Tier), kind = Look.Of(p.Kind);
                var k = new MeshKit();
                k.Blob(MeshKit.Tone(kind, 0.35f), MeshKit.Tone(Color.Lerp(kind, Color.white, 0.3f), 0.5f), 0.15f, (int)p.Kind, 6, 9);
                for (int ring = 0; ring <= (int)p.Tier; ring++)
                {
                    float tilt = ring * 45f;
                    k.Move(Vector3.zero, Quaternion.Euler(tilt, tilt * 2f, 0f), Vector3.one);
                    k.Tube(t => new Vector3(Mathf.Cos(t * 6.2832f), 0f, Mathf.Sin(t * 6.2832f)) * 1.45f, t => 0.11f, t => MeshKit.Tone(tier, 0.9f), 18, 4);
                }
                Mesh m = k.Bake("Bead");
                _meshes.Add(m);
                _all.Add(DiveParts.Make("Bead " + p.Name, _parent, m, Look.Inside, false));
            }
        }

        public void Clear()
        {
            foreach (Transform t in _all) if (t != null) Object.Destroy(t.gameObject);
            foreach (Mesh m in _meshes) Object.Destroy(m);
            _all.Clear();
            _meshes.Clear();
        }
    }
}
