using System;
using UnityEngine;

/// <summary>
/// Обертка для десериализации корневого JSON-массива матриц через JsonUtility.
/// </summary>
[Serializable]
public sealed class MatrixArrayWrapper
{
    public MatrixRecord[] items = Array.Empty<MatrixRecord>();
}

/// <summary>
/// Сериализуемое представление матрицы 4x4 в формате входных и выходных JSON файлов.
/// </summary>
[Serializable]
public sealed class MatrixRecord
{
    public float m00;
    public float m10;
    public float m20;
    public float m30;

    public float m01;
    public float m11;
    public float m21;
    public float m31;

    public float m02;
    public float m12;
    public float m22;
    public float m32;

    public float m03;
    public float m13;
    public float m23;
    public float m33;

    public Matrix4x4 ToMatrix()
    {
        Matrix4x4 matrix = new Matrix4x4();

        matrix.m00 = m00;
        matrix.m10 = m10;
        matrix.m20 = m20;
        matrix.m30 = m30;

        matrix.m01 = m01;
        matrix.m11 = m11;
        matrix.m21 = m21;
        matrix.m31 = m31;

        matrix.m02 = m02;
        matrix.m12 = m12;
        matrix.m22 = m22;
        matrix.m32 = m32;

        matrix.m03 = m03;
        matrix.m13 = m13;
        matrix.m23 = m23;
        matrix.m33 = m33;

        return matrix;
    }

    public static MatrixRecord FromMatrix(Matrix4x4 matrix)
    {
        return new MatrixRecord
        {
            m00 = matrix.m00,
            m10 = matrix.m10,
            m20 = matrix.m20,
            m30 = matrix.m30,

            m01 = matrix.m01,
            m11 = matrix.m11,
            m21 = matrix.m21,
            m31 = matrix.m31,

            m02 = matrix.m02,
            m12 = matrix.m12,
            m22 = matrix.m22,
            m32 = matrix.m32,

            m03 = matrix.m03,
            m13 = matrix.m13,
            m23 = matrix.m23,
            m33 = matrix.m33
        };
    }
}

/// <summary>
/// Результат проверки одного смещения-кандидата.
/// </summary>
public sealed class MatrixOffsetSearchResult
{
    public Matrix4x4 Offset { get; private set; }
    public int CandidateSpaceIndex { get; private set; }
    public int[] MatchedSpaceIndices { get; private set; }
    public float MaxError { get; private set; }

    public MatrixOffsetSearchResult(
        Matrix4x4 offset,
        int candidateSpaceIndex,
        int[] matchedSpaceIndices,
        float maxError)
    {
        Offset = offset;
        CandidateSpaceIndex = candidateSpaceIndex;
        MatchedSpaceIndices = matchedSpaceIndices;
        MaxError = maxError;
    }
}

/// <summary>
/// Корневой объект экспорта найденных смещений.
/// </summary>
[Serializable]
public sealed class MatrixOffsetSearchExport
{
    public string generatedAtUtc;
    public string condition;
    public float tolerance;
    public int modelCount;
    public int spaceCount;
    public int foundOffsetCount;
    public MatrixOffsetExportEntry[] offsets;
}

/// <summary>
/// Экспортная запись для одного найденного смещения.
/// </summary>
[Serializable]
public sealed class MatrixOffsetExportEntry
{
    public int candidateSpaceIndex;
    public float maxError;
    public MatrixRecord offset;
    public int[] matchedSpaceIndices;
}
