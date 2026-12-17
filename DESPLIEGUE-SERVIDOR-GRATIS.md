# Servidor gratis sin usar tu ordenador

Si no quieres que tu ordenador haga de servidor ni abrir puertos en tu router,
la opción gratuita recomendada es ejecutar solo el servidor del juego en una
máquina virtual gratuita en la nube, por ejemplo **Oracle Cloud Always Free**.

## Qué se despliega

Solo el servidor (sin ventana gráfica), con el mismo `.jar`:

```bash
java -jar supervivencia-2d-coop.jar servidor 7777
```

O con Docker, usando el `Dockerfile` y `docker-compose.servidor.yml` de este repo:

```bash
docker compose -f docker-compose.servidor.yml up -d --build
```

## Pasos generales en Oracle Cloud Always Free

1. Crear una cuenta Always Free y una instancia Ubuntu pequeña.
2. En la lista de seguridad de la red (VCN) permitir entrada TCP al puerto 7777.
3. Conectarse por SSH, instalar Java 21 o Docker.
4. Subir `supervivencia-2d-coop.jar` (o clonar este repo y compilarlo).
5. Arrancar el servidor con Docker Compose o como servicio systemd.
6. Ambos jugadores se unen desde el juego a la IP pública de la instancia, puerto 7777.
   Ninguno de los dos ordenadores hace de servidor.

## Alternativa sin nube: Tailscale

Si el servidor se ejecuta en el ordenador del anfitrión pero ambos estáis en la
misma red privada de Tailscale, no hay que abrir ningún puerto en el router y
el servidor no queda expuesto a internet: solo pueden conectarse los
dispositivos invitados a esa red privada.
