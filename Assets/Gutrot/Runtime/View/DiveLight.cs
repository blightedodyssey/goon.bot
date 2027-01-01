using UnityEngine;

namespace Gutrot
{
    /// <summary>Borrows the outside light for the length of a dive and gives it back untouched.</summary>
    public sealed class DiveLight
    {
        static readonly string[] Names = { "_GutSkyTop", "_GutSkyMid", "_GutSkyLow", "_GutSkyHigh", "_GutFog", "_GutOrb", "_GutGlow" };
        static readonly Vector4[] Belly =
        {
            new Vector4(0.56f, 0.34f, 0.27f), new Vector4(0.34f, 0.17f, 0.18f), new Vector4(0.17f, 0.06f, 0.1f),
            new Vector4(0.2f, 0.05f, 0.09f), new Vector4(0.1f, 0.022f, 0.05f, 0.024f)
        };

        readonly Vector4[] _saved = new Vector4[Names.Length];
        readonly float _peek, _rot, _sunPower;
        readonly Color _sunColour;
        readonly Quaternion _sunTurn;
        readonly Light _sun;
        readonly Texture _sky0, _sky1, _sky2;
        Color _tint = Color.black;
        float _dim;
        Vector3 _lamp;
        bool _lit;

        public DiveLight()
        {
            for (int i = 0; i < Names.Length; i++) _saved[i] = Shader.GetGlobalVector(Names[i]);
            _peek = Shader.GetGlobalFloat("_GutPeek");
            _rot = Shader.GetGlobalFloat("_GutRot");
            _sky0 = Shader.GetGlobalTexture("_Sky0");
            _sky1 = Shader.GetGlobalTexture("_Sky1");
            _sky2 = Shader.GetGlobalTexture("_Sky2");
            _sun = RenderSettings.sun;
            _sunPower = _sun.intensity;
            _sunColour = _sun.color;
            _sunTurn = _sun.transform.rotation;
        }

        /// <summary>Haze is 0 high above the rooms, so they can be seen whole, and 1 on the floor.</summary>
        public void Tick(float dt, Vector3 orb, float glow, Color room, Vector3? grub, float dark, float haze)
        {
            float k = _lit ? 1f - Mathf.Exp(-4f * dt) : 1f;
            _tint = Color.Lerp(_tint, room.linear, k);
            // In a glowgrub room the grubs are the light and you are not.
            _dim = Mathf.Lerp(_dim, grub.HasValue ? 0.84f + dark * 0.15f : 0f, k);
            _lamp = Vector3.Lerp(_lamp, grub.HasValue ? grub.Value - orb : Vector3.zero, _lit ? 1f - Mathf.Exp(-9f * dt) : 1f);
            _lit = true;

            float lit = 1f - _dim;
            bool painted = Look.Belly != null;
            if (!painted)
            {
                for (int i = 0; i < Belly.Length; i++)
                {
                    Vector4 v = Belly[i];
                    float keep = i == 4 ? 1f : Mathf.Lerp(0.12f, 1f, lit);
                    if (i < 3) v = Vector4.Lerp(v, new Vector4(_tint.r, _tint.g, _tint.b) * 0.6f, 0.22f);
                    v = new Vector4(v.x * keep, v.y * keep, v.z * keep, v.w * haze);
                    Shader.SetGlobalVector(Names[i], v);
                }
            }
            else
            {
                // Keep the evening sky, nudged toward this room, and drop the fog that was smearing the walls.
                for (int i = 0; i < 4; i++)
                {
                    Vector4 v = Vector4.Lerp(_saved[i], new Vector4(_tint.r, _tint.g, _tint.b, _saved[i].w), 0.12f);
                    if (i < 4) v = new Vector4(v.x * Mathf.Lerp(0.55f, 1f, lit), v.y * Mathf.Lerp(0.55f, 1f, lit), v.z * Mathf.Lerp(0.55f, 1f, lit), v.w);
                    Shader.SetGlobalVector(Names[i], v);
                }
                Vector4 fog = _saved[4];
                fog = Vector4.Lerp(fog, new Vector4(_tint.r, _tint.g, _tint.b, fog.w), 0.12f);
                fog.w = 0.0035f * haze;
                Shader.SetGlobalVector(Names[4], fog);
                Texture skyA = Look.BellySky0 != null ? Look.BellySky0 : Look.BellySky2;
                Texture skyB = Look.BellySky2 != null ? Look.BellySky2 : skyA;
                if (skyA != null)
                {
                    Shader.SetGlobalTexture("_Sky0", skyA);
                    Shader.SetGlobalTexture("_Sky1", skyA);
                    Shader.SetGlobalTexture("_Sky2", skyB);
                }
            }

            Vector3 at = orb + _lamp;
            Color c = Color.Lerp(Look.Honey.linear, _tint, 0.3f) * ((1f + glow * 0.9f) * Mathf.Lerp(1f, 1.5f * (1f - dark * 0.85f), _dim));
            // You stay the brightest thing in a painted room.
            if (painted) c *= 1.2f;
            Shader.SetGlobalVector(Names[5], new Vector4(at.x, at.y, at.z, DiveRun.Radius));
            Shader.SetGlobalVector(Names[6], new Vector4(c.r, c.g, c.b, Mathf.Lerp(11f + glow * 2f, 6.5f - dark * 2.5f, Mathf.Clamp01(_dim * 1.4f))));
            Shader.SetGlobalVector("_GutBody", new Vector4(orb.x, orb.y, orb.z, 1f));
            Shader.SetGlobalFloat("_GutPeek", 0f);
            // Painted rooms peel with the real rot. The old dive locked it at 0.4, which is the murk.
            if (!painted) Shader.SetGlobalFloat("_GutRot", 0.4f);
            _sun.intensity = (painted ? 0.95f : 0.55f) * lit;
            _sun.color = painted ? new Color(1f, 0.94f, 0.86f) : new Color(1f, 0.66f, 0.5f);
            _sun.transform.rotation = Quaternion.Euler(painted ? 58f : 68f, 200f, 0f);
        }

        public void Restore()
        {
            for (int i = 0; i < Names.Length; i++) Shader.SetGlobalVector(Names[i], _saved[i]);
            Shader.SetGlobalFloat("_GutPeek", _peek);
            Shader.SetGlobalFloat("_GutRot", _rot);
            Shader.SetGlobalVector("_GutBody", Vector4.zero);
            if (_sky0 != null) Shader.SetGlobalTexture("_Sky0", _sky0);
            if (_sky1 != null) Shader.SetGlobalTexture("_Sky1", _sky1);
            if (_sky2 != null) Shader.SetGlobalTexture("_Sky2", _sky2);
            if (_sun == null) return;
            _sun.intensity = _sunPower;
            _sun.color = _sunColour;
            _sun.transform.rotation = _sunTurn;
        }
    }
}
