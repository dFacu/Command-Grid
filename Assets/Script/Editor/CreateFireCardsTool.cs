using UnityEditor;
using UnityEngine;

/// <summary>
/// Herramienta de Editor para generar o actualizar las 10 cartas del elemento Fuego.
/// </summary>
public static class CreateFireCardsTool
{
    /// <summary>Crea los 10 assets CardSO de Fuego en Assets/Resources/Cards/Fuego.</summary>
    [MenuItem("Tools/Command Grid/Crear Cartas de Fuego")]
    public static void CreateAll()
    {
        const string folder = "Assets/Resources/Cards/Fuego";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Resources/Cards", "Fuego");

        CreateCard(folder, "Chispa de Furia", CardType.Ability, EffectType.Buff, 1, 2, 1, 2,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Común",
            "El próximo ataque de la unidad este turno hace +2 de daño y aplica Quemadura (1 daño por turno, 2 turnos).");

        CreateCard(folder, "Ascua Veloz", CardType.Ability, EffectType.Damage, 1, 2, 3, 0,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Común",
            "Hace 2 de daño a un objetivo. Si el objetivo ya está Quemado, hace 3 de daño.");

        CreateCard(folder, "Llamarada", CardType.Ability, EffectType.Damage, 2, 3, 2, 2,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Común",
            "Hace 3 de daño a un objetivo y aplica Quemadura (1 daño por turno, 2 turnos).");

        CreateCard(folder, "Pira Ardiente", CardType.Tactic, EffectType.Terrain, 3, 2, 4, 2,
            AreaShape.Square, 1, ZoneEffectType.None, ZoneEffectType.DamageOnMove, "Rara",
            "Crea una zona de fuego 2x2 por 2 turnos. Cualquier unidad rival que entre o empiece su turno ahí recibe 2 de daño.");

        CreateCard(folder, "Mina Ígnea", CardType.Tactic, EffectType.Trap, 3, 3, 4, 0,
            AreaShape.Cross, 1, ZoneEffectType.None, ZoneEffectType.None, "Rara",
            "Oculta en una casilla vacía. Cuando un rival la pisa, explota haciendo 3 de daño a esa casilla y 1 de daño a las 4 adyacentes (cruz).");

        CreateCard(folder, "Aliento de Dragón", CardType.Ability, EffectType.DamageArea, 3, 3, 3, 0,
            AreaShape.Line3, 1, ZoneEffectType.None, ZoneEffectType.None, "Rara",
            "Línea de 3x1 desde la unidad. Hace 3 de daño a todas las unidades en el área.");

        CreateCard(folder, "Avivar el Fuego", CardType.Ability, EffectType.Damage, 4, 4, 4, 0,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Épica",
            "Detona las Quemaduras de un enemigo: recibe 4 de daño inmediato (más 1 por cada turno de quemadura que le quedaba).");

        CreateCard(folder, "Muro de Llamas", CardType.Tactic, EffectType.Terrain, 5, 4, 3, 2,
            AreaShape.Line3, 1, ZoneEffectType.None, ZoneEffectType.DamageOnMove, "Épica",
            "Crea una barrera de fuego en 3 casillas contiguas. No bloquea el paso, pero atravesarla o quedarse ahí cuesta 4 de daño y aplica Quemadura.");

        CreateCard(folder, "Bola de Fuego", CardType.Ability, EffectType.DamageArea, 6, 5, 5, 0,
            AreaShape.Square, 1, ZoneEffectType.None, ZoneEffectType.None, "Épica",
            "Área de 3x3. Hace 5 de daño en la casilla central y 3 de daño en las 8 casillas alrededor.");

        CreateCard(folder, "Meteoro", CardType.Ability, EffectType.DamageArea, 8, 9, 99, 2,
            AreaShape.Square, 1, ZoneEffectType.None, ZoneEffectType.DamageOnMove, "Legendaria",
            "Área de 3x3 en cualquier parte del tablero. Hace 9 de daño en el centro, 5 de daño en el resto, destruye muros/trampas ahí y deja la zona en llamas por 2 turnos.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("10 cartas de Fuego creadas en " + folder);
    }

    private static void CreateCard(
        string folder, string cardName, CardType type, EffectType effectType,
        int cost, int value, int distance, int duration,
        AreaShape areaShape, int areaSize,
        ZoneEffectType favoredEffect, ZoneEffectType otherEffect,
        string rarity, string description)
    {
        string path = $"{folder}/{cardName}.asset";
        CardSO card = AssetDatabase.LoadAssetAtPath<CardSO>(path);
        if (card == null)
        {
            card = ScriptableObject.CreateInstance<CardSO>();
            AssetDatabase.CreateAsset(card, path);
        }

        card.cardName = cardName;
        card.type = type;
        card.effectType = effectType;
        card.elements = Element.Fire;
        card.cost = cost;
        card.value = value;
        card.distance = distance;
        card.duration = duration;
        card.areaShape = areaShape;
        card.areaSize = areaSize;
        card.effectForFavoredElement = favoredEffect;
        card.favoredElement = Element.Fire;
        card.effectForOtherElements = otherEffect;
        card.excludedElement = Element.Fire;
        card.rarity = rarity;
        card.description = description;

        EditorUtility.SetDirty(card);
    }
}
