using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Выполняет проверку кандидатов смещения и отсев дубликатов результатов.
/// </summary>
public sealed class MatrixOffsetSearchSolver
{
    private readonly IList<Matrix4x4> _model;
    private readonly MatrixOffsetSpaceIndex _spaceIndex;
    private readonly float _tolerance;

    public MatrixOffsetSearchSolver(
        IList<Matrix4x4> model,
        MatrixOffsetSpaceIndex spaceIndex,
        float tolerance)
    {
        _model = model;
        _spaceIndex = spaceIndex;
        _tolerance = tolerance;
    }

    /// <summary>
    /// Построение кандидата:
    ///     offset * modelAnchor = spaceCandidate
    /// поэтому:
    ///     offset = spaceCandidate * inverse(modelAnchor)
    /// </summary>
    public MatrixOffsetSearchResult ValidateCandidate(Matrix4x4 offset, int candidateSpaceIndex)
    {
        int[] matchedIndices = new int[_model.Count];
        HashSet<int> usedSpaceIndices = new HashSet<int>();
        float maxError = 0f;

        for (int i = 0; i < _model.Count; i++)
        {
            Matrix4x4 transformed = offset * _model[i];

            int matchedIndex;
            float error;

            if (!_spaceIndex.TryFindMatch(
                    transformed,
                    usedSpaceIndices,
                    _tolerance,
                    out matchedIndex,
                    out error))
            {
                return null;
            }

            usedSpaceIndices.Add(matchedIndex);
            matchedIndices[i] = matchedIndex;
            maxError = Mathf.Max(maxError, error);
        }

        return new MatrixOffsetSearchResult(offset, candidateSpaceIndex, matchedIndices, maxError);
    }

    public bool TryAddUniqueResult(IList<MatrixOffsetSearchResult> results, MatrixOffsetSearchResult candidate)
    {
        for (int i = 0; i < results.Count; i++)
        {
            if (MatrixOffsetSearchMath.MaxAbsoluteDifference(results[i].Offset, candidate.Offset) <= _tolerance)
            {
                return false;
            }
        }

        results.Add(candidate);
        return true;
    }
}
