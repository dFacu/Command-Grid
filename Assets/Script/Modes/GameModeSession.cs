using UnityEngine;

/// <summary>
/// Guarda en memoria el modo de juego, dificultad, piso actual y vida de supervivencia entre escenas.
/// </summary>
public static class GameModeSession
{
    public const int SurvivalHealBetweenFloors = 4;

    public static GameModeType CurrentMode { get; private set; } = GameModeType.QuickMatch;
    public static TowerDifficulty CurrentDifficulty { get; private set; } = TowerDifficulty.Facil;
    public static int CurrentFloor { get; private set; } = 1;
    public static int SavedPlayerCommanderHP { get; private set; } = -1;
    public static string CurrentTowerEnemyName { get; set; } = "Comandante Rival";

    /// <summary>Configura una partida rápida estándar con vida completa.</summary>
    public static void StartQuickMatch()
    {
        CurrentMode = GameModeType.QuickMatch;
        CurrentFloor = 1;
        SavedPlayerCommanderHP = -1;
    }

    /// <summary>Inicia o reinicia una corrida de Batalla en la Torre en la dificultad indicada.</summary>
    public static void StartTower(TowerDifficulty difficulty, int floor = 1)
    {
        CurrentMode = GameModeType.Tower;
        CurrentDifficulty = difficulty;
        CurrentFloor = floor < 1 ? 1 : floor;
        if (CurrentFloor == 1)
            SavedPlayerCommanderHP = -1;
    }

    /// <summary>Registra el piso superado, otorga monedas y calcula la vida recuperada para el siguiente piso.</summary>
    public static void CompleteCurrentTowerFloor(int remainingHP, int maxHP, out int nextFloorHP, out int coinsEarned)
    {
        int safeRemaining = Mathf.Max(1, remainingHP);
        int safeMax = Mathf.Max(safeRemaining, maxHP);
        nextFloorHP = Mathf.Clamp(safeRemaining + SurvivalHealBetweenFloors, 1, safeMax);
        SavedPlayerCommanderHP = nextFloorHP;

        coinsEarned = CalculateFloorReward(CurrentDifficulty, CurrentFloor);
        TowerProgressService.RecordFloorCleared(CurrentDifficulty, CurrentFloor);
        TowerProgressService.AddCoins(coinsEarned);
    }

    /// <summary>Avanza al siguiente piso conservando la vida de supervivencia del Comandante.</summary>
    public static void AdvanceFloor()
    {
        CurrentFloor++;
    }

    /// <summary>Calcula las monedas otorgadas al superar un piso según dificultad y si es Jefe.</summary>
    public static int CalculateFloorReward(TowerDifficulty difficulty, int floor)
    {
        int baseCoins;
        int perFloor;

        switch (difficulty)
        {
            case TowerDifficulty.Facil: baseCoins = 15; perFloor = 5; break;
            case TowerDifficulty.Medio: baseCoins = 25; perFloor = 8; break;
            case TowerDifficulty.Dificil: baseCoins = 40; perFloor = 12; break;
            case TowerDifficulty.Hardcore: baseCoins = 60; perFloor = 18; break;
            default: baseCoins = 15; perFloor = 5; break;
        }

        int total = baseCoins + Mathf.Max(1, floor) * perFloor;
        if (floor % 5 == 0)
            total *= 2;

        return total;
    }

    /// <summary>Devuelve el nombre en español de la dificultad activa.</summary>
    public static string GetDifficultyLabel(TowerDifficulty difficulty)
    {
        switch (difficulty)
        {
            case TowerDifficulty.Facil: return "Fácil";
            case TowerDifficulty.Medio: return "Medio";
            case TowerDifficulty.Dificil: return "Difícil";
            case TowerDifficulty.Hardcore: return "Hardcore";
            default: return "Fácil";
        }
    }
}
