using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Связывает UI канваса с визуализатором поиска смещений и обновляет состояние элементов.
/// </summary>
public sealed class MatrixOffsetSearchCanvasController : MonoBehaviour
{
    [Header("Источник")]
    [SerializeField] private MatrixOffsetSearchVisualizer visualizer;

    [Header("Кнопки")]
    [SerializeField] private Button fastSearchButton;
    [SerializeField] private Button animatedSearchButton;
    [SerializeField] private Button stopButton;
    [SerializeField] private Button previousResultButton;
    [SerializeField] private Button nextResultButton;
    [SerializeField] private Button exportButton;

    [Header("Текстовые Поля")]
    [SerializeField] private Text summaryText;
    [SerializeField] private Text statusText;

    private bool _listenersBound;

    private void OnEnable()
    {
        BindListeners();
        RefreshUiState();
    }

    private void OnDisable()
    {
        UnbindListeners();
    }

    private void Update()
    {
        RefreshUiState();
    }

    private void BindListeners()
    {
        if (_listenersBound)
        {
            return;
        }

        fastSearchButton.onClick.AddListener(OnFastSearchClicked);
        animatedSearchButton.onClick.AddListener(OnAnimatedSearchClicked);
        stopButton.onClick.AddListener(OnStopClicked);
        previousResultButton.onClick.AddListener(OnPreviousClicked);
        nextResultButton.onClick.AddListener(OnNextClicked);
        exportButton.onClick.AddListener(OnExportClicked);

        _listenersBound = true;
    }

    private void UnbindListeners()
    {
        if (!_listenersBound)
        {
            return;
        }

        fastSearchButton.onClick.RemoveListener(OnFastSearchClicked);
        animatedSearchButton.onClick.RemoveListener(OnAnimatedSearchClicked);
        stopButton.onClick.RemoveListener(OnStopClicked);
        previousResultButton.onClick.RemoveListener(OnPreviousClicked);
        nextResultButton.onClick.RemoveListener(OnNextClicked);
        exportButton.onClick.RemoveListener(OnExportClicked);

        _listenersBound = false;
    }

    private void OnFastSearchClicked()
    {
        visualizer.LoadAndSearchFast();
    }

    private void OnAnimatedSearchClicked()
    {
        visualizer.LoadAndSearchAnimated();
    }

    private void OnStopClicked()
    {
        visualizer.StopActiveSearch();
    }

    private void OnPreviousClicked()
    {
        visualizer.ShowPreviousResult();
    }

    private void OnNextClicked()
    {
        visualizer.ShowNextResult();
    }

    private void OnExportClicked()
    {
        visualizer.ExportResults();
    }

    private void RefreshUiState()
    {
        summaryText.text = visualizer.Summary;
        statusText.text = "Статус: " + visualizer.Status;

        SetButtonState(visualizer.IsSearching, visualizer.FoundOffsetCount > 0);
    }

    private void SetButtonState(bool isSearching, bool hasResults)
    {
        stopButton.interactable = isSearching;
        previousResultButton.interactable = hasResults;
        nextResultButton.interactable = hasResults;
        exportButton.interactable = hasResults;
    }
}
