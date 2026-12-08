# Registro de Mejoras y Correcciones — Command Grid

Este documento resume todas las correcciones y mejoras aplicadas sobre los scripts de `Assets/Script` para estabilizar el proyecto, corregir bugs detectados y cerrar el flujo completo de partida.

> **Nota de compatibilidad:** Se preservaron los GUIDs y los nombres de campos serializados utilizados en `Assets/Scenes/SampleScene.unity` y en los prefabs de `Assets/Prefabs/` para no romper referencias en el Inspector.

---

## 1. Compilación, Builds y Advertencias Limpiadas

- **Eliminación de imports de Editor en código de runtime:**
  - `Assets/Script/GridControler.cs`: se eliminó `using static UnityEditor.PlayerSettings;`, `using NUnit.Framework;` y `using UnityEngine.UIElements;`.
  - `Assets/Script/Card/NewSestemCard/DrawPileManager.cs`: se eliminó `using UnityEditor.Playables;` y el campo sin uso `currentIndex`.
  - `Assets/Script/PlayerResources.cs`, `Assets/Script/Card/CardUI.cs`, `Assets/Script/Card/CardExecutor.cs`, `Assets/Script/Unit.cs`, `Assets/Script/IAEnemy.cs`, `Assets/Script/TileClick.cs`: se limpiaron directivas `using` innecesarias o duplicadas (`NUnit.Framework`, `Unity.VisualScripting`, `UnityEditor`, etc.).
- **APIs actualizadas a Unity 6 (`6000.4.5f1`):**
  - Se reemplazaron las llamadas obsoletas `FindObjectOfType<T>()`, `FindFirstObjectByType<T>()`, `FindObjectsByType<T>(FindObjectsSortMode.None)` y `GetInstanceID()` por `FindAnyObjectByType<T>()`, `FindObjectsByType<T>()` y referencias directas de `Unit`.
- **Codificación unificada a UTF-8:**
  - Los scripts con codificación Windows-1252 (`TurnManager.cs`, `Unit.cs`, `Commander.cs`, `CardSO.cs`, `EffectZone.cs`, `AIAnalyzer.cs`, `AIDeckManager.cs`, `BoardManager.cs`) se guardaron como UTF-8 sin BOM.
- **Resultado de compilación:** `Assembly-CSharp.csproj` compila con **0 errores y 0 advertencias**.

---

## 2. Tablero, Ocupación de Casillas, Movimiento y Áreas

- **Fuente única de verdad del tablero (`GridControler.cs` + `BoardManager.cs`):**
  - `GridControler.cs` ahora es la fuente única para validar coordenadas (`IsValidCell`), obtener casillas (`GetTile`), mover unidades (`MoveUnitOnGrid`) y liberar casillas al morir (`ClearCellIfUnit`).
  - El valor por defecto de `height` en `GridControler` pasó de `4` a `5` (coincidiendo con `SampleScene.unity`) y `Manager.cs` valida límites antes de instanciar a ambos Comandantes.
  - `BoardManager.cs` se conservó como puente hacia `GridControler.Instance` (sin diccionario `occupied` duplicado ni desincronizado) para mantener intacta la referencia existente en `SampleScene.unity`.
- **Ocupación lógica en lugar de física (`TileClick.cs` + `Unit.cs`):**
  - Se eliminó la mutación de `occupied` por `OnTriggerEnter` / `OnTriggerExit` en `TileClick.cs` (que dejaba casillas bloqueadas cuando una unidad moría con `Destroy()`, ya que Unity no dispara `OnTriggerExit` al destruir un collider).
  - `Unit.MoveTo`, `Unit.ForcedMoveTo`, `CardExecutor.TeleportUnit` y `Unit.HandleDeath` / `OnDestroy` ahora actualizan `SetUnit` y `ClearUnit` de forma determinista.
  - `Unit.MoveTo` y `Unit.ForcedMoveTo` verifican que la casilla destino sea válida y esté libre, y disparan explícitamente trampas (`TileClick.TriggerTrap`) al entrar en la casilla.
- **Cálculo unificado de áreas y distancias (`GridControler.cs`, `CardExecutor.cs`, `AIAnalyzer.cs`):**
  - Se agregó `GridControler.IsWithinArea(center, target, shape, size)` y se corrigió `GridControler.GetAreaTiles` para soportar `Single`, `Cross`, `Square` y `Circle` de forma idéntica a `CardExecutor.DamageArea`. Así la IA y la ejecución de cartas evalúan exactamente las mismas casillas.
  - Se reemplazó `Vector3.Distance` (que incluía el desplazamiento vertical `y = 0.5f` entre unidades y tiles en `y = 0f`) por `Vector2.Distance` sobre coordenadas lógicas de grilla (`currentCell` y `cellCoords`), evitando que cartas de alcance `1` fallen al apuntar a una casilla adyacente.
- **Resaltado seguro de casillas (`GridCellHighlighter.cs`):**
  - Se migró de `meshRenderer.material.color` (que creaba instancias de material por casilla) a `MaterialPropertyBlock`, usando `EffectZone.GetMovementRange` para que el verde/rojo coincida siempre con el movimiento real permitido por las zonas.

