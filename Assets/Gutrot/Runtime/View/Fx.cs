using UnityEngine;

namespace Gutrot
{
    /// <summary>Little blobs that fly off things.</summary>
    public static class Fx
    {
        static ParticleSystem _puffs;

        public static void Build(Transform parent)
        {
            var go = new GameObject("Puffs");
            go.transform.SetParent(parent, false);
            _puffs = go.AddComponent<ParticleSystem>();
            _puffs.Stop();
            var main = _puffs.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.gravityModifier = 0.9f;
            var emission = _puffs.emission;
            emission.enabled = false;
            var shape = _puffs.shape;
            shape.enabled = false;
            var size = _puffs.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var draw = go.GetComponent<ParticleSystemRenderer>();
            var kit = new MeshKit();
            kit.Blob(Color.white * 0.8f, Color.white, 0f, 0f, 4, 6);
            draw.renderMode = ParticleSystemRenderMode.Mesh;
            draw.mesh = kit.Bake("Puff");
            draw.sharedMaterial = Look.Inside;
            draw.enableGPUInstancing = false;
        }

        /// <summary>One blob going one way, for wind.</summary>
        public static void Stream(Vector3 at, Vector3 velocity, Color colour, float size)
        {
            Color c = colour.linear;
            c.a = 0.4f;
            _puffs.Emit(new ParticleSystem.EmitParams { position = at, velocity = velocity, startSize = size, startLifetime = 0.6f, startColor = c }, 1);
        }

        public static void Puff(Vector3 at, Color colour, int count, float size, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.onUnitSphere;
                d.y = Mathf.Abs(d.y) * 1.2f;
                Color c = Color.Lerp(colour, Look.Butter, Random.Range(0.25f, 0.6f)).linear;
                c.a = 0.15f;
                _puffs.Emit(new ParticleSystem.EmitParams
                {
                    position = at + d * size,
                    velocity = d * (speed * Random.Range(0.5f, 1.2f)),
                    startSize = size * Random.Range(0.6f, 1.5f),
                    startLifetime = Random.Range(0.3f, 0.65f),
                    startColor = c
                }, 1);
            }
        }
    }
}
