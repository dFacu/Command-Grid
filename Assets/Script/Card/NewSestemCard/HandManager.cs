using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class HandManager : MonoBehaviour
{
    public DeckManager deckManager;
    public GameObject cardPrefab; // Prefab de carta asignado en el Inspector.
    public Transform handTransform; // Raíz donde se posicionan las cartas de la mano.
    public float fanSpread = 7.5f;

    public float cardSpacing = 100f;
    public float verticalSpacing = 100f;
    public int maxHandSize;
    public List<GameObject> cardsInHand = new List<GameObject>(); // Lista de objetos de carta actualmente en la mano.

    void Start()
    {

    }

    public void BattleSetup(int setMaxHandSize)
    {
        maxHandSize = setMaxHandSize;
    }

    public void AddCardToHand(CardSO cardData)
    {

        // Instanciar la carta en la mano.
        GameObject newCard = Instantiate(cardPrefab, handTransform.position, Quaternion.identity, handTransform);
        cardsInHand.Add(newCard);

        // Cargar los datos (CardSO) en la carta instanciada.
        newCard.GetComponent<CardUI>().LoadCard(cardData);


        UpdateHandVisuals();
    }

    void Update()
    {
        //UpdateHandVisuals();
    }

    public void UpdateHandVisuals()
    {
        int cardCount = cardsInHand.Count;

        if (cardCount == 1)
        {
            cardsInHand[0].transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            cardsInHand[0].transform.localPosition = new Vector3(0f, 0f, 0f);
            return;
        }

        for (int i = 0; i < cardCount; i++)
        {
            float rotationAngle = (fanSpread * (i - (cardCount - 1) / 2f));
            cardsInHand[i].transform.localRotation = Quaternion.Euler(0f, 0f, rotationAngle);

            float horizontalOffset = (cardSpacing * (i - (cardCount - 1) / 2f));

            float normalizedPosition = (2f * i / (cardCount - 1) - 1f); // Normaliza la posición de la carta entre -1 y 1.
            float verticalOffset = verticalSpacing * (1 - normalizedPosition * normalizedPosition);

            // Asignar la posición local de la carta en el abanico.
            cardsInHand[i].transform.localPosition = new Vector3(horizontalOffset, verticalOffset, 0f);
        }
    }
}
