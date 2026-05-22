using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Матрицы пространства индексируются по корзинам смещения.
/// Полная проверка 4x4 с допуском остается обязательной, а корзины
/// используются только для ускорения поиска.
/// Также проверяются соседние корзины, чтобы погрешность float на границах
/// не приводила к пропуску валидного совпадения.
/// </summary>
public sealed class MatrixOffsetSpaceIndex
{
    private readonly IList<Matrix4x4> _matrices;
    private readonly Dictionary<BucketKey, List<int>> _buckets =
        new Dictionary<BucketKey, List<int>>();
    private readonly float _cellSize;

    public MatrixOffsetSpaceIndex(IList<Matrix4x4> matrices, float tolerance)
    {
        _matrices = matrices;
        _cellSize = Mathf.Max(tolerance * 4f, 0.000001f);

        for (int i = 0; i < matrices.Count; i++)
        {
            BucketKey key = CreateKey(matrices[i]);

            List<int> indices;
            if (!_buckets.TryGetValue(key, out indices))
            {
                indices = new List<int>();
                _buckets.Add(key, indices);
            }

            indices.Add(i);
        }
    }

    public bool TryFindMatch(
        Matrix4x4 target,
        HashSet<int> excludedIndices,
        float tolerance,
        out int foundIndex,
        out float foundError)
    {
        BucketKey center = CreateKey(target);
        foundIndex = -1;
        foundError = float.MaxValue;

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    BucketKey nearby = new BucketKey(center.X + x, center.Y + y, center.Z + z);
                    List<int> candidates;

                    if (!_buckets.TryGetValue(nearby, out candidates))
                    {
                        continue;
                    }

                    for (int i = 0; i < candidates.Count; i++)
                    {
                        int candidateIndex = candidates[i];

                        if (excludedIndices != null && excludedIndices.Contains(candidateIndex))
                        {
                            continue;
                        }

                        float difference = MatrixOffsetSearchMath.MaxAbsoluteDifference(target, _matrices[candidateIndex]);

                        if (difference <= tolerance && difference < foundError)
                        {
                            foundError = difference;
                            foundIndex = candidateIndex;
                        }
                    }
                }
            }
        }

        return foundIndex >= 0;
    }

    private BucketKey CreateKey(Matrix4x4 matrix)
    {
        return new BucketKey(
            Mathf.FloorToInt(matrix.m03 / _cellSize),
            Mathf.FloorToInt(matrix.m13 / _cellSize),
            Mathf.FloorToInt(matrix.m23 / _cellSize));
    }

    /// <summary>
    /// Ключ корзины по координатам переноса.
    /// </summary>
    private readonly struct BucketKey : IEquatable<BucketKey>
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Z;

        public BucketKey(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public bool Equals(BucketKey other)
        {
            return X == other.X && Y == other.Y && Z == other.Z;
        }

        public override bool Equals(object obj)
        {
            return obj is BucketKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = X;
                hash = (hash * 397) ^ Y;
                hash = (hash * 397) ^ Z;
                return hash;
            }
        }
    }
}
