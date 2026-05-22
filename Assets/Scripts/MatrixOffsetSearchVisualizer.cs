using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Находит все смещения O, для которых:
///     O * model[i] присутствует в пространстве для каждого model[i].
/// </summary>
public sealed class MatrixOffsetSearchVisualizer : MonoBehaviour
{
    private const float MinTolerance = 0.000001f;
    private const float NonInvertibleDeterminantEpsilon = 0.0000001f;

    [Header("Входные JSON")]
    [SerializeField] private TextAsset modelJson;
    [SerializeField] private TextAsset spaceJson;

    [Header("Поиск")]
    [Tooltip("Допуск сравнения элементов матрицы. Для текущих файлов подходит 0.0001.")]
    [SerializeField, Min(0.000001f)] private float tolerance = 0.0001f;
    [SerializeField, Min(0)] private int anchorModelIndex = 0;
    [SerializeField] private bool fastSearchOnStart = false;
    [Tooltip("Сколько кандидатов проверяется за один кадр при анимированном поиске.")]
    [SerializeField, Min(1)] private int animatedCandidatesPerFrame = 10;

    [Header("Визуализация")]
    [SerializeField] private Mesh instanceMesh;
    [SerializeField] private Material spaceMaterial;
    [SerializeField] private Material candidateMaterial;
    [SerializeField] private Material foundMaterial;
    [SerializeField, Min(0.001f)] private float spaceObjectScale = 0.35f;
    [SerializeField, Min(0.001f)] private float modelObjectScale = 0.46f;
    [SerializeField] private bool drawSpace = true;
    [SerializeField] private bool drawTransformedModel = true;

    [Header("Экспорт")]
    [SerializeField] private string exportFileName = "offsets_found.json";
    [Tooltip("Если включено, экспорт пишется рядом с папкой Assets. Иначе используется Application.persistentDataPath.")]
    [SerializeField] private bool exportToProjectRoot = true;

    private readonly List<Matrix4x4> _model = new List<Matrix4x4>();
    private readonly List<Matrix4x4> _space = new List<Matrix4x4>();
    private readonly List<MatrixOffsetSearchResult> _results = new List<MatrixOffsetSearchResult>();

    private readonly List<Matrix4x4[]> _spaceDrawBatches = new List<Matrix4x4[]>();
    private readonly List<Matrix4x4[]> _previewDrawBatches = new List<Matrix4x4[]>();

    private MatrixOffsetSearchSolver _solver;
    private Coroutine _searchCoroutine;

    private bool _dataLoaded;
    private bool _isSearching;
    private bool _previewIsFound;
    private int _testedCandidates;
    private int _selectedResultIndex = -1;
    private float _lastSearchMilliseconds;
    private string _status = "Назначьте model.json и space.json, затем запустите поиск.";

    public string Status => _status;
    public bool IsSearching => _isSearching;
    public bool IsDataLoaded => _dataLoaded;
    public int ModelCount => _model.Count;
    public int SpaceCount => _space.Count;
    public int TestedCandidates => _testedCandidates;
    public int FoundOffsetCount => _results.Count;
    public int SelectedResultIndex => _selectedResultIndex;
    public float LastSearchMilliseconds => _lastSearchMilliseconds;
    public float Tolerance => tolerance;
    public int AnchorModelIndex => anchorModelIndex;
    public int AnimatedCandidatesPerFrame => animatedCandidatesPerFrame;
    public string ExportFileName => exportFileName;
    public bool DrawSpace => drawSpace;
    public bool DrawTransformedModel => drawTransformedModel;
    public string Summary => BuildSummary();

    private void Start()
    {
        PrepareMaterials();
        ApplyRuntimeConstraints();

        if (fastSearchOnStart)
        {
            LoadAndSearchFast();
            return;
        }

        TryLoadData();
    }

    private void Update()
    {
        if (drawSpace)
        {
            DrawBatches(_spaceDrawBatches, spaceMaterial);
        }

        if (drawTransformedModel)
        {
            Material previewMaterial = _previewIsFound ? foundMaterial : candidateMaterial;
            DrawBatches(_previewDrawBatches, previewMaterial);
        }
    }

    /// <summary>
    /// Загружает данные и сразу вычисляет все смещения.
    /// </summary>
    [ContextMenu("Загрузить И Найти Быстро")]
    public void LoadAndSearchFast()
    {
        ApplyRuntimeConstraints();
        StopActiveSearch();

        if (!TryLoadData())
        {
            return;
        }

        ResetSearchState();

        DateTime startTime = DateTime.UtcNow;
        Matrix4x4 anchorInverse = _model[anchorModelIndex].inverse;

        for (int i = 0; i < _space.Count; i++)
        {
            Matrix4x4 candidateOffset = _space[i] * anchorInverse;
            MatrixOffsetSearchResult result = _solver.ValidateCandidate(candidateOffset, i);

            _testedCandidates = i + 1;

            if (result != null)
            {
                _solver.TryAddUniqueResult(_results, result);
            }
        }

        _lastSearchMilliseconds = (float)(DateTime.UtcNow - startTime).TotalMilliseconds;
        FinishSearch();
    }

