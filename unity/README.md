# Supervivencia Cooperativa — Proyecto Unity

Juego de supervivencia en **tercera persona** tipo The Forest, pero con **zombis** en
**pueblos y una ciudad** (no solo bosque). Solo o en **multijugador cooperativo
hasta 8 jugadores**, con un jugador haciendo de anfitrión-servidor.

## Historia
Tu avión se ha estrellado y tu hijo ha desaparecido en una región de pueblos
infectados. Está vivo en algún lugar del mapa, **sin marcador ni indicaciones**.
Por el camino rescatas supervivientes, los llevas a tus asentamientos, cultivas,
almacenas recursos y te adentras en zonas cada vez más peligrosas hasta encontrarlo.
Tras el rescate, el hijo se instala en la base y la colonia sigue creciendo.

## Cómo abrir el proyecto
1. Instala **Unity Hub** y el editor **Unity 2022.3 LTS** (gratis, licencia Personal).
2. En Unity Hub: *Add project from disk* y elige esta carpeta `unity/`.
3. Al abrirlo, Unity descargará los paquetes de `Packages/manifest.json`
   (Unity Transport y Netcode for GameObjects).
4. Abre `Assets/Scenes/Main.unity` y pulsa **Play**.

No hace falta descargar ningún asset: el mundo se genera por código con
primitivas (terreno, carretera, 5 pueblos con edificios, bosque, coches
abandonados y el avión estrellado). Para mejorar el aspecto con modelos
gratuitos CC0, ver [ASSETS-GRATUITOS.md](ASSETS-GRATUITOS.md).

## Cómo jugar
- **Solo:** menú → *Jugar solo*.
- **Crear partida:** menú → *Crear partida (anfitrión)*. Tu ordenador actúa
  como servidor en el puerto UDP 7777. Pasa tu IP a tus amigos.
- **Unirse:** menú → escribe la IP del anfitrión → *Unirse a partida*.
- Desde casas distintas: lo más fácil y gratis es una red virtual tipo
  **Tailscale** (ambos en la misma red privada y usar la IP `100.x` del
  anfitrión), o abrir el puerto UDP 7777 en el router del anfitrión.
  En la misma wifi basta la IP local (`192.168.x.x`).

## Controles
| Tecla | Acción |
|---|---|
| WASD | Moverse |
| Ratón | Cámara en tercera persona |
| Shift | Correr (gasta energía) |
| Clic izquierdo | Disparar (**el ruido atrae zombis**) |
| Clic derecho | Ataque cuerpo a cuerpo |
| F | Saquear / reclutar superviviente / talar |
| I | Inventario (límite de peso; las mochilas lo amplían) |
| B | Crear asentamiento donde estés (20 de madera) |
| T | Construir huerto en el asentamiento (10 madera + 1 semillas) |
| V | Mejorar muros del asentamiento |
| R | Almacén común del asentamiento |
| Q / E / X | Botiquín / comer / beber |
| 1 / 2 / 3 | Pistola / rifle / bate |

## Sistemas incluidos
- Necesidades: vida, hambre, sed y energía; ciclo día/noche (de noche los
  mutantes son más rápidos).
- 5 pueblos con riesgo creciente (aldea → ciudad → hospital/base militar),
  zonas de alto riesgo con **jefes** y mutantes: normal, corredor, tanque,
  escupidor, explosivo, sigiloso y jefe. Sin oleadas: los infectados viven
  en el mundo y aparecen al explorar zonas nuevas.
- Saqueadores humanos armados que patrullan y disparan.
- Recursos: madera, piedra, metal, comida, agua, munición, botiquines,
  semillas, tela y combustible. Inventario con peso y mochilas mejorables.
- Asentamiento construible donde quieras: hoguera, muros mejorables, huertos,
  almacén; los supervivientes reclutados cultivan, producen y defienden.
- Multijugador host autoritativo con Unity Transport (UDP, IP directa),
  máximo 8 jugadores, sin servicios de pago.

## Estructura
- `Assets/Scenes/Main.unity` — escena mínima (bootstrap + cámara + sol).
- `Assets/Scripts/GameBootstrap.cs` — arranque: crea mundo, red y HUD.
- `Assets/Scripts/WorldGenerator.cs` — mundo procedural determinista.
- `Assets/Scripts/NetworkGame.cs` — red host/cliente y sincronización.
- `Assets/Scripts/HostSimulation.cs` — simulación autoritativa del anfitrión.
- `Assets/Scripts/ZombieAI.cs` — mutantes, ruido de disparos y saqueadores.
- `Assets/Scripts/Weapons.cs` — armas de fuego y melee.
- `Assets/Scripts/InventoryActions.cs` — inventario, peso, mochilas, construcción.
- `Assets/Scripts/SurvivorsAndSettlement.cs` — supervivientes, producción e historia.
- `Assets/Scripts/EntityViews.cs` — vistas 3D con primitivas.
- `Assets/Scripts/HudMenu.cs` — menú, HUD e inventario (IMGUI).
- `Assets/Scripts/PlayerController.cs` — cámara tercera persona e input.

## Estado y limitaciones honestas
- Proyecto creado por código **sin Unity instalado en la máquina de
  desarrollo**: no está compilado ni probado en el editor. Al abrirlo por
  primera vez puede aparecer algún error menor de API que habrá que corregir.
- Se usa **Unity Transport directamente** en vez de Netcode for GameObjects:
  todo se genera por código y Netcode exige prefabs de red creados en el
  editor. El paquete de Netcode queda en el manifest por si se migra.
- Gráficos con primitivas y materiales de colores; sin animaciones reales
  (balanceo simple de piernas), sin sonido y sin colisiones finas con
  edificios/árboles (se puede atravesar algún objeto).
- La sincronización es por instantáneas JSON del estado (suficiente para
  cooperativo entre amigos; no es anti-cheat ni está optimizada para
  partidas públicas).
- Sin guardado de partida todavía.
