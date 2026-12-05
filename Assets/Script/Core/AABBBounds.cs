using UnityEngine;

public sealed class AABBBounds
{
    public int ID { get; }
    public EntityType Type { get; private set; }
    public bool IsActive { get; set; } = true;

    public Vector3 Center { get; private set; }
    public Vector3 Size { get; private set; }
    public Vector3 Extents { get; private set; }
    public Vector3 Min { get; private set; }
    public Vector3 Max { get; private set; }
    public Matrix4x4 Matrix { get; set; }

    public AABBBounds(Vector3 center, Vector3 size, int id, EntityType type)
    {
        ID = id;
        Type = type;
        UpdateBounds(center, size);
        Matrix = Matrix4x4.identity;
    }

    public void UpdateBounds(Vector3 center, Vector3 size)
    {
        Center = center;
        Size = new Vector3(
            Mathf.Abs(size.x),
            Mathf.Abs(size.y),
            Mathf.Abs(size.z)
        );

        Extents = Size * 0.5f;
        Min = Center - Extents;
        Max = Center + Extents;
    }

    public bool Intersects(AABBBounds other)
    {
        return Intersects(other.Min, other.Max);
    }

    public bool Intersects(Vector3 otherMin, Vector3 otherMax)
    {
        // Strict overlap: touching faces are not penetration.
        return Min.x < otherMax.x && Max.x > otherMin.x &&
               Min.y < otherMax.y && Max.y > otherMin.y &&
               Min.z < otherMax.z && Max.z > otherMin.z;
    }
}
