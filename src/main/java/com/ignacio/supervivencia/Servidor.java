package com.ignacio.supervivencia;

import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStreamReader;
import java.io.PrintWriter;
import java.net.ServerSocket;
import java.net.Socket;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Random;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.concurrent.atomic.AtomicInteger;

/**
 * Servidor autoritativo del juego. El anfitrión lo ejecuta en su ordenador
 * y los demás jugadores se conectan por TCP (mismo wifi, IP pública con
 * puerto abierto o red virtual tipo Tailscale).
 */
public class Servidor {
    static final int ANCHO = 2400;
    static final int ALTO = 1600;
    private final int puerto;
    private final Map<Integer, Jugador> jugadores = new ConcurrentHashMap<>();
    private final List<Zombi> zombis = new CopyOnWriteArrayList<>();
    private final List<Botin> botines = new CopyOnWriteArrayList<>();
    private final List<ClienteConectado> clientes = new CopyOnWriteArrayList<>();
    private final AtomicInteger siguienteId = new AtomicInteger(1);
    private final Random aleatorio = new Random();
    private volatile long tick = 0;
    private volatile int dia = 1;

    static class Jugador {
        int id; String nombre; double x, y; int vida = 100; int hambre = 100;
        double dx, dy; boolean atacar; double angulo; long ultimoDisparo;
        int municion = 30; int botiquines = 1; int comida = 1; boolean vivo = true;
        Jugador(int id, String nombre, double x, double y) {
            this.id = id; this.nombre = nombre; this.x = x; this.y = y;
        }
    }

    static class Zombi {
        int id; double x, y; int vida; long ultimoAtaque;
        Zombi(int id, double x, double y, int vida) { this.id = id; this.x = x; this.y = y; this.vida = vida; }
    }

    static class Botin {
        int id; double x, y; String tipo;
        Botin(int id, double x, double y, String tipo) { this.id = id; this.x = x; this.y = y; this.tipo = tipo; }
    }

    class ClienteConectado {
        final Socket socket; final PrintWriter salida; int jugadorId = -1;
        ClienteConectado(Socket socket) throws IOException {
            this.socket = socket;
            this.salida = new PrintWriter(socket.getOutputStream(), true);
        }
        void enviar(String linea) { salida.println(linea); }
    }

    public Servidor(int puerto) { this.puerto = puerto; }

    public void arrancar() throws IOException {
        try (ServerSocket servidor = new ServerSocket(puerto)) {
            System.out.println("Servidor de Supervivencia 2D escuchando en el puerto " + puerto);
            System.out.println("Comparte tu IP pública (o de Tailscale) y ese puerto con tu compañero.");
            Thread bucle = new Thread(this::bucleJuego, "bucle-juego");
            bucle.setDaemon(true);
            bucle.start();
            while (true) {
                Socket socket = servidor.accept();
                ClienteConectado cliente = new ClienteConectado(socket);
                clientes.add(cliente);
                Thread hilo = new Thread(() -> atender(cliente), "cliente");
                hilo.setDaemon(true);
                hilo.start();
            }
        }
    }

    private void atender(ClienteConectado cliente) {
        try (BufferedReader entrada = new BufferedReader(new InputStreamReader(cliente.socket.getInputStream()))) {
            String linea;
            while ((linea = entrada.readLine()) != null) {
                String[] p = linea.split(" ");
                switch (p[0]) {
                    case "JOIN" -> {
                        int id = siguienteId.getAndIncrement();
                        cliente.jugadorId = id;
                        String nombre = p.length > 1 ? p[1].replaceAll("[^A-Za-z0-9_\\-]", "") : "Jugador" + id;
                        if (nombre.isBlank()) nombre = "Jugador" + id;
                        jugadores.put(id, new Jugador(id, nombre, ANCHO / 2.0 + aleatorio.nextInt(120) - 60,
                                ALTO / 2.0 + aleatorio.nextInt(120) - 60));
                        cliente.enviar("WELCOME " + id + " " + ANCHO + " " + ALTO);
                        System.out.println(nombre + " se ha unido a la partida");
                    }
                    case "INPUT" -> {
                        Jugador j = jugadores.get(cliente.jugadorId);
                        if (j != null && p.length >= 5) {
                            j.dx = clamp(Double.parseDouble(p[1]));
                            j.dy = clamp(Double.parseDouble(p[2]));
                            j.atacar = p[3].equals("1");
                            j.angulo = Double.parseDouble(p[4]);
                        }
                    }
                    case "USAR" -> usarObjeto(cliente.jugadorId, p.length > 1 ? p[1] : "");
                    default -> { }
                }
            }
        } catch (IOException | NumberFormatException ignored) {
        } finally {
            clientes.remove(cliente);
            Jugador j = jugadores.remove(cliente.jugadorId);
            if (j != null) System.out.println(j.nombre + " ha salido de la partida");
            try { cliente.socket.close(); } catch (IOException ignored) { }
        }
    }

