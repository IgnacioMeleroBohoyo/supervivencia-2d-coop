using UnityEngine;

namespace Supervivencia
{
    /// <summary>Menú principal, HUD e inventario (tecla I) con IMGUI.</summary>
    public class HudMenu : MonoBehaviour
    {
        private NetworkGame game;
        private string playerName = "Ignacio";
        private string ip = "127.0.0.1";
        private string port = NetworkGame.DefaultPort.ToString();
        private GUIStyle titleStyle;
        private GUIStyle labelStyle;
        private GUIStyle smallStyle;

        public void Initialize(NetworkGame networkGame) { game = networkGame; }

        private void OnGUI()
        {
            if (game == null) return;
            EnsureStyles();
            if (game.Mode == GameMode.Menu) DrawMenu();
            else
            {
                DrawHud();
                if (game.InventoryOpen) DrawInventory();
            }
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 34, fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16, normal = { textColor = Color.white }
            };
            smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13, normal = { textColor = new Color(0.88f, 0.90f, 0.88f) }
            };
        }

        private void DrawMenu()
        {
            float width = 520f;
            Rect box = new Rect((Screen.width - width) / 2f, 70f, width, 560f);
            GUI.Box(box, "");
            GUILayout.BeginArea(new Rect(box.x + 28f, box.y + 22f, width - 56f, 520f));
            GUILayout.Label("SUPERVIVENCIA COOPERATIVA", titleStyle);
            GUILayout.Label("Tu avión se ha estrellado. Tu hijo ha desaparecido en una región " +
                "de pueblos infectados. No hay marcador: explora, saquea, rescata supervivientes, " +
                "levanta un asentamiento y encuéntralo.", labelStyle);
            GUILayout.Space(14f);
            GUILayout.Label("Tu nombre", labelStyle);
            playerName = GUILayout.TextField(playerName, 20, GUILayout.Height(30f));
            GUILayout.Space(10f);
            if (GUILayout.Button("Jugar solo", GUILayout.Height(42f)))
                game.StartSolo(playerName);
            GUILayout.Space(8f);
            GUILayout.Label("Puerto", labelStyle);
            port = GUILayout.TextField(port, 6, GUILayout.Height(30f));
            if (GUILayout.Button("Crear partida (anfitrión, máx. 8)", GUILayout.Height(42f)))
                game.StartHost(playerName, ParsePort());
            GUILayout.Space(8f);
            GUILayout.Label("IP del anfitrión", labelStyle);
            ip = GUILayout.TextField(ip, 32, GUILayout.Height(30f));
            if (GUILayout.Button("Unirse a partida", GUILayout.Height(42f)))
                game.StartClient(playerName, ip, ParsePort());
            GUILayout.Space(12f);
            GUILayout.Label(game.StatusMessage, smallStyle);
            GUILayout.Label("Para jugar con amigos desde casas distintas: misma red virtual " +
                "(p. ej. Tailscale, gratis) o puerto UDP abierto en el router del anfitrión.", smallStyle);
            GUILayout.EndArea();
        }

        private ushort ParsePort()
        {
            ushort value;
            return ushort.TryParse(port, out value) ? value : NetworkGame.DefaultPort;
        }

        private void DrawHud()
        {
            PlayerState player = game.LocalPlayer;
            WorldSnapshot snapshot = game.Snapshot;
            GUI.Box(new Rect(14f, 14f, 430f, 178f), "");
            GUILayout.BeginArea(new Rect(28f, 24f, 402f, 160f));
            string zone = player != null ? WorldMap.ZoneNameAt(player.Position) : "";
            int risk = player != null ? WorldMap.RiskAt(player.Position) : 1;
            GUILayout.Label("Día " + snapshot.day + " · " + zone + " · Riesgo " + risk +
                " · Jugadores " + snapshot.players.Count + "/" + NetworkGame.MaxPlayers, labelStyle);
            if (player != null)
            {
                Bar("Vida", player.health, new Color(0.35f, 0.85f, 0.35f));
                Bar("Hambre", player.hunger, new Color(0.95f, 0.62f, 0.20f));
                Bar("Sed", player.thirst, new Color(0.30f, 0.60f, 0.95f));
                Bar("Energía", player.energy, new Color(0.95f, 0.88f, 0.30f));
                GUILayout.Label("Arma: " + Weapons.Name(player.weapon) +
                    " · Munición: " + player.inventory[(int)ResourceType.Municion] +
                    " · Peso: " + ResourcesInfo.InventoryWeight(player.inventory).ToString("0.0") +
                    "/" + ResourcesInfo.CapacityForBackpack(player.backpackLevel).ToString("0") + " kg", smallStyle);
                if (!player.alive) GUILayout.Label("Has caído... reapareces en unos segundos.", labelStyle);
            }
            GUILayout.EndArea();

            GUI.Box(new Rect(14f, Screen.height - 92f, 760f, 78f), "");
            GUILayout.BeginArea(new Rect(28f, Screen.height - 82f, 732f, 62f));
            GUILayout.Label(snapshot.message, labelStyle);
            GUILayout.Label("WASD moverse · Shift correr · Ratón cámara · Clic disparar (¡hace ruido!) · " +
                "Clic derecho melee · F saquear/reclutar · I inventario · B asentamiento · T huerto · " +
                "V muros · R almacén · Q botiquín · E comer · X beber · 1/2/3 armas", smallStyle);
            GUILayout.EndArea();
        }

        private void Bar(string label, float value, Color color)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, smallStyle, GUILayout.Width(62f));
            Rect rect = GUILayoutUtility.GetRect(240f, 14f);
            GUI.Box(rect, "");
            Color old = GUI.color;
            GUI.color = color;
            GUI.Box(new Rect(rect.x + 2f, rect.y + 2f,
                (rect.width - 4f) * Mathf.Clamp01(value / 100f), rect.height - 4f), "");
            GUI.color = old;
            GUILayout.Label(Mathf.RoundToInt(value).ToString(), smallStyle, GUILayout.Width(36f));
            GUILayout.EndHorizontal();
        }

        private void DrawInventory()
        {
            PlayerState player = game.LocalPlayer;
            if (player == null) return;
            float width = 560f;
            Rect box = new Rect((Screen.width - width) / 2f, 90f, width, 520f);
            GUI.Box(box, "");
            GUILayout.BeginArea(new Rect(box.x + 26f, box.y + 20f, width - 52f, 480f));
            GUILayout.Label("INVENTARIO", titleStyle);
            GUILayout.Label(ResourcesInfo.BackpackName(player.backpackLevel) + " · Peso " +
                ResourcesInfo.InventoryWeight(player.inventory).ToString("0.0") + " / " +
                ResourcesInfo.CapacityForBackpack(player.backpackLevel).ToString("0") + " kg", labelStyle);
            GUILayout.Label("Encuentra mochilas mejores saqueando pueblos y derrotando jefes " +
                "para llevar más peso.", smallStyle);
            GUILayout.Space(10f);
            for (int i = 0; i < ResourcesInfo.Count; i++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(ResourcesInfo.Names[i], labelStyle, GUILayout.Width(150f));
                GUILayout.Label("x" + player.inventory[i], labelStyle, GUILayout.Width(70f));
                GUILayout.Label((player.inventory[i] * ResourcesInfo.Weights[i]).ToString("0.0") + " kg",
                    smallStyle, GUILayout.Width(90f));
                if (i == (int)ResourceType.Botiquin && GUILayout.Button("Usar (Q)"))
                    game.QueueAction("medkit");
                if (i == (int)ResourceType.Comida && GUILayout.Button("Comer (E)"))
                    game.QueueAction("eat");
                if (i == (int)ResourceType.Agua && GUILayout.Button("Beber (X)"))
                    game.QueueAction("drink");
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(12f);
            GUILayout.Label("Armas: 1 Pistola · 2 Rifle · 3 Bate. Disparar atrae zombis por el ruido.", smallStyle);
            GUILayout.Label("Construcción: B asentamiento (20 madera) · T huerto (10 madera + 1 semillas) · " +
                "V muros · R almacén.", smallStyle);
            if (GUILayout.Button("Cerrar inventario (I)", GUILayout.Height(36f)))
                game.InventoryOpen = false;
            GUILayout.EndArea();
        }
    }
}
