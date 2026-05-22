using System;
using UnityEngine;

/// <summary>
/// Разбирает входной JSON с матрицами и возвращает массив записей MatrixRecord.
/// </summary>
public static class MatrixOffsetSearchJsonParser
{
    public static MatrixRecord[] ParseRootArray(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException("JSON-файл пуст.");
        }

        // JsonUtility не умеет десериализовать корневой массив, поэтому временно оборачиваем его.
        string wrappedJson = "{\"items\":" + json + "}";
        MatrixArrayWrapper wrapper = JsonUtility.FromJson<MatrixArrayWrapper>(wrappedJson);

        if (wrapper == null || wrapper.items == null)
        {
            throw new InvalidOperationException("JSON не содержит массива матриц.");
        }

        return wrapper.items;
    }
}

