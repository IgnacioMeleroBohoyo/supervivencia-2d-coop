# Créditos y licencias de los modelos 3D

La mayoría de modelos GLB de esta carpeta son **CC0 1.0 (dominio público)**.
La excepción es Soresa Assets, con licencia gratuita propia para usar sus
modelos en proyectos personales y comerciales, sin redistribuir los assets
por separado. Aquí queda la procedencia y licencia exacta de cada pack.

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
| `kenney/mini-characters/` | Mini Characters | https://kenney.nl/assets/mini-characters | Supervivientes e hijo, y respaldo del jugador (animados: idle, walk, sprint, shoot, melee…) |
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
| `zombies/` | [FREE] 3D Zombies Pack | https://polyyai.itch.io/3d-zombies-pack | Los 16 zombis animados con texturas PBR, repartidos como variantes de normal, corredor, tanque/jefe, policía, cocinero y tendero |

Descargado de itch.io el 17/12/2026. La licencia completa va en
`zombies/LICENSE.txt` (CC0 1.0, sin atribución obligatoria; el autor pide
no revender los archivos sin modificar como pack propio).
Modelos incluidos: bathrobe, bloater, butcher, green_sweater, office_clerk,
overalls, red_dress, red_hoodie, rotten_suit y yellow_hoodie, además de los
seis que ya se usaban (brute, chef, cop, grocer, ragged y runner).
Las texturas se redujeron de 1024 a 512 px con glTF-Transform para que
el juego cargue rápido en el navegador; los modelos no se han modificado
en lo demás.

## Soresa Assets — Stylized City Characters, Free Sampler (licencia gratuita propia)

| Carpeta | Pack | Página oficial | Uso en el juego |
|---|---|---|---|
| `soresa/` | FREE Low Poly Survivor + Zombie | https://soresa-assets.itch.io/free-stylized-city-characters | Superviviente adulto del jugador y de los demás jugadores cooperativos, con su pistola y su bate |

Descargado de itch.io el 17/12/2026. No es CC0: su `soresa/LICENSE.txt`
permite usar y modificar los modelos gratis en proyectos personales y
comerciales ilimitados, con crédito apreciado pero no obligatorio, y prohíbe
revender o redistribuir los modelos, texturas o animaciones por separado o
dentro de otro pack de assets. En el juego se usa el superviviente
(`char_survivor_male.glb`, 1.336 triángulos, animaciones idle/walk/run,
apuntar y disparar pistola, golpe de bate, hit y death) y las armas
`weapon_pistol.glb` y `weapon_bat.glb` en el socket de la mano derecha.
El zombi walker del sampler no se usa porque los Polyy.AI son mucho más
detallados.

## Lo que no se pudo descargar

- **Quaternius — Zombie Apocalypse Kit** (CC0 según su página,
  https://quaternius.com/packs/zombieapocalypsekit.html): reintentado el
  17/12/2026. La carpeta de Google Drive sí lista los archivos (personajes
  Matt, Lis, Sam y Shaun, zombis, entorno, vehículos y armas en glTF), pero
  cada descarga individual sigue devolviendo «Quota exceeded». Queda
  pendiente de que Google libere la cuota.
- **Quaternius — Universal Base Characters** (CC0 según itch.io,
  https://quaternius.itch.io/universal-base-characters): el pack estándar
  gratuito existe (122 MB), pero son cuerpos base sin ropa de superviviente
  ni clips de apuntar/disparar propios; para este juego rinde mejor el
  superviviente de Soresa ya integrado, así que no se incluyó.
- **KayKit — Adventurers/Skeletons** (CC0): personajes de fantasía
  medieval/esqueletos; no encajan con un pueblo zombi contemporáneo mejor
  que lo ya integrado, así que no se incluyeron.
- **Poly Pizza**: no se encontró un personaje/zombi animado CC0 verificado
  que supere a Polyy.AI/Soresa para este uso.
- **Kenney — Animated Characters: Survivors** (CC0): el pack oficial solo
  incluye FBX, sin GLB, así que no se usa en la versión web. Para Unity
  sí sirve tal cual.

- **Modelos propios en código (Isla Amanecer, 19/12/2026)**: personajes,
  zombis hinchado/acechador/púas/mutante, armas en primera persona, templo,
  radar, pantano, barricadas e isla están diseñados en código propio dentro
  de `3d.html`, sin assets de terceros. Blender no estaba instalado en el
  entorno y su descarga oficial gratuita devolvió 403 por el proxy, así que
  no se usó en esta pasada; nada de pago.
