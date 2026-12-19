# Créditos y licencias de los modelos 3D

Todos los modelos GLB de esta carpeta son **CC0 1.0 (dominio público)**:
se pueden usar, modificar y redistribuir, también en proyectos comerciales,
sin obligación de atribución. Aun así, aquí queda la procedencia de cada pack.

## Kenney — https://kenney.nl (CC0 1.0)

Descargados de las páginas oficiales de cada pack en kenney.nl el 17/12/2026.
Cada GLB referencia `Textures/colormap.png` dentro de su carpeta.

| Carpeta | Pack | Página oficial | Uso en el juego |
|---|---|---|---|
| `kenney/city-kit-suburban/` | City Kit (Suburban) | https://kenney.nl/assets/city-kit-suburban | Casas de los pueblos |
| `kenney/city-kit-commercial/` | City Kit (Commercial) | https://kenney.nl/assets/city-kit-commercial | Edificios comerciales, hospital, comisaría, supermercado, rascacielos, sombrillas |
| `kenney/city-kit-roads/` | City Kit (Roads) | https://kenney.nl/assets/city-kit-roads | Farolas, contenedores, barreras, conos, señales |
| `kenney/car-kit/` | Car Kit | https://kenney.nl/assets/car-kit | Coches abandonados: sedán, SUV, taxi, policía, ambulancia, furgoneta, camión… |
| `kenney/nature-kit/` | Nature Kit | https://kenney.nl/assets/nature-kit | Pinos, palmeras, robles, arbustos, hierba, rocas, hogueras, troncos |
| `kenney/mini-characters/` | Mini Characters | https://kenney.nl/assets/mini-characters | Jugador, supervivientes e hijo (animados: idle, walk, sprint, shoot, melee…) |
| `kenney/survival-kit/` | Survival Kit | https://kenney.nl/assets/survival-kit | Tiendas, barriles, cajas, vallas fortificadas, hoguera |
| `kenney/graveyard-kit/` | Graveyard Kit | https://kenney.nl/assets/graveyard-kit | Vallas de hierro, pinos torcidos, escombros, farolillos |
| `kenney/furniture-kit/` | Furniture Kit | https://kenney.nl/assets/furniture-kit | Sofás, mesas, sillas, camas, nevera, TV y alfombras de interiores y plazas (descargado 19/12/2026) |
| `kenney/food-kit/` | Food Kit | https://kenney.nl/assets/food-kit | Latas, cartones, pan, botellas y bolsas en plazas, bar y supermercado (descargado 19/12/2026) |
| `kenney/city-kit-industrial/` | City Kit (Industrial) | https://kenney.nl/assets/city-kit-industrial | Torre de agua, molino, chimenea, depósito, paneles solares y contenedores (descargado 19/12/2026) |

De los tres packs nuevos solo se incluyen los GLB ligeros usados en el
juego (30 modelos, ~580 KB en total) con su `Textures/colormap.png` y su
`LICENSE.txt` CC0 1.0 en cada carpeta.

Licencia CC0 1.0: https://creativecommons.org/publicdomain/zero/1.0/
Crédito sugerido por el autor: «Assets by Kenney (kenney.nl), CC0 1.0».

## Polyy.AI — 3D Zombies Pack (CC0 1.0)

| Carpeta | Pack | Página oficial | Uso en el juego |
|---|---|---|---|
| `zombies/` | [FREE] 3D Zombies Pack | https://polyyai.itch.io/3d-zombies-pack | Zombis animados con texturas PBR: policía, corredor, bruto (tanque/jefe), harapiento, cocinero y tendero |

Descargado de itch.io el 17/12/2026. La licencia completa va en
`zombies/LICENSE.txt` (CC0 1.0, sin atribución obligatoria).
Las texturas se redujeron de 1024 a 512 px con glTF-Transform para que
el juego cargue rápido en el navegador; los modelos no se han modificado
en lo demás.

## Lo que no se pudo descargar

- **Quaternius — Zombie Apocalypse Kit** (CC0 según su página,
  https://quaternius.com/packs/zombieapocalypsekit.html): la descarga es
  una carpeta de Google Drive que el 17/12/2026 devolvía
  «Quota exceeded» en todos los archivos. Sus personajes jugables
  (Matt, Lis, Sam, Shaun), vehículos y armas quedan pendientes de esa
  descarga; el código ya sabe cargar GLB de personajes y zombis, así que
  basta soltar los archivos en `assets/` y cambiar las rutas en `RUTAS`.
- **Kenney — Animated Characters: Survivors** (CC0): el pack oficial solo
  incluye FBX, sin GLB, así que no se usa en la versión web. Para Unity
  sí sirve tal cual.

- **Modelos propios en código (Isla Amanecer, 19/12/2026)**: personajes,
  zombis hinchado/acechador/púas/mutante, armas en primera persona, templo,
  radar, pantano, barricadas e isla están diseñados en código propio dentro
  de `3d.html`, sin assets de terceros. Blender no estaba instalado en el
  entorno y su descarga oficial gratuita devolvió 403 por el proxy, así que
  no se usó en esta pasada; nada de pago.
