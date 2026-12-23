using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Configura al inicio de cada batalla los Comandantes, la vida de supervivencia, el escalado y el mazo rival de la Torre.
/// </summary>
public static class TowerMatchController
{
    /// <summary>Instancia ambos Comandantes y configura el piso actual si el modo activo es Batalla en la Torre.</summary>
    public static void ConfigureMatch(Manager manager, GameObject fallbackPlayerPrefab, GameObject fallbackEnemyPrefab)
    {
        if (manager == null || GridControler.Instance == null)
            return;

        // 1. Configurar Comandante del jugador (con vida de supervivencia si viene de un piso previo).
        CommanderSO playerCmdData = PlayerCollectionService.GetSelectedCommander();
        GameObject playerPrefab = playerCmdData != null && playerCmdData.commanderPrefab != null
            ? playerCmdData.commanderPrefab
            : fallbackPlayerPrefab;

        if (manager.player != null)
            manager.player.activeCommanderData = playerCmdData;

        GridControler.Instance.AddObjectToGrid(playerPrefab, new Vector2Int(0, 0), manager.player);
        Unit playerCmdUnit = manager.player != null ? manager.player.GetCommanderUnit() : null;

        if (playerCmdUnit != null && playerCmdData != null)
        {
            playerCmdUnit.maxHealth = Mathf.Max(1, playerCmdData.baseMaxHealth);
            playerCmdUnit.health = playerCmdUnit.maxHealth;
            if (playerCmdData.startingShield > 0)
                playerCmdUnit.shield += playerCmdData.startingShield;

            ApplyHudPortrait(manager.playerAvatarImage, "Canvas/Panel/UI_Player/Image", playerCmdData.GetDisplayPortrait());
        }

        if (GameModeSession.CurrentMode == GameModeType.Tower &&
            GameModeSession.CurrentFloor > 1 &&
            GameModeSession.SavedPlayerCommanderHP > 0 &&
            playerCmdUnit != null)
        {
            playerCmdUnit.health = Mathf.Clamp(GameModeSession.SavedPlayerCommanderHP, 1, playerCmdUnit.maxHealth);
        }

        // 2. Posición inicial del Comandante rival.
        Vector2Int enemySpawn = new Vector2Int(
            Mathf.Min(4, GridControler.Instance.width - 1),
            Mathf.Min(4, GridControler.Instance.height - 1)
        );

        // Modo Partida Rápida estándar.
        if (GameModeSession.CurrentMode != GameModeType.Tower || SelectedDeckSession.IsTutorialMode)
        {
            GridControler.Instance.AddObjectToGrid(fallbackEnemyPrefab, enemySpawn, manager.enemy);
            if (manager.iAEnemy != null && manager.iAEnemy.deckManager != null)
                manager.iAEnemy.InitPlayer(manager.iAEnemy.deckManager.allCards, 4);
            return;
        }

        // 3. Modo Batalla en la Torre: elegir Comandante rival del piso, escalar dificultad y cargar su mazo.
        int floor = Mathf.Max(1, GameModeSession.CurrentFloor);
        TowerDifficulty diff = GameModeSession.CurrentDifficulty;
        bool isBossFloor = (floor % 5) == 0;

        CommanderSO rivalCmdData = PickTowerCommanderForFloor(floor, isBossFloor);
        GameObject enemyPrefab = rivalCmdData != null && rivalCmdData.commanderPrefab != null
            ? rivalCmdData.commanderPrefab
            : fallbackEnemyPrefab;

        if (manager.enemy != null)
        {
            manager.enemy.activeCommanderData = rivalCmdData;
            manager.enemy.ownerName = rivalCmdData != null ? rivalCmdData.commanderName : "Señor de la Torre";
        }

        GridControler.Instance.AddObjectToGrid(enemyPrefab, enemySpawn, manager.enemy);
        Unit enemyCmdUnit = manager.enemy != null ? manager.enemy.GetCommanderUnit() : null;

        int baseHp = rivalCmdData != null ? rivalCmdData.baseMaxHealth : 15;
        int baseShield = rivalCmdData != null ? rivalCmdData.startingShield : 0;
        ApplyTowerDifficultyScaling(enemyCmdUnit, diff, floor, isBossFloor, baseHp, baseShield, out int aiStartCards);

        string shortRivalName = rivalCmdData != null ? rivalCmdData.commanderName.Split(',')[0].Trim() : "Guardián";
        GameModeSession.CurrentTowerEnemyName = rivalCmdData != null ? rivalCmdData.commanderName : shortRivalName;

        string hudTitle = isBossFloor ? $"JEFE P{floor} · {shortRivalName}" : $"Piso {floor} · {shortRivalName}";
        ApplyHudLabel(manager.enemyNameHudText, "Canvas/Panel-2/Panel-name/Text (TMP)", hudTitle);
        if (rivalCmdData != null)
            ApplyHudPortrait(manager.enemyAvatarImage, "Canvas/Panel-2/UI_Player/Image", rivalCmdData.GetDisplayPortrait());

        // Construir mazo temático para este Comandante rival.
        if (manager.iAEnemy != null)
        {
            List<CardSO> rivalDeck = BuildRivalDeck(rivalCmdData, manager.iAEnemy);
            manager.iAEnemy.InitPlayer(rivalDeck, aiStartCards);
        }

        string diffName = GameModeSession.GetDifficultyLabel(diff);
        string bossTag = isBossFloor ? " [PISO DE JEFE]" : string.Empty;
        BattleLogUI.Log($"=== TORRE PISO {floor} ({diffName}){bossTag}: {GameModeSession.CurrentTowerEnemyName} ===", BattleLogUI.LogCategory.System);
    }

