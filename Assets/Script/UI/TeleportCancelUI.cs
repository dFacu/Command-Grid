using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra el botón "Cancelar Teletransporte" durante el paso 2 de Teletransporte (útil especialmente en celular).
/// </summary>
public class TeleportCancelUI : MonoBehaviour
{
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button cancelButton;

    private void Awake()
    {
        if (cancelButton != null)
            cancelButton.onClick.AddListener(CardMovement.CancelActiveTeleport);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void Update()
    {
        if (panelRoot == null)
            return;

        bool shouldShow = CardMovement.IsTeleportSelectingDestination;
        if (panelRoot.activeSelf != shouldShow)
            panelRoot.SetActive(shouldShow);
    }
}
