using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Permite elegir el Comandante en el Creador de Mazos mostrando su retrato, estadísticas y habilidad exclusiva.
/// </summary>
public class CommanderSelectorUI : MonoBehaviour
{
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Image commanderPortraitImage;
    [SerializeField] private TextMeshProUGUI commanderNameText;
    [SerializeField] private TextMeshProUGUI commanderDescText;

    private CommanderSO[] commanders;
    private int currentIndex;

    private void Awake()
    {
        commanders = Resources.LoadAll<CommanderSO>("Commanders");
        System.Array.Sort(commanders, (a, b) => string.CompareOrdinal(a != null ? a.commanderId : "", b != null ? b.commanderId : ""));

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

    /// <summary>Selecciona el Comandante anterior de la lista.</summary>
    public void SelectPrevious()
    {
        if (commanders == null || commanders.Length == 0) return;
        currentIndex = (currentIndex - 1 + commanders.Length) % commanders.Length;
        SaveAndRefresh();
    }

    /// <summary>Selecciona el siguiente Comandante de la lista.</summary>
    public void SelectNext()
    {
        if (commanders == null || commanders.Length == 0) return;
        currentIndex = (currentIndex + 1) % commanders.Length;
        SaveAndRefresh();
    }

    /// <summary>Guarda el Comandante elegido en el perfil del jugador y refresca la vista.</summary>
    private void SaveAndRefresh()
    {
        AudioManager.Play(AudioManager.SfxType.Hover, 0.7f);
        if (commanders[currentIndex] != null)
            PlayerCollectionService.SetSelectedCommander(commanders[currentIndex].commanderId);

        RefreshView();
    }

    /// <summary>Actualiza el retrato, nombre, vida base y descripción de habilidad del Comandante visible.</summary>
    private void RefreshView()
    {
        if (commanders == null || commanders.Length == 0) return;
        CommanderSO cmd = commanders[currentIndex];
        if (cmd == null) return;

        if (commanderPortraitImage != null)
        {
            Sprite sp = cmd.GetDisplayPortrait();
            commanderPortraitImage.sprite = sp;
            commanderPortraitImage.preserveAspect = true;
            commanderPortraitImage.color = sp != null ? Color.white : new Color(1f, 1f, 1f, 0.15f);
        }

        if (commanderNameText != null)
        {
            string shieldTag = cmd.startingShield > 0 ? $" · +{cmd.startingShield} Escudo" : string.Empty;
            commanderNameText.text = $"{cmd.commanderName}  ({cmd.baseMaxHealth} HP{shieldTag})";
        }

        if (commanderDescText != null)
            commanderDescText.text = cmd.description;
    }
}
