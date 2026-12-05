using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws all matrices using one mesh/material, split into 1023-instance batches.
public sealed class InstancedBoxRenderer
{
    private const int MaxBatchSize = 1023;

    private readonly Mesh mesh;
    private readonly Material material;
    private readonly Matrix4x4[] batch = new Matrix4x4[MaxBatchSize];
    private readonly int layer;

    public InstancedBoxRenderer(Mesh mesh, Material material, int layer = 0)
    {
        this.mesh = mesh;
        this.material = material;
        this.layer = layer;

        if (this.material != null && !this.material.enableInstancing)
        {
            this.material.enableInstancing = true;
            Debug.LogWarning("InstancedBoxRenderer: Enabled GPU Instancing on the material.");
        }
    }

    public void Render(List<Matrix4x4> matrices)
    {
        if (mesh == null || material == null || matrices == null || matrices.Count == 0)
            return;

        for (int start = 0; start < matrices.Count; start += MaxBatchSize)
        {
            int count = Mathf.Min(MaxBatchSize, matrices.Count - start);

            for (int i = 0; i < count; i++)
                batch[i] = matrices[start + i];

            Graphics.DrawMeshInstanced(
                mesh,
                0,
                material,
                batch,
                count,
                null,
                ShadowCastingMode.Off,
                true,
                layer
            );
        }
    }
}
