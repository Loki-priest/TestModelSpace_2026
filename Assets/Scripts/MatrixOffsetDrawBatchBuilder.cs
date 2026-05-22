using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Формирует батчи матриц трансформации для отрисовки через DrawMeshInstanced.
/// </summary>
public static class MatrixOffsetDrawBatchBuilder
{
    private const int MaxInstancesPerBatch = 1023;

    public static List<Matrix4x4[]> Build(IList<Matrix4x4> sourceMatrices, float scale)
    {
        List<Matrix4x4[]> batches = new List<Matrix4x4[]>();
        Matrix4x4 scaleMatrix = Matrix4x4.Scale(Vector3.one * scale);

        for (int start = 0; start < sourceMatrices.Count; start += MaxInstancesPerBatch)
        {
            int count = Mathf.Min(MaxInstancesPerBatch, sourceMatrices.Count - start);
            Matrix4x4[] batch = new Matrix4x4[count];

            for (int i = 0; i < count; i++)
            {
                batch[i] = sourceMatrices[start + i] * scaleMatrix;
            }

            batches.Add(batch);
        }

        return batches;
    }
}
