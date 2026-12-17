# Assets gratuitos recomendados (CC0)

El proyecto funciona sin descargar nada (primitivas por código). Para darle un
aspecto más profesional sin gastar un euro, estos packs son **CC0** (dominio
público: uso comercial permitido, sin atribución obligatoria):

## Kenney — https://kenney.nl/assets
- **Nature Kit**: árboles, rocas, cultivos, hogueras, tiendas.
- **City Kit (Suburban / Commercial / Industrial)**: edificios de pueblo y ciudad.
- **Building Kit**: piezas modulares de edificios (paredes, puertas, ventanas).
- **Survival Kit**: objetos de supervivencia.
- Formatos: GLB, FBX y OBJ. Para Unity se recomienda FBX.

## Quaternius — https://quaternius.com
- **Ultimate Nature Pack / Stylized Nature MegaKit**: bosque completo.
- **Ultimate Buildings Pack / Downtown City MegaKit**: edificios urbanos.
- **Zombie Apocalypse Kit**: personajes y zombis.
- **Universal Animation Library**: animaciones de personaje (CC0).
- Formatos: FBX, OBJ, Blend y glTF en los packs nuevos.
  Ojo: dos packs recientes usan licencia QAL (gratis también para uso
  comercial, pero no se pueden revender los assets sueltos); el resto es CC0.

## KayKit — https://kaylousberg.com/game-assets
- **Forest Nature Pack** y kits de personajes, CC0 en sus niveles gratuitos.

## Cómo importarlos en este proyecto
1. Descarga el pack (zip) desde la web oficial y descomprímelo fuera del proyecto.
2. Copia solo los modelos que vayas a usar a `Assets/Models/` dentro de Unity
   (Unity los importa solo; FBX es lo más compatible).
3. Sustituye las primitivas en dos sitios:
   - `WorldGenerator.cs`: árboles (`Tree`), edificios (`BuildTown`) y coches.
   - `EntityViews.cs`: personajes (`BuildHumanoid`), loot y asentamiento.
   La forma limpia es crear prefabs con los modelos y cambiar las llamadas a
   `MaterialLibrary.Primitive(...)` por `Object.Instantiate(prefab, ...)`.
4. Mantén los nombres de hijos (`PiernaIzq`, `PiernaDer`...) o adapta
   `AnimateLimbs` a los huesos del modelo si trae animaciones.
5. Guarda la licencia del pack en el repo (aunque CC0 no lo exige, es buena
   práctica si algún día se comercializa el juego).

## Sonido gratuito
- Kenney también tiene packs de audio CC0 (impactos, interfaz).
- Freesound.org: filtrar por licencia CC0.