---

## 3. Turnos, Timer, Singletons y Condición de Fin de Partida

- **Corrección del singleton `PlayerResources.Instance`:**
  - En `PlayerResources.cs`, `Awake()` ahora solo asigna `Instance` para el jugador (`ownerType == Owner.Player`), evitando que el `PlayerResources` enemigo lo sobrescriba.
  - `TileClick.cs` y `UnitSelector.cs` ahora referencian explícitamente `Manager.Instance.player` y verifican que sea el turno del jugador y que la partida no haya terminado.
  - `PlayerResources.SelectUnit` valida `unit.owner != this` correctamente.
- **Flujo de turnos y timer (`TurnManager.cs`):**
  - El temporizador (`turnTimer`) ahora solo descuenta tiempo durante `TurnState.PlayerTurn`. Durante el turno de la IA muestra `"IA"` y evita cortar `IAEnemy.PlayTurnRoutine()` a mitad de ejecución.
  - `EndPlayerTurn()` y `EndEnemyTurn()` validan el estado actual del turno para ignorar dobles clics o transiciones inválidas.
  - `ReducePetrificationForOwner` limpia referencias `null` antes de iterar para evitar errores cuando muere una unidad.
- **Condición de Victoria / Derrota (`TurnManager.cs`, `Unit.cs`, `PlayerData.cs`, `IAEnemy.cs`):**
  - Al morir una unidad de tipo `Commander`, `Unit.HandleDeath()` notifica a `TurnManager.Instance.NotifyCommanderDefeated(owner)`.
  - `TurnManager` marca `IsGameOver = true`, detiene las corutinas de la IA, oculta el botón de fin de turno y muestra `"¡Victoria!"` o `"Derrota..."` en el texto de turno.
  - `PlayerData.cs` e `IAEnemy.cs` consultan `GetCommanderUnit()` con chequeos de `null` para evitar errores cuando un Comandante es destruido.

---

## 4. IA, Pasivas y Sistema de Cartas

- **Consistencia en `IAEnemy.cs`:**
  - Se eliminó código inalcanzable en `PlayCardRoutine` (bloque muerto tras un `break;` en `EffectType.Damage`).
  - Se unificó el maná de la IA para leer `Manager.Instance.enemy.currentPoints` en vez de mezclar un cálculo paralelo con `maxMana = 3`.
  - Se agregó `EffectZone.RegisterNexusCardUse(sourceUnit, card)` cuando la IA juega una carta con éxito.
  - `MoveUnitsRoutine` itera sobre la grilla lógica (`GridControler.Instance.GetTile`) y sobre una copia de la lista de unidades.
- **Reinicio de pasivas por turno (`Unit.cs` + `PlayerResources.cs`):**
  - `Unit.ResetTurnPassives()` reinicia al comenzar cada turno `heraldoPassiveUsed`, `convergenceUsed`, `resonanceAvailable` y `firstResonanceElement`.
  - `Unit.Awake()` inicializa `health = maxHealth` desde el instante en que la unidad se instancia.
- **Ciclo completo de robo, descarte y bloqueo de cartas:**
  - `DrawPileManager.cs`: se implementó `RefillDeckFromDiscard()` conectado a `DiscardManager.PullAllFromDiscard()` para reciclar y barajar el descarte cuando el mazo se queda sin cartas.
  - `TurnManager.StartPlayerTurn()`: a partir del turno 2 roba automáticamente 1 carta para el jugador (configurable en el Inspector mediante `drawCardOnPlayerTurnStart`).
  - `CardMovement.cs`:
    - Bloquea hover, drag y juego de cartas fuera de `PlayerTurn` o cuando `IsGameOver` es `true`.
    - Corrige la falta de `TransitionToState0()` cuando no hay maná suficiente al soltar la carta.
    - Envía cada carta jugada al `DiscardManager` (`AddToDiscard`) antes de destruir su objeto de UI.
    - Permite cancelar la selección de destino de `Teleport` con clic derecho o `Escape`.
  - `DragUIObject.cs`: bloquea el arrastre fuera de `PlayerTurn` y evalúa el coste con descuentos aplicados (`GetCardCost`).
  - `CardUI.cs`: corrige el panel de curación (`healPanel` / `valueH` / `valueHText`) para cartas de tipo `EffectType.Heal`.
  - `DeckManager.cs`: mueve `BattleSetup()` de `Update()` a `Start()`.
- **Protección contra nulos en `SpriteDirection.cs` y `DiscardManager.cs`:**
  - Se agregaron chequeos `!= null` para `spriteRenderer`, `spriteRenderer2` y `discardCount`.

---

## 5. Limpieza de Scripts Obsoletos

- Se eliminaron los scripts sin uso ni referencias en escenas o prefabs:
  - `Assets/Script/New Folder/CardInHand.cs`
  - `Assets/Script/New Folder/GridGenerator.cs`
  - También se retiraron sus entradas del archivo generado `Assembly-CSharp.csproj`.
