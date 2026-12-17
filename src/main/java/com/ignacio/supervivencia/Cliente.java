package com.ignacio.supervivencia;

import javax.swing.JFrame;
import javax.swing.JOptionPane;
import javax.swing.JPanel;
import javax.swing.Timer;
import java.awt.Color;
import java.awt.Dimension;
import java.awt.Font;
import java.awt.Graphics;
import java.awt.Graphics2D;
import java.awt.event.KeyAdapter;
import java.awt.event.KeyEvent;
import java.awt.event.MouseAdapter;
import java.awt.event.MouseEvent;
import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStreamReader;
import java.io.PrintWriter;
import java.net.Socket;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/** Cliente gráfico del juego. Se conecta al servidor del anfitrión por TCP. */
public class Cliente extends JPanel {
    record JugadorVista(int id, String nombre, int x, int y, int vida, int hambre,
                        int municion, int botiquines, int comida, boolean vivo) { }
    record ZombiVista(int id, int x, int y, int vida) { }
    record BotinVista(int id, int x, int y, String tipo) { }

    private final PrintWriter salida;
    private volatile int miId = -1;
    private volatile int anchoMundo = 2400;
    private volatile int altoMundo = 1600;
    private volatile int dia = 1;
    private final Map<Integer, JugadorVista> jugadores = new ConcurrentHashMap<>();
    private volatile List<ZombiVista> zombis = List.of();
    private volatile List<BotinVista> botines = List.of();
    private final boolean[] teclas = new boolean[256];
    private volatile boolean ratonPulsado = false;
    private volatile int ratonX, ratonY;

    private Cliente(Socket socket, String nombre) throws IOException {
        this.salida = new PrintWriter(socket.getOutputStream(), true);
        setPreferredSize(new Dimension(1100, 700));
        setFocusable(true);
        salida.println("JOIN " + nombre.replaceAll("\\s+", "_"));
        Thread lector = new Thread(() -> leer(socket), "lector-red");
        lector.setDaemon(true);
        lector.start();
        addKeyListener(new KeyAdapter() {
            @Override public void keyPressed(KeyEvent e) {
                if (e.getKeyCode() < teclas.length) teclas[e.getKeyCode()] = true;
                if (e.getKeyCode() == KeyEvent.VK_Q) salida.println("USAR botiquin");
                if (e.getKeyCode() == KeyEvent.VK_E) salida.println("USAR comida");
            }
            @Override public void keyReleased(KeyEvent e) {
                if (e.getKeyCode() < teclas.length) teclas[e.getKeyCode()] = false;
            }
        });
        MouseAdapter raton = new MouseAdapter() {
            @Override public void mousePressed(MouseEvent e) { ratonPulsado = true; ratonX = e.getX(); ratonY = e.getY(); }
            @Override public void mouseReleased(MouseEvent e) { ratonPulsado = false; }
            @Override public void mouseMoved(MouseEvent e) { ratonX = e.getX(); ratonY = e.getY(); }
            @Override public void mouseDragged(MouseEvent e) { ratonX = e.getX(); ratonY = e.getY(); }
        };
        addMouseListener(raton);
        addMouseMotionListener(raton);
        new Timer(50, e -> { enviarInput(); repaint(); }).start();
    }

    public static void conectar(String ip, int puerto, String nombre) {
        try {
            Socket socket = new Socket(ip, puerto);
            JFrame ventana = new JFrame("Supervivencia 2D Cooperativo - " + nombre);
            Cliente cliente = new Cliente(socket, nombre);
            ventana.setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
            ventana.add(cliente);
            ventana.pack();
            ventana.setLocationRelativeTo(null);
            ventana.setVisible(true);
            cliente.requestFocusInWindow();
        } catch (IOException e) {
            JOptionPane.showMessageDialog(null,
                    "No se pudo conectar con " + ip + ":" + puerto + "\n" + e.getMessage()
                            + "\n\nComprueba que el anfitrión tiene el juego creado, el puerto abierto"
                            + " en su router/firewall o que ambos estáis en la misma red virtual (Tailscale).",
                    "Error de conexión", JOptionPane.ERROR_MESSAGE);
        }
    }

    private void leer(Socket socket) {
        try (BufferedReader entrada = new BufferedReader(new InputStreamReader(socket.getInputStream()))) {
            String linea;
            List<ZombiVista> nuevosZombis = new ArrayList<>();
            List<BotinVista> nuevosBotines = new ArrayList<>();
            while ((linea = entrada.readLine()) != null) {
                String[] p = linea.split(" ");
                switch (p[0]) {
                    case "WELCOME" -> { miId = Integer.parseInt(p[1]); anchoMundo = Integer.parseInt(p[2]); altoMundo = Integer.parseInt(p[3]); }
                    case "STATE" -> { dia = Integer.parseInt(p[1]); nuevosZombis = new ArrayList<>(); nuevosBotines = new ArrayList<>(); }
                    case "PLAYER" -> jugadores.put(Integer.parseInt(p[1]), new JugadorVista(
                            Integer.parseInt(p[1]), p[2], Integer.parseInt(p[3]), Integer.parseInt(p[4]),
                            Integer.parseInt(p[5]), Integer.parseInt(p[6]), Integer.parseInt(p[7]),
                            Integer.parseInt(p[8]), Integer.parseInt(p[9]), p[10].equals("1")));
                    case "ZOMBIE" -> nuevosZombis.add(new ZombiVista(Integer.parseInt(p[1]),
                            Integer.parseInt(p[2]), Integer.parseInt(p[3]), Integer.parseInt(p[4])));
                    case "LOOT" -> nuevosBotines.add(new BotinVista(Integer.parseInt(p[1]),
                            Integer.parseInt(p[2]), Integer.parseInt(p[3]), p[4]));
                    case "END" -> { zombis = nuevosZombis; botines = nuevosBotines; }
                    default -> { }
                }
            }
        } catch (IOException ignored) { }
    }

