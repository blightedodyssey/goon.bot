using UnityEngine;

namespace Gutrot
{
    /// <summary>The floor as the rules see it: height, bounds, water, edges and walls.</summary>
    public interface IGround
    {
        float Height(float x, float z, float near);
        bool Inside(float x, float z);
        bool InPool(float x, float z);
        bool Voids(float x, float z);
        bool Drops(Vector2 from, Vector2 to);
        bool Swallows(Vector2 from, Vector2 to);
        bool Climbs(Vector2 from, Vector2 to);
        Vector2 Slide(Vector2 from, Vector2 to);
        Vector2 Push(Vector2 to, float r, out bool hit, out Vector2 normal);
        bool Drops(Vector2 from, Vector2 to, float near);
        bool Swallows(Vector2 from, Vector2 to, float near);
        bool Climbs(Vector2 from, Vector2 to, float near);
        Vector2 Slide(Vector2 from, Vector2 to, float near);
        Vector2 Push(Vector2 to, float r, float near, out bool hit, out Vector2 normal);
    }
}
