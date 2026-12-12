using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gestiona el nombre del jugador en el Menú Principal: modal de bienvenida en primer ingreso
/// y etiqueta superior persistente con acceso rápido para editarlo.
/// </summary>
public class PlayerNameController : MonoBehaviour
{
    [Header("Barra superior")]
    [SerializeField] private TextMeshProUGUI headerNameText;
    [SerializeField] private Button changeNameButton;

    [Header("Modal primer ingreso / editar")]
    [SerializeField] private GameObject nameModalPanel;
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private Button confirmNameButton;
    [SerializeField] private Button skipNameButton;
    [SerializeField] private TextMeshProUGUI validationHintText;

    private void Awake()
    {
        if (changeNameButton != null)
            changeNameButton.onClick.AddListener(OpenNameModal);

        if (confirmNameButton != null)
            confirmNameButton.onClick.AddListener(ConfirmName);

        if (skipNameButton != null)
            skipNameButton.onClick.AddListener(SkipWithDefaultName);

        if (nameInputField != null)
        {
            nameInputField.characterLimit = PlayerProfileService.MaxPlayerNameLength;
            nameInputField.onSubmit.AddListener(_ => ConfirmName());
        }
    }

    private void Start()
    {
        RefreshHeaderLabel();

        if (!PlayerProfileService.HasSavedPlayerName)
        {
            OpenNameModal();
        }
        else if (nameModalPanel != null)
        {
            nameModalPanel.SetActive(false);
        }
    }

    public void OpenNameModal()
    {
        AudioManager.Play(AudioManager.SfxType.Hover, 0.7f);

        if (nameModalPanel != null)
            nameModalPanel.SetActive(true);

        if (validationHintText != null)
            validationHintText.text = string.Empty;

        if (nameInputField != null)
        {
            nameInputField.text = PlayerProfileService.HasSavedPlayerName
                ? PlayerProfileService.GetPlayerName()
                : string.Empty;
            nameInputField.ActivateInputField();
        }
    }

    private void ConfirmName()
    {
        string raw = nameInputField != null ? nameInputField.text : string.Empty;
        string clean = PlayerProfileService.SanitizeName(raw);

        if (string.IsNullOrEmpty(clean))
        {
            if (validationHintText != null)
                validationHintText.text = "Ingresá un nombre (o tocá Omitir).";
            AudioManager.Play(AudioManager.SfxType.Error, 0.65f);
            return;
        }

        AudioManager.Play(AudioManager.SfxType.CardPlay, 0.85f);
        PlayerProfileService.SetPlayerName(clean);
        RefreshHeaderLabel();

        if (nameModalPanel != null)
            nameModalPanel.SetActive(false);
    }

    private void SkipWithDefaultName()
    {
        AudioManager.Play(AudioManager.SfxType.Hover, 0.7f);
        PlayerProfileService.SetPlayerName(PlayerProfileService.DefaultPlayerName);
        RefreshHeaderLabel();

        if (nameModalPanel != null)
            nameModalPanel.SetActive(false);
    }

    private void RefreshHeaderLabel()
    {
        if (headerNameText != null)
            headerNameText.text = $"Comandante: {PlayerProfileService.GetPlayerName()}";
    }
}
