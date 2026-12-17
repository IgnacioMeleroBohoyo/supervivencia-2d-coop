# Supervivencia 2D Cooperativo

Videojuego 2D de supervivencia estilo *Project Zomboid* en vista cenital, hecho en **Java** sin librerías externas. Es **cooperativo multijugador**: un jugador hace de **anfitrión y servidor** en su ordenador y los demás se conectan a su partida por internet, cada uno desde su casa y su wifi.

## Jugar en el navegador sin instalar nada (recomendado)

La carpeta `web/` contiene la versión web cooperativa: **gratis, sin registro, sin tarjeta y sin abrir puertos**.
Uno pulsa **Crear partida**, comparte el código de 6 letras y el otro pulsa **Unirse** con ese código desde su casa.
La conexión es directa entre navegadores (WebRTC, con el servicio público gratuito de PeerJS solo para encontrarse).
Se puede publicar con GitHub Pages desde la carpeta `web/` o abrir `web/index.html` en el navegador.

## Cómo jugar

- **WASD / flechas:** moverse
- **Ratón:** apuntar · **clic mantenido:** disparar
- **Q:** usar botiquín · **E:** comer
- Sobrevive a las oleadas de zombis, recoge munición, botiquines y comida, y aguanta el mayor número de días posible. Cada día los zombis son más y más duros.

## Descargar y ejecutar

Necesitas Java 17 o superior instalado.

1. Descarga el archivo `supervivencia-2d-coop.jar` desde la pestaña **Releases** de este repositorio (o compílalo tú, ver abajo).
2. Haz doble clic sobre el `.jar` o ejecútalo con:

```bash
java -jar supervivencia-2d-coop.jar
```

3. Se abre un menú: escribe tu nombre y pulsa **Crear partida** si eres el anfitrión, o **Unirse a partida** si te conectas a la partida de tu compañero.

También por consola:

```bash
# Anfitrión (crea el servidor y juega a la vez)
java -jar supervivencia-2d-coop.jar host 7777 Ignacio

# Compañero (se une a la IP del anfitrión)
java -jar supervivencia-2d-coop.jar join IP_DEL_ANFITRION 7777 Nombre

# Solo servidor, sin ventana
java -jar supervivencia-2d-coop.jar servidor 7777
```

## Jugar cada uno desde su casa (wifi distintos)

El anfitrión actúa como servidor, así que su ordenador debe aceptar conexiones entrantes en el puerto elegido (por defecto el **7777 TCP**). Hay dos formas:

### Opción recomendada: Tailscale (sin tocar el router)

1. Ambos instaláis [Tailscale](https://tailscale.com) gratis y os conectáis a la misma red (el anfitrión invita al compañero).
2. El anfitrión crea la partida y le pasa su IP de Tailscale (empieza por `100.`).
3. El compañero se une a esa IP y al puerto 7777. Funciona aunque estéis en casas y wifis distintos, sin abrir puertos.

### Opción sin usar tu ordenador: servidor gratis en la nube

Si no quieres que tu ordenador haga de servidor, el servidor del juego puede ejecutarse gratis en una máquina virtual en la nube (por ejemplo Oracle Cloud Always Free) y ambos os unís a ella como clientes. Instrucciones en [DESPLIEGUE-SERVIDOR-GRATIS.md](DESPLIEGUE-SERVIDOR-GRATIS.md), con `Dockerfile` incluido.

### Opción clásica: abrir el puerto en el router (no recomendada)

1. El anfitrión abre/redirige el puerto **7777 TCP** en su router hacia su ordenador y lo permite en el firewall de Windows.
2. Busca su IP pública (por ejemplo en `cual-es-mi-ip.net`) y se la pasa a su compañero.
3. El compañero se une a esa IP pública y al puerto 7777.

> Nota: si el proveedor de internet del anfitrión usa CGNAT, la IP pública no aceptará conexiones entrantes y la opción del router no funcionará; en ese caso usa Tailscale.

En la misma wifi local basta con usar la IP local del anfitrión (tipo `192.168.1.x`).

## Compilar desde el código

Requiere JDK 17 o superior. Sin Maven ni dependencias:

```bash
# Linux / macOS
./compilar.sh

# Windows
compilar.bat
```

Eso genera `supervivencia-2d-coop.jar` listo para ejecutar y compartir.

## Cómo está hecho

- **Servidor autoritativo** en Java con sockets TCP: el anfitrión simula el mundo (jugadores, zombis, botín, días) 20 veces por segundo y difunde el estado a todos los clientes.
- **Cliente gráfico** con Swing: cámara que sigue al jugador, HUD de vida/hambre/munición y renderizado 2D.
- Protocolo de red sencillo por líneas de texto (`JOIN`, `INPUT`, `STATE`, `PLAYER`, `ZOMBIE`, `LOOT`), fácil de leer y ampliar.

Proyecto de portfolio de DAM en evolución: próximas mejoras previstas son mapa con edificios, inventario, armas cuerpo a cuerpo, ciclo día/noche y guardado de partida.
