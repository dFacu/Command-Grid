using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra las últimas acciones de la partida dentro de un ScrollView configurable en la escena.
/// </summary>
public class BattleLogUI : MonoBehaviour
{
    public enum LogCategory
    {
        System,
        Player,
        Enemy
    }

    public static BattleLogUI Instance { get; private set; }

    [Header("Referencias de UI")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Transform content;
    [SerializeField] private TextMeshProUGUI entryPrefab;

    [Header("Configuración")]
    [SerializeField] private int maxEntries = 8;
    [SerializeField] private Color systemColor = new Color(0.94f, 0.84f, 0.56f, 1f);
    [SerializeField] private Color playerColor = new Color(0.55f, 0.90f, 0.62f, 1f);
    [SerializeField] private Color enemyColor = new Color(0.95f, 0.50f, 0.52f, 1f);

    private readonly Queue<GameObject> activeEntries = new Queue<GameObject>();

    private void Awake()
    {
        Instance = this;
        ClearExistingContent();
    }

    public static void Log(string message, LogCategory category = LogCategory.System)
    {
        if (Instance == null || string.IsNullOrWhiteSpace(message))
            return;

        Instance.AddEntry(message, category);
    }

    public void AddEntry(string message, LogCategory category = LogCategory.System)
    {
        if (content == null || entryPrefab == null)
            return;

        while (activeEntries.Count >= Mathf.Max(1, maxEntries))
        {
            GameObject oldest = activeEntries.Dequeue();
            if (oldest != null)
                Destroy(oldest);
        }

        TextMeshProUGUI entry = Instantiate(entryPrefab, content);
        entry.gameObject.SetActive(true);
        entry.text = message;
        entry.color = GetColorForCategory(category);

        activeEntries.Enqueue(entry.gameObject);

        if (gameObject.activeInHierarchy)
        {
            StopAllCoroutines();
            StartCoroutine(ScrollToBottomNextFrame());
        }
    }

    private Color GetColorForCategory(LogCategory category)
    {
        switch (category)
        {
            case LogCategory.Player:
                return playerColor;
            case LogCategory.Enemy:
                return enemyColor;
            default:
                return systemColor;
        }
    }

    private void ClearExistingContent()
    {
        if (content == null)
            return;

        for (int i = content.childCount - 1; i >= 0; i--)
        {
            Destroy(content.GetChild(i).gameObject);
        }

        activeEntries.Clear();
    }

    private IEnumerator ScrollToBottomNextFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 0f;
        }
    }
}
