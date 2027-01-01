using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gutrot
{
    /// <summary>
    /// A room you can walk around in that is one painting. tools/rooms/block.py writes the blocks, a painter paints over
    /// them, and this lays the painting back on. Files: Resources/Rooms/NAME/room.bytes, day, late.
    /// </summary>
    public sealed class PaintedRoom : MonoBehaviour
    {
        public const float Yaw = 45f, Pitch = 42f;
        static readonly int LookId = Shader.PropertyToID("_RoomLook"), RightId = Shader.PropertyToID("_RoomRight"), UpId = Shader.PropertyToID("_RoomUp");
        static readonly int LampId = Shader.PropertyToID("_RoomLamp"), GlowId = Shader.PropertyToID("_RoomGlow"), FeetId = Shader.PropertyToID("_RoomFeet"), WetId = Shader.PropertyToID("_RoomWet");
        readonly Vector4[] _lamp = new Vector4[8], _glow = new Vector4[8], _feet = new Vector4[12], _wet = new Vector4[12];
        int _feetN, _lampN, _wetN;

        /// <summary>The point the painting is centred on, and how many metres it is across.</summary>
        public Vector3 Centre { get; private set; }
        public float Wide { get; private set; }

        public static bool Has(string name) => Resources.Load<TextAsset>("Rooms/" + name + "/room") != null && Resources.Load<Texture2D>("Rooms/" + name + "/day") != null;

        public static PaintedRoom Make(string name, Transform parent)
        {
            var go = new GameObject("Room " + name);
            go.transform.SetParent(parent, false);
            var room = go.AddComponent<PaintedRoom>();
            room.Build(name);
            return room;
        }

        void Build(string name)
        {
            var day = Resources.Load<Texture2D>("Rooms/" + name + "/day");
            var late = Resources.Load<Texture2D>("Rooms/" + name + "/late");
            using (var read = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Rooms/" + name + "/room").bytes)))
            {
                Centre = new Vector3(read.ReadSingle(), read.ReadSingle(), read.ReadSingle());
                Wide = read.ReadSingle();
                var groups = new Vector3[2][];
                for (int g = 0; g < 2; g++)
                {
                    var at = new Vector3[read.ReadInt32()];
                    for (int i = 0; i < at.Length; i++) at[i] = new Vector3(read.ReadSingle(), read.ReadSingle(), read.ReadSingle());
                    groups[g] = at;
                }
                for (int g = 0; g < 2; g++)
                {
                    var at = groups[g];
                    if (at.Length == 0) continue;
                    float top = -999f;
                    for (int i = 0; i < at.Length; i++) top = Mathf.Max(top, at[i].y);
                    bool wet = top < 0f;
                    var tri = new int[at.Length];
                    for (int i = 0; i < at.Length; i++) tri[i] = i;
                    var mesh = new Mesh { name = wet ? "Water" : "Blocks", indexFormat = IndexFormat.UInt32, vertices = at, triangles = tri };
                    mesh.RecalculateBounds();
                    mesh.UploadMeshData(true);
                    var part = new GameObject(mesh.name);
                    part.transform.SetParent(transform, false);
                    part.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mat = new Material(Resources.Load<Shader>("GutRoom"));
                    mat.SetTexture("_Day", day);
                    mat.SetTexture("_Late", late != null ? late : day);
                    mat.SetFloat("_Wet", wet ? 1f : 0f);
                    var show = part.AddComponent<MeshRenderer>();
                    show.sharedMaterial = mat;
                    show.shadowCastingMode = ShadowCastingMode.Off;
                    show.receiveShadows = false;
                }
            }
            Quaternion eye = Quaternion.Euler(Pitch, Yaw, 0f);
            Shader.SetGlobalVector(LookId, new Vector4(Centre.x, Centre.y, Centre.z, Wide));
            Shader.SetGlobalVector(RightId, eye * Vector3.right);
            Shader.SetGlobalVector(UpId, eye * Vector3.up);
            Flush();
        }

        /// <summary>Call once a frame for each light and each pair of feet, then Flush.</summary>
        public void Lamp(Vector3 at, float far, Color glow)
        {
            if (_lampN >= _lamp.Length) return;
            _lamp[_lampN] = new Vector4(at.x, at.y, at.z, far);
            _glow[_lampN++] = glow;
        }

        public void Feet(Vector3 at, float r)
        {
            if (_feetN < _feet.Length) _feet[_feetN++] = new Vector4(at.x, at.y, at.z, r);
        }

        public void Wet(Vector3 at, float r)
        {
            if (_wetN < _wet.Length) _wet[_wetN++] = new Vector4(at.x, at.y, at.z, r);
        }

        public void Flush()
        {
            for (int i = _lampN; i < _lamp.Length; i++) { _lamp[i] = new Vector4(0f, -999f, 0f, 0.001f); _glow[i] = Vector4.zero; }
            for (int i = _feetN; i < _feet.Length; i++) _feet[i] = new Vector4(0f, -999f, 0f, 0.001f);
            for (int i = _wetN; i < _wet.Length; i++) _wet[i] = new Vector4(0f, -999f, 0f, 0.001f);
            Shader.SetGlobalVectorArray(LampId, _lamp);
            Shader.SetGlobalVectorArray(GlowId, _glow);
            Shader.SetGlobalVectorArray(FeetId, _feet);
            Shader.SetGlobalVectorArray(WetId, _wet);
            _lampN = _feetN = _wetN = 0;
        }

        /// <summary>Keeps the camera's middle where the painting still fills the screen.</summary>
        public Vector3 Hold(Vector3 focus, float height, float aspect)
        {
            Quaternion eye = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 r = eye * Vector3.right, u = eye * Vector3.up, d = focus - Centre;
            float x = Vector3.Dot(d, r), y = Vector3.Dot(d, u);
            float mx = Mathf.Max(0f, Wide * 0.5f - height * aspect * 0.5f - 0.3f), my = Mathf.Max(0f, Wide * 9f / 32f - height * 0.5f - 0.3f);
            return focus + r * (Mathf.Clamp(x, -mx, mx) - x) + u * (Mathf.Clamp(y, -my, my) - y);
        }
    }
}