    private void enviarInput() {
        double dx = (teclas[KeyEvent.VK_D] || teclas[KeyEvent.VK_RIGHT] ? 1 : 0)
                - (teclas[KeyEvent.VK_A] || teclas[KeyEvent.VK_LEFT] ? 1 : 0);
        double dy = (teclas[KeyEvent.VK_S] || teclas[KeyEvent.VK_DOWN] ? 1 : 0)
                - (teclas[KeyEvent.VK_W] || teclas[KeyEvent.VK_UP] ? 1 : 0);
        JugadorVista yo = jugadores.get(miId);
        double angulo = 0;
        if (yo != null) {
            int camX = camaraX(yo), camY = camaraY(yo);
            angulo = Math.atan2((ratonY + camY) - yo.y(), (ratonX + camX) - yo.x());
        }
        salida.println("INPUT " + dx + " " + dy + " " + (ratonPulsado ? 1 : 0) + " " + angulo);
    }

    private int camaraX(JugadorVista yo) {
        return limitar(yo.x() - getWidth() / 2, 0, Math.max(0, anchoMundo - getWidth()));
    }

    private int camaraY(JugadorVista yo) {
        return limitar(yo.y() - getHeight() / 2, 0, Math.max(0, altoMundo - getHeight()));
    }

    private int limitar(int v, int min, int max) { return Math.max(min, Math.min(max, v)); }

    @Override
    protected void paintComponent(Graphics g) {
        super.paintComponent(g);
        Graphics2D g2 = (Graphics2D) g;
        JugadorVista yo = jugadores.get(miId);
        int camX = yo == null ? 0 : camaraX(yo);
        int camY = yo == null ? 0 : camaraY(yo);

        // Suelo y cuadrícula del mundo
        g2.setColor(new Color(58, 74, 52));
        g2.fillRect(0, 0, getWidth(), getHeight());
        g2.setColor(new Color(66, 84, 59));
        for (int x = -camX % 80; x < getWidth(); x += 80) g2.drawLine(x, 0, x, getHeight());
        for (int y = -camY % 80; y < getHeight(); y += 80) g2.drawLine(0, y, getWidth(), y);
        g2.setColor(new Color(90, 70, 50));
        g2.drawRect(-camX, -camY, anchoMundo, altoMundo);

        // Botín
        for (BotinVista b : botines) {
            g2.setColor(switch (b.tipo()) {
                case "botiquin" -> Color.WHITE;
                case "comida" -> new Color(230, 160, 60);
                default -> new Color(220, 200, 80);
            });
            g2.fillRect(b.x() - camX - 8, b.y() - camY - 8, 16, 16);
            g2.setColor(Color.DARK_GRAY);
            g2.drawString(b.tipo().substring(0, 1).toUpperCase(), b.x() - camX - 4, b.y() - camY + 5);
        }

        // Zombis
        for (ZombiVista z : zombis) {
            int x = z.x() - camX, y = z.y() - camY;
            g2.setColor(new Color(84, 130, 62));
            g2.fillOval(x - 16, y - 16, 32, 32);
            g2.setColor(new Color(50, 80, 40));
            g2.fillOval(x - 7, y - 7, 14, 14);
            barra(g2, x - 18, y - 26, 36, Math.max(0, z.vida()) / 100.0, Color.RED);
        }

        // Jugadores
        for (JugadorVista j : jugadores.values()) {
            int x = j.x() - camX, y = j.y() - camY;
            g2.setColor(j.id() == miId ? new Color(60, 120, 230) : new Color(230, 170, 60));
            if (!j.vivo()) g2.setColor(Color.GRAY);
            g2.fillOval(x - 16, y - 16, 32, 32);
            g2.setColor(Color.WHITE);
            g2.setFont(new Font("SansSerif", Font.BOLD, 12));
            g2.drawString(j.nombre(), x - 20, y - 24);
            barra(g2, x - 20, y + 20, 40, Math.max(0, j.vida()) / 100.0, Color.GREEN);
        }

        // HUD
        g2.setColor(new Color(0, 0, 0, 150));
        g2.fillRect(10, 10, 330, 118);
        g2.setColor(Color.WHITE);
        g2.setFont(new Font("SansSerif", Font.BOLD, 15));
        g2.drawString("Día " + dia + " · Jugadores: " + jugadores.size() + " · Zombis: " + zombis.size(), 22, 34);
        if (yo != null) {
            g2.setFont(new Font("SansSerif", Font.PLAIN, 14));
            g2.drawString("Vida: " + Math.max(0, yo.vida()) + "   Hambre: " + yo.hambre(), 22, 58);
            g2.drawString("Munición: " + yo.municion() + "   Botiquines (Q): " + yo.botiquines()
                    + "   Comida (E): " + yo.comida(), 22, 80);
            if (!yo.vivo()) g2.drawString("Has caído... reapareces en unos segundos", 22, 104);
        }
        g2.setFont(new Font("SansSerif", Font.PLAIN, 12));
        g2.drawString("WASD moverse · Ratón apuntar y disparar · Q botiquín · E comer", 22, getHeight() - 14);
    }

    private void barra(Graphics2D g2, int x, int y, int ancho, double fraccion, Color color) {
        g2.setColor(Color.DARK_GRAY);
        g2.fillRect(x, y, ancho, 5);
        g2.setColor(color);
        g2.fillRect(x, y, (int) (ancho * Math.min(1, fraccion)), 5);
    }
}
