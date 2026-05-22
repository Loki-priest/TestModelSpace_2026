using UnityEngine;

/// <summary>
/// Содержит математические утилиты для сравнения матриц.
/// </summary>
public static class MatrixOffsetSearchMath
{
    public static float MaxAbsoluteDifference(Matrix4x4 left, Matrix4x4 right)
    {
        float maxDifference = 0f;

        for (int row = 0; row < 4; row++)
        {
            for (int column = 0; column < 4; column++)
            {
                maxDifference = Mathf.Max(
                    maxDifference,
                    Mathf.Abs(left[row, column] - right[row, column]));
            }
        }

        return maxDifference;
    }
}
