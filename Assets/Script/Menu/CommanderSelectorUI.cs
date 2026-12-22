using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Permite elegir el Comandante activo en el Menú Principal y muestra su aura pasiva.
/// </summary>
public class CommanderSelectorUI : MonoBehaviour
{
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TextMeshProUGUI commanderNameText;
    [SerializeField] private TextMeshProUGUI commanderDescText;

    private CommanderSO[] commanders;
    private int currentIndex;

    private void Awake()
    {
        commanders = Resources.LoadAll<CommanderSO>("Commanders");

        if (prevButton != null)
            prevButton.onClick.AddListener(SelectPrevious);

        if (nextButton != null)
            nextButton.onClick.AddListener(SelectNext);
    }

    private void Start()
    {
        if (commanders == null || commanders.Length == 0)
            return;

        CommanderSO saved = PlayerCollectionService.GetSelectedCommander();
        currentIndex = 0;
        if (saved != null)
        {
            for (int i = 0; i < commanders.Length; i++)
            {
                if (commanders[i] == saved)
                {
                    currentIndex = i;
                    break;
                }
            }
        }

        RefreshView();
    }

    public void SelectPrevious()
    {
        if (commanders == null || commanders.Length == 0) return;
        currentIndex = (currentIndex - 1 + commanders.Length) % commanders.Length;
        SaveAndRefresh();
    }

    public void SelectNext()
    {
        if (commanders == null || commanders.Length == 0) return;
        currentIndex = (currentIndex + 1) % commanders.Length;
        SaveAndRefresh();
    }

    private void SaveAndRefresh()
    {
        AudioManager.Play(AudioManager.SfxType.Hover, 0.7f);
        if (commanders[currentIndex] != null)
            PlayerCollectionService.SetSelectedCommander(commanders[currentIndex].commanderId);

        RefreshView();
    }

    private void RefreshView()
    {
        if (commanders == null || commanders.Length == 0) return;
        CommanderSO cmd = commanders[currentIndex];
        if (cmd == null) return;

        if (commanderNameText != null)
            commanderNameText.text = $"Comandante: {cmd.commanderName}";

        if (commanderDescText != null)
            commanderDescText.text = cmd.description;
    }
}