    /// <summary>
    /// Загружает данные и показывает поиск по кандидатам с анимацией.
    /// </summary>
    [ContextMenu("Загрузить И Найти С Анимацией")]
    public void LoadAndSearchAnimated()
    {
        ApplyRuntimeConstraints();
        StopActiveSearch();

        if (!TryLoadData())
        {
            return;
        }

        ResetSearchState();
        _searchCoroutine = StartCoroutine(AnimatedSearchRoutine());
    }

    public void StopActiveSearch()
    {
        bool wasSearching = _isSearching;

        if (_searchCoroutine != null)
        {
            StopCoroutine(_searchCoroutine);
            _searchCoroutine = null;
        }

        _isSearching = false;

        if (wasSearching)
        {
            _status = "Поиск остановлен.";
        }
    }

    [ContextMenu("Экспортировать Результаты")]
    public void ExportResults()
    {
        if (_results.Count == 0)
        {
            Debug.LogWarning("Смещения не найдены. Сначала запустите поиск.");
            return;
        }

        string path = GetExportPath();
        MatrixOffsetSearchExporter.Export(path, _results, tolerance, _model.Count, _space.Count);

        _status = "Экспорт завершен: " + path;
        Debug.Log(_status);

#if UNITY_EDITOR
        UnityEditor.EditorUtility.RevealInFinder(path);
#endif
    }

    public void ShowPreviousResult()
    {
        if (_results.Count == 0)
        {
            _status = "Нет найденных смещений для показа.";
            return;
        }

        SelectResult(_selectedResultIndex - 1);
    }

    public void ShowNextResult()
    {
        if (_results.Count == 0)
        {
            _status = "Нет найденных смещений для показа.";
            return;
        }

        SelectResult(_selectedResultIndex + 1);
    }

    public void ApplySettings(
        float newTolerance,
        int newAnchorModelIndex,
        int newAnimatedCandidatesPerFrame,
        string newExportFileName,
        bool newDrawSpace,
        bool newDrawTransformedModel)
    {
        tolerance = Mathf.Max(MinTolerance, newTolerance);
        anchorModelIndex = Mathf.Max(0, newAnchorModelIndex);
        animatedCandidatesPerFrame = Mathf.Max(1, newAnimatedCandidatesPerFrame);

        if (!string.IsNullOrWhiteSpace(newExportFileName))
        {
            exportFileName = newExportFileName.Trim();
        }

        drawSpace = newDrawSpace;
        drawTransformedModel = newDrawTransformedModel;
    }

    private void ApplyRuntimeConstraints()
    {
        tolerance = Mathf.Max(MinTolerance, tolerance);
        anchorModelIndex = Mathf.Max(0, anchorModelIndex);
        animatedCandidatesPerFrame = Mathf.Max(1, animatedCandidatesPerFrame);
    }

    private IEnumerator AnimatedSearchRoutine()
    {
        _isSearching = true;
        DateTime startTime = DateTime.UtcNow;
        Matrix4x4 anchorInverse = _model[anchorModelIndex].inverse;

        for (int i = 0; i < _space.Count; i++)
        {
            Matrix4x4 candidateOffset = _space[i] * anchorInverse;
            MatrixOffsetSearchResult result = _solver.ValidateCandidate(candidateOffset, i);

            _testedCandidates = i + 1;
            SetPreview(candidateOffset, result != null);

            if (result != null)
            {
                _solver.TryAddUniqueResult(_results, result);
            }

            if ((_testedCandidates % animatedCandidatesPerFrame) == 0)
            {
                _status = "Проверка кандидата " + _testedCandidates + " / " + _space.Count +
                          ". Найдено смещений: " + _results.Count;
                yield return null;
            }
        }

        _lastSearchMilliseconds = (float)(DateTime.UtcNow - startTime).TotalMilliseconds;
        _searchCoroutine = null;
        FinishSearch();
    }

