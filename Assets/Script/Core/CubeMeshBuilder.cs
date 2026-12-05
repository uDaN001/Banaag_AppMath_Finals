using UnityEngine;

// Creates a centered cube with 24 vertices so each face has flat normals
// and independent UV coordinates.
public static class CubeMeshBuilder
{
    public static Mesh Build(float width, float height, float depth)
    {
        if (width <= 0f || height <= 0f || depth <= 0f)
        {
            Debug.LogError("CubeMeshBuilder: dimensions must be greater than zero.");
            return null;
        }

        float x = width * 0.5f;
        float y = height * 0.5f;
        float z = depth * 0.5f;

        Vector3[][] faces =
        {
            // Front (-Z)
            new Vector3[] {
                new Vector3(-x,-y,-z), new Vector3(-x, y,-z),
                new Vector3( x, y,-z), new Vector3( x,-y,-z)
            },
            // Back (+Z)
            new Vector3[] {
                new Vector3(-x,-y, z), new Vector3( x,-y, z),
                new Vector3( x, y, z), new Vector3(-x, y, z)
            },
            // Left (-X)
            new Vector3[] {
                new Vector3(-x,-y, z), new Vector3(-x, y, z),
                new Vector3(-x, y,-z), new Vector3(-x,-y,-z)
            },
            // Right (+X)
            new Vector3[] {
                new Vector3( x,-y,-z), new Vector3( x, y,-z),
                new Vector3( x, y, z), new Vector3( x,-y, z)
            },
            // Bottom (-Y)
            new Vector3[] {
                new Vector3(-x,-y,-z), new Vector3( x,-y,-z),
                new Vector3( x,-y, z), new Vector3(-x,-y, z)
            },
            // Top (+Y)
            new Vector3[] {
                new Vector3(-x, y, z), new Vector3( x, y, z),
                new Vector3( x, y,-z), new Vector3(-x, y,-z)
            }
        };

        Vector3[] vertices = new Vector3[24];
        Vector2[] uvs = new Vector2[24];
        int[] triangles = new int[36];

        for (int face = 0; face < 6; face++)
        {
            int v = face * 4;
            for (int corner = 0; corner < 4; corner++)
            {
                vertices[v + corner] = faces[face][corner];
            }

            uvs[v + 0] = new Vector2(0f, 0f);
            uvs[v + 1] = new Vector2(0f, 1f);
            uvs[v + 2] = new Vector2(1f, 1f);
            uvs[v + 3] = new Vector2(1f, 0f);

            int t = face * 6;
            triangles[t + 0] = v + 0;
            triangles[t + 1] = v + 1;
            triangles[t + 2] = v + 2;
            triangles[t + 3] = v + 0;
            triangles[t + 4] = v + 2;
            triangles[t + 5] = v + 3;
        }

        Mesh mesh = new Mesh();
        mesh.name = "ProceduralCenteredCube";
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
