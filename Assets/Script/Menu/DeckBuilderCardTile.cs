using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mini-carta visual para el Creador de Mazos (muestra arte, nombre, costo y copias).
/// </summary>
public class DeckBuilderCardTile : MonoBehaviour
{
    [SerializeField] private Image artImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private TextMeshProUGUI badgeText;
    [SerializeField] private Button button;

    public void Bind(CardSO card, string badge, Action onClick)
    {
        if (card == null) return;

        if (artImage != null)
        {
            artImage.sprite = card.image;
            artImage.color = card.image != null ? Color.white : new Color(0.2f, 0.2f, 0.25f, 1f);
        }

        if (nameText != null)
            nameText.text = card.cardName;

        if (costText != null)
            costText.text = card.cost.ToString();

        if (badgeText != null)
            badgeText.text = badge;

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}