    /// <summary>Selecciona el Comandante rival correspondiente al piso actual (Jefe cada 5 pisos, rotación en el resto).</summary>
    private static CommanderSO PickTowerCommanderForFloor(int floor, bool isBoss)
    {
        CommanderSO[] all = Resources.LoadAll<CommanderSO>("Commanders");
        if (all == null || all.Length == 0)
            return null;

        System.Array.Sort(all, (a, b) => string.CompareOrdinal(a != null ? a.commanderId : "", b != null ? b.commanderId : ""));

        CommanderSO boss = null;
        var normals = new List<CommanderSO>();

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            if (all[i].affinityElement == Element.All)
                boss = all[i];
            else
                normals.Add(all[i]);
        }

        if (isBoss && boss != null)
            return boss;

        if (normals.Count > 0)
            return normals[(floor - 1) % normals.Count];

        return all[(floor - 1) % all.Length];
    }

    /// <summary>Aplica el escalado de vida, escudo y mano inicial a la IA según piso y dificultad.</summary>
    private static void ApplyTowerDifficultyScaling(
        Unit enemyCmd,
        TowerDifficulty diff,
        int floor,
        bool isBoss,
        int baseHp,
        int baseShield,
        out int aiStartingCards)
    {
        int extraFloor = Mathf.Max(0, floor - 1);
        int scaledHp = baseHp;
        int scaledShield = baseShield;
        aiStartingCards = 4;

        switch (diff)
        {
            case TowerDifficulty.Facil:
                scaledHp = Mathf.Max(10, baseHp - 3) + (extraFloor / 2);
                break;
            case TowerDifficulty.Medio:
                scaledHp = baseHp + extraFloor * 2;
                break;
            case TowerDifficulty.Dificil:
                scaledHp = baseHp + 3 + extraFloor * 3;
                scaledShield += 2;
                aiStartingCards = 5;
                break;
            case TowerDifficulty.Hardcore:
                scaledHp = baseHp + 6 + extraFloor * 4;
                scaledShield += 4;
                aiStartingCards = 5;
                break;
        }

        if (isBoss)
        {
            scaledHp += 5;
            scaledShield += 3;
        }

        if (enemyCmd != null)
        {
            enemyCmd.maxHealth = scaledHp;
            enemyCmd.health = scaledHp;
            enemyCmd.shield = scaledShield;
        }
    }

    /// <summary>Arma un mazo válido de 24-26 cartas basado en el mazo insignia del Comandante rival.</summary>
    private static List<CardSO> BuildRivalDeck(CommanderSO rivalCmd, IAEnemy ai)
    {
        DeckPresetSO primary = rivalCmd != null ? rivalCmd.signatureDeck : null;
        DeckPresetSO support = Resources.Load<DeckPresetSO>("Decks/Mazo_Orquestador_Todos");

        if (primary != null && support != null && primary != support)
            return DeckRules.CombineDecks(primary, support);

        if (primary != null && primary.cards != null && primary.cards.Count > 0)
            return new List<CardSO>(primary.cards);

        return ai != null && ai.deckManager != null ? ai.deckManager.allCards : new List<CardSO>();
    }

    /// <summary>Actualiza el texto del HUD usando la referencia del Inspector o la ruta de respaldo.</summary>
    private static void ApplyHudLabel(TMP_Text targetText, string fallbackPath, string value)
    {
        if (targetText == null && !string.IsNullOrEmpty(fallbackPath))
        {
            GameObject obj = GameObject.Find(fallbackPath);
            if (obj != null) targetText = obj.GetComponent<TMP_Text>();
        }
        if (targetText != null)
            targetText.text = value;
    }

    /// <summary>Actualiza el avatar del Comandante usando la referencia del Inspector o el hijo Image de UI_Player.</summary>
    private static void ApplyHudPortrait(Image targetImage, string fallbackPath, Sprite sprite)
    {
        if (sprite == null) return;
        if (targetImage == null && !string.IsNullOrEmpty(fallbackPath))
        {
            GameObject obj = GameObject.Find(fallbackPath);
            if (obj != null) targetImage = obj.GetComponent<Image>();
        }
        if (targetImage != null)
        {
            targetImage.sprite = sprite;
            targetImage.preserveAspect = true;
        }
    }
}
