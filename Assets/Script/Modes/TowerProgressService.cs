using UnityEngine;

/// <summary>
/// Gestiona el progreso guardado del jugador en la Torre y sus monedas de recompensa.
/// </summary>
public static class TowerProgressService
{
    private const string BestFloorPrefix = "CG_TowerBestFloor_";
    private const string CoinsKey = "CG_PlayerCoins";

    /// <summary>Devuelve el piso más alto alcanzado en la dificultad indicada.</summary>
    public static int GetBestFloor(TowerDifficulty difficulty)
    {
        return PlayerPrefs.GetInt(BestFloorPrefix + difficulty, 0);
    }

    /// <summary>Registra un piso completado y actualiza el récord si corresponde.</summary>
    public static void RecordFloorCleared(TowerDifficulty difficulty, int floor)
    {
        int best = GetBestFloor(difficulty);
        if (floor > best)
        {
            PlayerPrefs.SetInt(BestFloorPrefix + difficulty, floor);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Devuelve la cantidad actual de monedas del jugador.</summary>
    public static int GetCoins()
    {
        return PlayerPrefs.GetInt(CoinsKey, 0);
    }

    /// <summary>Suma monedas al jugador y guarda el progreso.</summary>
    public static void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        PlayerPrefs.SetInt(CoinsKey, GetCoins() + amount);
        PlayerPrefs.Save();
    }
}
