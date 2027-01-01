using UnityEngine;

namespace Gutrot
{
    /// <summary>
    /// The camera's way in and out. The tiny belly and the walkable one are the same shape, so one scale, turn and shift
    /// takes a camera looking at the first to the same picture of the second. That swap happens as the skin closes over the lens.
    /// </summary>
    public sealed class DiveFall
    {
        public const float InTime = 0.6f, DropTime = 1f, RiseTime = 0.6f, OutTime = 0.55f;
        const float Kick = 96f;

        readonly Camera _cam;
        readonly Transform _eye, _iris;
        readonly Mesh _irisMesh;
        readonly Vector3 _fromAt, _belly, _gateAt;
        readonly Quaternion _fromLook, _bellyTurn, _gateLook;
        readonly float _fromView, _shrink;

        /// <summary>The camera yaw inside that shows the same side of the rooms.</summary>
        public float Yaw { get; }

        public DiveFall(Camera cam, Orb orb, BellyView belly, float yaw)
        {
            _cam = cam;
            _eye = cam.transform;
            _fromAt = _eye.position; _fromLook = _eye.rotation; _fromView = cam.fieldOfView;
            _belly = belly.Place(orb.Map.Rooms[0]);
            _bellyTurn = belly.transform.rotation;
            _shrink = belly.RoomSize / DivePlan.Scale;

            _gateLook = Quaternion.Euler(54f, yaw, 0f);
            Vector3 back = _gateLook * Vector3.back, off = _belly - orb.Position;
            // Where the line from the first room back to the camera leaves the skin.
            float b = Vector3.Dot(back, off), c = off.sqrMagnitude - orb.Radius * orb.Radius;
            _gateAt = _belly + back * ((Mathf.Sqrt(Mathf.Max(0f, b * b - c)) - b) * 0.97f);
            Yaw = DiveSteer.Yaw(Quaternion.Inverse(_bellyTurn) * (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward));

            _irisMesh = Iris();
            _iris = DiveParts.Make("Iris", _eye, _irisMesh, Look.Inside, false);
            _iris.localPosition = Vector3.forward * 0.3f;
            _iris.gameObject.SetActive(false);
        }

        float GateHeight => (_gateAt - _belly).magnitude / _shrink;
        Quaternion GateInside => Quaternion.Inverse(_bellyTurn) * _gateLook;

        /// <summary>Outside, from where you were to the skin. Run it backwards to come out.</summary>
        public void Outside(float u)
        {
            float e = u * u * (1.6f - 0.6f * u);
            _eye.SetPositionAndRotation(Vector3.Lerp(_fromAt, _gateAt, e), Quaternion.Slerp(_fromLook, _gateLook, Mathf.SmoothStep(0f, 1f, u)));
            _cam.fieldOfView = Mathf.Lerp(_fromView, Kick, u * u * u);
            Hole(Mathf.InverseLerp(1f, 0.66f, u));
        }

        /// <summary>Inside, from the skin (0) to the small orb's own camera (1).</summary>
        public void Inside(float u, DiveEye eye, DivePlan plan)
        {
            float e = 1f - (1f - u) * (1f - u) * (1f - u);
            Quaternion look = Quaternion.Slerp(GateInside, eye.Look, e);
            // Height shrinks by the same share every moment, so the rooms grow evenly.
            float far = GateHeight * Mathf.Pow(eye.Length / GateHeight, e);
            Vector3 focus = Vector3.Lerp(DiveWorld.Origin + plan.Start.Centre, eye.Focus, e);
            _eye.SetPositionAndRotation(focus - look * Vector3.forward * far, look);
            _cam.fieldOfView = Mathf.Lerp(Kick, DiveEye.View, e);
            Hole(Mathf.InverseLerp(0f, 0.22f, u));
        }

        void Hole(float open)
        {
            bool shown = open < 1f;
            if (_iris.gameObject.activeSelf != shown) _iris.gameObject.SetActive(shown);
            float size = Mathf.Max(0.003f, open * open * 1.1f);
            _iris.localScale = new Vector3(size, size, 1f);
            _iris.localRotation = Quaternion.Euler(0f, 0f, open * 50f);
        }

        /// <summary>A wall of skin with a wobbly hole of radius 1. It stays wider than the screen however small the hole gets.</summary>
        static Mesh Iris()
        {
            const int sides = 40;
            float[] radius = { 1f, 1.07f, 1.3f, 2f, 1500f };
            Color[] tone =
            {
                MeshKit.Tone(Look.Honey, 0.8f), MeshKit.Tone(Look.Skin, 0.5f), MeshKit.Tone(Look.Skin, 0.25f), MeshKit.Tone(Look.Flesh, 0.3f), MeshKit.Tone(Look.Flesh, 0.3f)
            };
            var points = new Vector3[sides * radius.Length];
            var normals = new Vector3[points.Length];
            var colours = new Color[points.Length];
            var tris = new int[sides * (radius.Length - 1) * 6];
            for (int r = 0, n = 0; r < radius.Length; r++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides, wobble = 1f + Mathf.Sin(a * 3f + 1f) * 0.1f + Mathf.Sin(a * 7f) * 0.05f;
                    int i = r * sides + s;
                    points[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (radius[r] * wobble);
                    normals[i] = Vector3.back;
                    colours[i] = tone[r];
                    if (r == radius.Length - 1) continue;
                    int b = r * sides + (s + 1) % sides;
                    tris[n++] = i; tris[n++] = b; tris[n++] = b + sides;
                    tris[n++] = i; tris[n++] = b + sides; tris[n++] = i + sides;
                }
            return new Mesh { name = "Iris", vertices = points, normals = normals, colors = colours, triangles = tris, bounds = new Bounds(Vector3.zero, Vector3.one * 100f) };
        }

        public void End()
        {
            if (_iris != null) Object.Destroy(_iris.gameObject);
            Object.Destroy(_irisMesh);
        }
    }
}