    private void usarObjeto(int jugadorId, String tipo) {
        Jugador j = jugadores.get(jugadorId);
        if (j == null || !j.vivo) return;
        if (tipo.equals("botiquin") && j.botiquines > 0 && j.vida < 100) {
            j.botiquines--; j.vida = Math.min(100, j.vida + 40);
        } else if (tipo.equals("comida") && j.comida > 0 && j.hambre < 100) {
            j.comida--; j.hambre = Math.min(100, j.hambre + 45);
        }
    }

    private double clamp(double v) { return Math.max(-1, Math.min(1, v)); }

    private void bucleJuego() {
        long ultimoSpawn = 0;
        while (true) {
            long inicio = System.currentTimeMillis();
            tick++;
            if (tick % 1200 == 0) dia++; // un día de juego cada 60 segundos
            actualizarJugadores();
            actualizarZombis();
            if (inicio - ultimoSpawn > 4000 && !jugadores.isEmpty()) {
                ultimoSpawn = inicio;
                generarZombis();
                if (aleatorio.nextInt(3) == 0) generarBotin();
            }
            difundirEstado();
            long espera = 50 - (System.currentTimeMillis() - inicio);
            try { Thread.sleep(Math.max(5, espera)); } catch (InterruptedException e) { return; }
        }
    }

    private void actualizarJugadores() {
        for (Jugador j : jugadores.values()) {
            if (!j.vivo) continue;
            double velocidad = 4.2;
            double norma = Math.hypot(j.dx, j.dy);
            if (norma > 0) {
                j.x = limitar(j.x + j.dx / norma * velocidad, 20, ANCHO - 20);
                j.y = limitar(j.y + j.dy / norma * velocidad, 20, ALTO - 20);
            }
            if (tick % 100 == 0 && j.hambre > 0) j.hambre--;
            if (j.hambre == 0 && tick % 40 == 0) j.vida -= 2;
            if (j.atacar) disparar(j);
            recogerBotin(j);
            if (j.vida <= 0) {
                j.vivo = false;
                // Reaparece a los 5 segundos con la mitad de vida
                new Thread(() -> {
                    try { Thread.sleep(5000); } catch (InterruptedException ignored) { }
                    j.vida = 50; j.hambre = Math.max(j.hambre, 50);
                    j.x = ANCHO / 2.0; j.y = ALTO / 2.0; j.vivo = true;
                }).start();
            }
        }
    }

    private void disparar(Jugador j) {
        long ahora = System.currentTimeMillis();
        if (ahora - j.ultimoDisparo < 280 || j.municion <= 0) return;
        j.ultimoDisparo = ahora;
        j.municion--;
        double alcance = 420;
        Zombi objetivo = null;
        double mejor = Double.MAX_VALUE;
        for (Zombi z : zombis) {
            double distancia = Math.hypot(z.x - j.x, z.y - j.y);
            double anguloZombi = Math.atan2(z.y - j.y, z.x - j.x);
            double diferencia = Math.abs(normalizarAngulo(anguloZombi - j.angulo));
            if (distancia <= alcance && diferencia < 0.12 && distancia < mejor) {
                mejor = distancia; objetivo = z;
            }
        }
        if (objetivo != null) {
            objetivo.vida -= 34;
            if (objetivo.vida <= 0) {
                zombis.remove(objetivo);
                if (aleatorio.nextInt(4) == 0) {
                    botines.add(new Botin(siguienteId.getAndIncrement(), objetivo.x, objetivo.y,
                            aleatorio.nextBoolean() ? "municion" : "comida"));
                }
            }
        }
    }

