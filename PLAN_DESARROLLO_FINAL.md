# Command Grid — Plan de Desarrollo (Versión Final)

> **Estado:** Post-Demo publicada en itch.io — Hoja de ruta hacia la versión completa (PC y Android / Google Play).

---

## Regla Permanente de Arquitectura
- **Código modular y scripts cortos:** cada sistema debe dividirse en scripts pequeños, claros y de responsabilidad única (evitando clases largas o monolíticas).
- **Desacoplamiento:** separar datos (`ScriptableObject` / perfiles), lógica de reglas, red/persistencia y vista/UI para que cada nueva función se pueda probar y mantener sin romper lo existente.

---

## Fase 1 — Núcleo Táctico, Economía y Comodidad en Tablero
Objetivo: resolver los puntos clave detectados en pruebas con jugadores y dejar la base jugable pulida para PC y celular.

1. **Economía de Maná (PC) premiando unidades en campo**
   - Otorgar **`+1 PC` extra por turno por cada unidad aliada viva en el tablero** (con tope equilibrado, ej. `+2` o `+3 PC` máximo, para evitar *snowball* temprano).
   - Hace más estratégico invocar, proteger aliados y eliminar unidades rivales.

2. **Solución a mano llena sin unidad / elemento**
   - Definir e implementar una (o combinación) de estas mecánicas:
     - **Reserva / Zona aparte de Unidades:** tener las unidades invocables disponibles fuera del robo normal para bajarlas al contar con el maná.
     - **Cartas buscadoras ("tutores"):** carta barata que roba una unidad aleatoria del mazo y otra de mayor costo que permite elegir qué unidad traer.

3. **Panel rápido de unidades bajo el HUD y tablero limpio**
   - Mostrar mini-tarjetas/retratos de las unidades invocadas debajo del HUD del Comandante (con vida, escudo y estado).
   - Al tocar una unidad en ese panel, se selecciona automáticamente en el tablero.
   - Simplificar o quitar las barras de vida flotantes sobre el tablero para lograr una vista más limpia.

4. **Cámara rotable en 4 caras + *Billboard* 2D**
   - Permitir rotar la cámara entre las 4 caras del tablero para seleccionar casillas o unidades lejanas con comodidad.
   - Mantener los sprites 2D en modo *billboard* (mirando siempre a cámara).
   - **Auto-acomodo:** al iniciar cada turno del jugador, la cámara vuelve suavemente a la vista principal para no perder la referencia de lado.

---

## Fase 2 — Comandantes, Mazo de Bienvenida y Creador de Mazos
Objetivo: dar variedad estratégica y permitir que cada jugador arme su propio estilo desde el minuto uno.

1. **Mazo de Bienvenida**
   - Al entrar por primera vez, otorgar automáticamente un mazo inicial funcional (con `x2` de una unidad base y cartas iniciales) para poder jugar de inmediato.

2. **Nuevos Comandantes con habilidades de campo**
   - Cada Comandante aporta un efecto/aura activa mientras está en el tablero (por ejemplo: `+daño` a aliados, `+curación`, generación de maná extra, doble movimiento por turno, etc.).

3. **Creador de Mazos (Deckbuilder)**
   - Pantalla dedicada para crear, editar y guardar mazos propios combinando Comandante, unidades y cartas desbloqueadas de la colección.
   - Validación automática de reglas de mazo (tamaño, máximo de copias y unidades permitidas).

---

## Fase 3 — Modos PvE y Progresión de Cartas
Objetivo: ofrecer contenido rejugable en solitario y una forma justa de conseguir cartas nuevas.

1. **Selector de Modos al tocar "Jugar"**
   - Reemplazar el inicio directo por un panel de selección de modo.

2. **Batalla en la Torre (PvE por pisos)**
   - Enfrentamiento progresivo contra comandantes cada vez más difíciles.
   - **4 dificultades:** `Fácil`, `Medio`, `Difícil` y `Hardcore`.
   - **Ranking / Top Global:** tabla visible para todos mostrando quién alcanzó el piso más alto.

3. **Sistema de Colección y Desbloqueo**
   - Recompensas por avanzar en la Torre, ganar partidas y completar misiones (moneda del juego / sobres de cartas).
   - Sin *Pay-to-Win*: todas las cartas jugables se obtienen jugando.

---

## Fase 4 — Multijugador Online (PvP)
Objetivo: habilitar partidas reales contra otros jugadores y amigos.

1. **Partida Rápida:** *matchmaking* automático para conectar jugadores que estén buscando partida.
2. **Partida Privada:** creación de sala con código para jugar contra un amigo específico.
3. **Duelo de Apuesta (modo opcional):** apuesta controlada usando únicamente cartas repetidas o fichas/valor equivalente, para no dejar a ningún jugador sin mazo.
4. **Torneos / Liga:** modo competitivo estacional (etapa posterior una vez estabilizado el PvP 1v1).

---

## Fase 5 — Identidad Visual, Monetización Ética y Lanzamiento
Objetivo: preparar el lanzamiento comercial en Google Play (Android) y PC manteniendo una experiencia justa.

1. **Identidad y Pulido**
   - Pantalla *splash* con el logo personal (**F**).
   - Mejoras de *game feel*, animaciones, efectos por carta y audio.

2. **Monetización justa (cero *Pay-to-Win*)**
   - **Cosméticos pagos:** *skins* de Comandantes, dorsos de cartas, tableros temáticos y efectos visuales.
   - **Publicidad 100% opcional (*Rewarded Ads*):** anuncios voluntarios para obtener premios extra (ej. duplicar recompensa de un piso o abrir un sobre adicional), sin cortes forzados.
   - **Suscripción opcional (a evaluar más adelante):** pase económico con multiplicador de recompensas de progreso y cosméticos, sin ventajas en combate.

3. **Publicación Final**
   - Pruebas en dispositivos Android físicos, optimización de rendimiento, tienda Google Play y actualización en itch.io / PC.