    private bool TryLoadData()
    {
        if (modelJson == null || spaceJson == null)
        {
            _status = "Назначьте model.json и space.json в инспекторе.";
            Debug.LogError(_status);
            return false;
        }

        try
        {
            _model.Clear();
            _space.Clear();

            MatrixRecord[] modelRecords = MatrixOffsetSearchJsonParser.ParseRootArray(modelJson.text);
            MatrixRecord[] spaceRecords = MatrixOffsetSearchJsonParser.ParseRootArray(spaceJson.text);

            for (int i = 0; i < modelRecords.Length; i++)
            {
                _model.Add(modelRecords[i].ToMatrix());
            }

            for (int i = 0; i < spaceRecords.Length; i++)
            {
                _space.Add(spaceRecords[i].ToMatrix());
            }

            if (_model.Count == 0 || _space.Count == 0)
            {
                throw new InvalidOperationException("Входные массивы не должны быть пустыми.");
            }

            anchorModelIndex = Mathf.Clamp(anchorModelIndex, 0, _model.Count - 1);

            if (Mathf.Abs(_model[anchorModelIndex].determinant) < NonInvertibleDeterminantEpsilon)
            {
                throw new InvalidOperationException("Выбранная якорная матрица не имеет обратной.");
            }

            MatrixOffsetSpaceIndex spaceIndex = new MatrixOffsetSpaceIndex(_space, tolerance);
            _solver = new MatrixOffsetSearchSolver(_model, spaceIndex, tolerance);

            _spaceDrawBatches.Clear();
            _spaceDrawBatches.AddRange(MatrixOffsetDrawBatchBuilder.Build(_space, spaceObjectScale));
            _previewDrawBatches.Clear();

            _dataLoaded = true;
            _status = "Данные загружены. Модель: " + _model.Count + ", пространство: " + _space.Count + ".";
            Debug.Log(_status);

            return true;
        }
        catch (Exception exception)
        {
            _dataLoaded = false;
            _status = "Ошибка загрузки входных данных: " + exception.Message;
            Debug.LogError(_status);
            return false;
        }
    }

    private void ResetSearchState()
    {
        _results.Clear();
        _previewDrawBatches.Clear();
        _selectedResultIndex = -1;
        _testedCandidates = 0;
        _lastSearchMilliseconds = 0f;
        _previewIsFound = false;
        _isSearching = true;
    }

    private void FinishSearch()
    {
        _isSearching = false;

        if (_results.Count > 0)
        {
            SelectResult(0);
        }
        else
        {
            _previewDrawBatches.Clear();
        }

        _status = "Поиск завершен. Проверено: " + _testedCandidates +
                  ", найдено смещений: " + _results.Count +
                  ", время: " + _lastSearchMilliseconds.ToString("F2", CultureInfo.InvariantCulture) + " мс.";

        Debug.Log(_status);
    }

    private void SelectResult(int index)
    {
        if (_results.Count == 0)
        {
            _selectedResultIndex = -1;
            return;
        }

        _selectedResultIndex = (index % _results.Count + _results.Count) % _results.Count;
        MatrixOffsetSearchResult result = _results[_selectedResultIndex];

        SetPreview(result.Offset, true);
        _status = "Показ смещения " + (_selectedResultIndex + 1) + " / " + _results.Count +
                  ", индекс кандидата в пространстве: " + result.CandidateSpaceIndex +
                  ", максимальная ошибка: " + result.MaxError.ToString("G6", CultureInfo.InvariantCulture) + ".";
    }

    private void SetPreview(Matrix4x4 offset, bool found)
    {
        List<Matrix4x4> transformedModel = new List<Matrix4x4>(_model.Count);

        for (int i = 0; i < _model.Count; i++)
        {
            transformedModel.Add(offset * _model[i]);
        }

        _previewDrawBatches.Clear();
        _previewDrawBatches.AddRange(MatrixOffsetDrawBatchBuilder.Build(transformedModel, modelObjectScale));
        _previewIsFound = found;
    }

    private void DrawBatches(List<Matrix4x4[]> batches, Material material)
    {
        if (!_dataLoaded || instanceMesh == null || material == null || !SystemInfo.supportsInstancing)
        {
            return;
        }

        for (int i = 0; i < batches.Count; i++)
        {
            Matrix4x4[] batch = batches[i];

            Graphics.DrawMeshInstanced(
                instanceMesh,
                0,
                material,
                batch,
                batch.Length,
                null,
                ShadowCastingMode.Off,
                false,
                gameObject.layer);
        }
    }

    private void PrepareMaterials()
    {
        if (spaceMaterial != null)
        {
            spaceMaterial.enableInstancing = true;
        }

        if (candidateMaterial != null)
        {
            candidateMaterial.enableInstancing = true;
        }

        if (foundMaterial != null)
        {
            foundMaterial.enableInstancing = true;
        }
    }

    private string GetExportPath()
    {
        string directory;

        if (exportToProjectRoot)
        {
            directory = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }
        else
        {
            directory = Application.persistentDataPath;
        }

        Directory.CreateDirectory(directory);

        string safeName = string.IsNullOrWhiteSpace(exportFileName)
            ? "offsets_found.json"
            : exportFileName;

        return Path.Combine(directory, safeName);
    }

    private string BuildSummary()
    {
        string baseSummary =
            "Модель: " + _model.Count +
            " | Пространство: " + _space.Count +
            " | Проверено: " + _testedCandidates +
            " | Найдено: " + _results.Count;

        if (_isSearching)
        {
            return baseSummary + " | Идет поиск";
        }

        if (_testedCandidates == 0)
        {
            return baseSummary;
        }

        return baseSummary + " | Время: " +
               _lastSearchMilliseconds.ToString("F2", CultureInfo.InvariantCulture) + " мс";
    }
}