    private double normalizarAngulo(double a) {
        while (a > Math.PI) a -= 2 * Math.PI;
        while (a < -Math.PI) a += 2 * Math.PI;
        return a;
    }

    private void recogerBotin(Jugador j) {
        for (Botin b : new ArrayList<>(botines)) {
            if (Math.hypot(b.x - j.x, b.y - j.y) < 34) {
                switch (b.tipo) {
                    case "municion" -> j.municion += 18;
                    case "botiquin" -> j.botiquines++;
                    case "comida" -> j.comida++;
                    default -> { }
                }
                botines.remove(b);
            }
        }
    }

    private void actualizarZombis() {
        long ahora = System.currentTimeMillis();
        for (Zombi z : zombis) {
            Jugador cercano = null;
            double mejor = Double.MAX_VALUE;
            for (Jugador j : jugadores.values()) {
                if (!j.vivo) continue;
                double d = Math.hypot(j.x - z.x, j.y - z.y);
                if (d < mejor) { mejor = d; cercano = j; }
            }
            if (cercano == null) continue;
            if (mejor > 34) {
                double velocidad = 1.7 + Math.min(1.2, dia * 0.08);
                z.x += (cercano.x - z.x) / mejor * velocidad;
                z.y += (cercano.y - z.y) / mejor * velocidad;
            } else if (ahora - z.ultimoAtaque > 800) {
                z.ultimoAtaque = ahora;
                cercano.vida -= 7;
            }
        }
    }

    private void generarZombis() {
        int cantidad = 2 + dia + jugadores.size();
        for (int i = 0; i < cantidad; i++) {
            double x = aleatorio.nextBoolean() ? aleatorio.nextInt(120) : ANCHO - aleatorio.nextInt(120);
            double y = aleatorio.nextInt(ALTO);
            zombis.add(new Zombi(siguienteId.getAndIncrement(), x, y, 60 + dia * 10));
        }
    }

    private void generarBotin() {
        String[] tipos = {"municion", "botiquin", "comida"};
        botines.add(new Botin(siguienteId.getAndIncrement(),
                80 + aleatorio.nextInt(ANCHO - 160), 80 + aleatorio.nextInt(ALTO - 160),
                tipos[aleatorio.nextInt(tipos.length)]));
    }

    private double limitar(double v, double min, double max) {
        return Math.max(min, Math.min(max, v));
    }

    private void difundirEstado() {
        StringBuilder sb = new StringBuilder();
        sb.append("STATE ").append(dia).append(' ').append(tick).append('\n');
        for (Jugador j : jugadores.values()) {
            sb.append("PLAYER ").append(j.id).append(' ').append(j.nombre).append(' ')
              .append((int) j.x).append(' ').append((int) j.y).append(' ')
              .append(j.vida).append(' ').append(j.hambre).append(' ')
              .append(j.municion).append(' ').append(j.botiquines).append(' ')
              .append(j.comida).append(' ').append(j.vivo ? 1 : 0).append('\n');
        }
        for (Zombi z : zombis) {
            sb.append("ZOMBIE ").append(z.id).append(' ').append((int) z.x).append(' ')
              .append((int) z.y).append(' ').append(z.vida).append('\n');
        }
        for (Botin b : botines) {
            sb.append("LOOT ").append(b.id).append(' ').append((int) b.x).append(' ')
              .append((int) b.y).append(' ').append(b.tipo).append('\n');
        }
        sb.append("END");
        String estado = sb.toString();
        for (ClienteConectado cliente : clientes) cliente.enviar(estado);
    }
}
