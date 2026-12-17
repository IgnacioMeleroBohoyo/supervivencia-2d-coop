package com.ignacio.supervivencia;

import javax.swing.JButton;
import javax.swing.JFrame;
import javax.swing.JLabel;
import javax.swing.JOptionPane;
import javax.swing.JPanel;
import javax.swing.JTextField;
import javax.swing.SwingUtilities;
import java.awt.GridLayout;
import java.io.IOException;

/**
 * Supervivencia 2D cooperativo.
 * Uso:
 *   java -jar supervivencia-2d-coop.jar              -> menú gráfico
 *   java -jar supervivencia-2d-coop.jar host 7777 Ignacio
 *   java -jar supervivencia-2d-coop.jar join 1.2.3.4 7777 Compañero
 *   java -jar supervivencia-2d-coop.jar servidor 7777   (solo servidor, sin ventana)
 */
public class Main {
    public static void main(String[] args) throws IOException, InterruptedException {
        if (args.length >= 1 && args[0].equalsIgnoreCase("servidor")) {
            int puerto = args.length >= 2 ? Integer.parseInt(args[1]) : 7777;
            new Servidor(puerto).arrancar();
            return;
        }
        if (args.length >= 1 && args[0].equalsIgnoreCase("host")) {
            int puerto = args.length >= 2 ? Integer.parseInt(args[1]) : 7777;
            String nombre = args.length >= 3 ? args[2] : "Anfitrion";
            Thread servidor = new Thread(() -> {
                try { new Servidor(puerto).arrancar(); }
                catch (IOException e) { System.err.println("Servidor: " + e.getMessage()); }
            }, "servidor");
            servidor.setDaemon(true);
            servidor.start();
            Thread.sleep(400);
            SwingUtilities.invokeLater(() -> Cliente.conectar("127.0.0.1", puerto, nombre));
            return;
        }
        if (args.length >= 1 && args[0].equalsIgnoreCase("join")) {
            String ip = args.length >= 2 ? args[1] : "127.0.0.1";
            int puerto = args.length >= 3 ? Integer.parseInt(args[2]) : 7777;
            String nombre = args.length >= 4 ? args[3] : "Jugador";
            SwingUtilities.invokeLater(() -> Cliente.conectar(ip, puerto, nombre));
            return;
        }
        SwingUtilities.invokeLater(Main::menu);
    }

    private static void menu() {
        JFrame ventana = new JFrame("Supervivencia 2D Cooperativo");
        ventana.setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        JPanel panel = new JPanel(new GridLayout(0, 2, 8, 8));
        JTextField nombre = new JTextField("Ignacio");
        JTextField ip = new JTextField("127.0.0.1");
        JTextField puerto = new JTextField("7777");
        JButton crear = new JButton("Crear partida (anfitrión)");
        JButton unirse = new JButton("Unirse a partida");
        panel.add(new JLabel("Tu nombre:")); panel.add(nombre);
        panel.add(new JLabel("IP del anfitrión:")); panel.add(ip);
        panel.add(new JLabel("Puerto:")); panel.add(puerto);
        panel.add(crear); panel.add(unirse);
        crear.addActionListener(e -> {
            ventana.dispose();
            try { main(new String[]{"host", puerto.getText().trim(), nombre.getText().trim()}); }
            catch (Exception ex) { error(ex); }
        });
        unirse.addActionListener(e -> {
            ventana.dispose();
            Cliente.conectar(ip.getText().trim(), Integer.parseInt(puerto.getText().trim()), nombre.getText().trim());
        });
        ventana.add(panel);
        ventana.pack();
        ventana.setLocationRelativeTo(null);
        ventana.setVisible(true);
    }

    private static void error(Exception e) {
        JOptionPane.showMessageDialog(null, e.getMessage(), "Error", JOptionPane.ERROR_MESSAGE);
    }
}
