using System.Collections.Generic;
using UnityEngine;

// Plain C# system. EnhancedMeshGenerator owns its lifetime.
public sealed class CollisionManager
{
    private readonly Dictionary<int, AABBBounds> boundsById =
        new Dictionary<int, AABBBounds>();

    private int nextId;

    public int RegisterCollider(
        Vector3 center,
        Vector3 size,
        EntityType type)
    {
        int id = nextId++;
        boundsById.Add(id, new AABBBounds(center, size, id, type));
        return id;
    }

    public bool TryGetBounds(int id, out AABBBounds bounds)
    {
        return boundsById.TryGetValue(id, out bounds);
    }

    public void UpdateCollider(int id, Vector3 center, Vector3 size)
    {
        if (boundsById.TryGetValue(id, out AABBBounds bounds))
            bounds.UpdateBounds(center, size);
    }

    public void UpdateMatrix(int id, Matrix4x4 matrix)
    {
        if (boundsById.TryGetValue(id, out AABBBounds bounds))
            bounds.Matrix = matrix;
    }

    public void RemoveCollider(int id)
    {
        boundsById.Remove(id);
    }

    public void Clear()
    {
        boundsById.Clear();
        nextId = 0;
    }

    // Reuses the caller's list; does not allocate a new result list.
    public void QueryOverlaps(
        Vector3 center,
        Vector3 size,
        int ignoredId,
        List<AABBBounds> results)
    {
        results.Clear();

        Vector3 half = new Vector3(
            Mathf.Abs(size.x) * 0.5f,
            Mathf.Abs(size.y) * 0.5f,
            Mathf.Abs(size.z) * 0.5f
        );

        Vector3 queryMin = center - half;
        Vector3 queryMax = center + half;

        foreach (KeyValuePair<int, AABBBounds> pair in boundsById)
        {
            if (pair.Key == ignoredId)
                continue;

            AABBBounds other = pair.Value;

            if (!other.IsActive)
                continue;

            if (queryMin.x < other.Max.x && queryMax.x > other.Min.x &&
                queryMin.y < other.Max.y && queryMax.y > other.Min.y &&
                queryMin.z < other.Max.z && queryMax.z > other.Min.z)
            {
                results.Add(other);
            }
        }
    }
}
