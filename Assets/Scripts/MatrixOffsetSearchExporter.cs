using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// Экспортирует найденные смещения и метаданные поиска в JSON файл.
/// </summary>
public static class MatrixOffsetSearchExporter
{
    public static void Export(
        string path,
        IList<MatrixOffsetSearchResult> results,
        float tolerance,
        int modelCount,
        int spaceCount)
    {
        MatrixOffsetSearchExport export = new MatrixOffsetSearchExport
        {
            generatedAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            condition = "для каждой матрицы модели выражение \"смещение * матрица_модели\" присутствует в пространстве",
            tolerance = tolerance,
            modelCount = modelCount,
            spaceCount = spaceCount,
            foundOffsetCount = results.Count,
            offsets = new MatrixOffsetExportEntry[results.Count]
        };

        for (int i = 0; i < results.Count; i++)
        {
            MatrixOffsetSearchResult result = results[i];
            export.offsets[i] = new MatrixOffsetExportEntry
            {
                candidateSpaceIndex = result.CandidateSpaceIndex,
                maxError = result.MaxError,
                offset = MatrixRecord.FromMatrix(result.Offset),
                matchedSpaceIndices = result.MatchedSpaceIndices
            };
        }

        File.WriteAllText(path, JsonUtility.ToJson(export, true));
    }
}

