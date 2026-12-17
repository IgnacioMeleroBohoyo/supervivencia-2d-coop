using System;
using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace Supervivencia
{
    public enum GameMode { Menu, Solo, Host, Client }

    /// <summary>
    /// Red y partida. El anfitrión simula el mundo (host autoritativo) y los
    /// clientes envían su input y reciben instantáneas del estado.
    /// Transporte: Unity Transport (UDP) por IP directa, sin servicios de
    /// pago. Máximo 8 jugadores contando al anfitrión.
    /// Nota: se usa Unity Transport directamente en vez de Netcode for
    /// GameObjects porque todo el mundo y las entidades se generan por
    /// código (primitivas) y Netcode exige prefabs de red creados en el
    /// editor; el paquete de Netcode queda en el manifest por si en el
    /// futuro se migran las entidades a prefabs.
    /// </summary>
    public class NetworkGame : MonoBehaviour
    {
        public const int MaxPlayers = 8;
        public const ushort DefaultPort = 7777;

        public GameMode Mode { get; private set; }
        public WorldSnapshot Snapshot { get; private set; }
        public int LocalPlayerId { get; private set; }
        public string StatusMessage { get; private set; }
        public bool InventoryOpen { get; set; }

        private HostSimulation simulation;
        private EntityViews views;
        private ThirdPersonCamera thirdPersonCamera;
        private Light sun;

        private NetworkDriver driver;
        private NetworkPipeline reliablePipeline;
        private NetworkConnection clientConnection;
        private readonly Dictionary<NetworkConnection, int> clientPlayers =
            new Dictionary<NetworkConnection, int>();
        private bool driverCreated;
        private float snapshotTimer;
        private float inputTimer;
        private string pendingAction = "";
        private string localName = "Ignacio";

        public void Initialize(ThirdPersonCamera cameraRig, Light sunLight)
        {
            thirdPersonCamera = cameraRig;
            sun = sunLight;
            Mode = GameMode.Menu;
            StatusMessage = "Elige jugar solo, crear partida o unirte por IP.";
            GameObject worldRoot = new GameObject("Mundo");
            WorldGenerator.Generate(worldRoot.transform);
            views = new EntityViews(transform);
            Snapshot = new WorldSnapshot();
        }

        public void StartSolo(string playerName)
        {
            localName = CleanName(playerName);
            simulation = new HostSimulation();
            PlayerState player = simulation.AddPlayer(localName);
            LocalPlayerId = player.id;
            Mode = GameMode.Solo;
            StatusMessage = "Partida en solitario. Encuentra a tu hijo.";
            LockCursor(true);
        }

        public void StartHost(string playerName, ushort port)
        {
            localName = CleanName(playerName);
            simulation = new HostSimulation();
            PlayerState player = simulation.AddPlayer(localName);
            LocalPlayerId = player.id;

            driver = NetworkDriver.Create();
            driverCreated = true;
            reliablePipeline = driver.CreatePipeline(
                typeof(ReliableSequencedPipelineStage),
                typeof(FragmentationPipelineStage));
            NetworkEndPoint endpoint = NetworkEndPoint.AnyIpv4;
            endpoint.Port = port;
            if (driver.Bind(endpoint) != 0 || driver.Listen() != 0)
            {
                StatusMessage = "No se pudo abrir el puerto " + port + ". ¿Está en uso o bloqueado por el firewall?";
                DisposeDriver();
                Mode = GameMode.Menu;
                return;
            }
            Mode = GameMode.Host;
            StatusMessage = "Partida creada en el puerto " + port +
                ". Pasa tu IP a tus amigos (máximo " + MaxPlayers + " jugadores).";
            LockCursor(true);
        }

        public void StartClient(string playerName, string ip, ushort port)
        {
            localName = CleanName(playerName);
            driver = NetworkDriver.Create();
            driverCreated = true;
            reliablePipeline = driver.CreatePipeline(
                typeof(ReliableSequencedPipelineStage),
                typeof(FragmentationPipelineStage));
            NetworkEndPoint endpoint;
            try { endpoint = NetworkEndPoint.Parse(ip.Trim(), port); }
            catch (Exception)
            {
                StatusMessage = "IP no válida: " + ip;
                DisposeDriver();
                return;
            }
            clientConnection = driver.Connect(endpoint);
            Mode = GameMode.Client;
            StatusMessage = "Conectando con " + ip + ":" + port + " ...";
            LockCursor(true);
        }

        public void QueueAction(string action) { pendingAction = action; }

        public PlayerState LocalPlayer
        {
            get
            {
                if (Snapshot == null) return null;
                foreach (PlayerState player in Snapshot.players)
                    if (player.id == LocalPlayerId) return player;
                return null;
            }
        }

        private void Update()
        {
            if (Mode == GameMode.Menu) return;

            InputState input = PlayerInput.Collect(thirdPersonCamera, localName);
            if (!string.IsNullOrEmpty(pendingAction))
            {
                input.action = pendingAction;
                pendingAction = "";
            }

            if (Mode == GameMode.Solo || Mode == GameMode.Host)
            {
                simulation.SetInput(LocalPlayerId, input);
                if (Mode == GameMode.Host) PumpNetwork();
                simulation.Tick(Time.deltaTime);
                Snapshot = simulation.Snapshot;
                if (Mode == GameMode.Host)
                {
                    snapshotTimer -= Time.deltaTime;
                    if (snapshotTimer <= 0f)
                    {
                        snapshotTimer = 0.07f;
                        BroadcastSnapshot();
                    }
                }
            }
            else if (Mode == GameMode.Client)
            {
                PumpNetwork();
                inputTimer -= Time.deltaTime;
                if ((inputTimer <= 0f || !string.IsNullOrEmpty(input.action)) && clientConnection.IsCreated &&
                    driver.GetConnectionState(clientConnection) == NetworkConnection.State.Connected)
                {
                    inputTimer = 0.05f;
                    SendMessage(clientConnection, new NetMessage { kind = "input", input = input });
                }
            }

            views.Sync(Snapshot, Time.deltaTime);
            UpdateSun();
            PlayerState local = LocalPlayer;
            if (local != null && thirdPersonCamera != null)
                thirdPersonCamera.Follow(local.Position);
            if (Input.GetKeyDown(KeyCode.I)) InventoryOpen = !InventoryOpen;
            if (Input.GetKeyDown(KeyCode.Escape)) InventoryOpen = false;
            LockCursor(!InventoryOpen);
        }

        private void PumpNetwork()
        {
            if (!driverCreated) return;
            driver.ScheduleUpdate().Complete();

            if (Mode == GameMode.Host)
            {
                NetworkConnection connection;
                while ((connection = driver.Accept()) != default(NetworkConnection))
                {
                    if (simulation.Snapshot.players.Count >= MaxPlayers)
                    {
                        driver.Disconnect(connection);
                        StatusMessage = "Partida llena (máximo " + MaxPlayers + " jugadores).";
                        continue;
                    }
                    clientPlayers[connection] = -1;
                }
                List<NetworkConnection> disconnected = new List<NetworkConnection>();
                foreach (NetworkConnection connectionKey in new List<NetworkConnection>(clientPlayers.Keys))
                {
                    KeyValuePair<NetworkConnection, int> pair =
                        new KeyValuePair<NetworkConnection, int>(connectionKey, clientPlayers[connectionKey]);
                    NetworkEvent.Type eventType;
                    DataStreamReader reader;
                    while ((eventType = driver.PopEventForConnection(pair.Key, out reader)) != NetworkEvent.Type.Empty)
                    {
                        if (eventType == NetworkEvent.Type.Data)
                        {
                            NetMessage message = ReadMessage(reader);
                            if (message == null) continue;
                            if (message.kind == "join" && pair.Value < 0)
                            {
                                PlayerState player = simulation.AddPlayer(CleanName(
                                    message.input != null ? message.input.name : "Jugador"));
                                clientPlayers[pair.Key] = player.id;
                                SendMessage(pair.Key, new NetMessage { kind = "welcome", playerId = player.id });
                                StatusMessage = player.name + " se ha unido. Jugadores: " +
                                    simulation.Snapshot.players.Count + "/" + MaxPlayers;
                            }
                            else if (message.kind == "input" && pair.Value > 0)
                            {
                                simulation.SetInput(pair.Value, message.input);
                            }
                        }
                        else if (eventType == NetworkEvent.Type.Disconnect)
                        {
                            disconnected.Add(pair.Key);
                        }
                    }
                }
                foreach (NetworkConnection connection in disconnected)
                {
                    int playerId;
                    if (clientPlayers.TryGetValue(connection, out playerId) && playerId > 0)
                        simulation.RemovePlayer(playerId);
                    clientPlayers.Remove(connection);
                }
            }
            else if (Mode == GameMode.Client && clientConnection.IsCreated)
            {
                NetworkEvent.Type eventType;
                DataStreamReader reader;
                while ((eventType = driver.PopEventForConnection(clientConnection, out reader)) != NetworkEvent.Type.Empty)
                {
                    if (eventType == NetworkEvent.Type.Connect)
                    {
                        StatusMessage = "Conectado. Entrando en la partida...";
                        SendMessage(clientConnection, new NetMessage
                        {
                            kind = "join",
                            input = new InputState { name = localName }
                        });
                    }
                    else if (eventType == NetworkEvent.Type.Data)
                    {
                        NetMessage message = ReadMessage(reader);
                        if (message == null) continue;
                        if (message.kind == "welcome")
                        {
                            LocalPlayerId = message.playerId;
                            StatusMessage = "Dentro de la partida. Encuentra a tu hijo.";
                        }
                        else if (message.kind == "snapshot" && message.snapshot != null)
                        {
                            Snapshot = message.snapshot;
                        }
                    }
                    else if (eventType == NetworkEvent.Type.Disconnect)
                    {
                        StatusMessage = "Desconectado del anfitrión.";
                        Mode = GameMode.Menu;
                        LockCursor(false);
                    }
                }
            }
        }

        private void BroadcastSnapshot()
        {
            NetMessage message = new NetMessage { kind = "snapshot", snapshot = simulation.Snapshot };
            foreach (KeyValuePair<NetworkConnection, int> pair in clientPlayers)
                if (pair.Value > 0) SendMessage(pair.Key, message);
        }

        private void SendMessage(NetworkConnection connection, NetMessage message)
        {
            if (!driverCreated || !connection.IsCreated) return;
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(message));
            DataStreamWriter writer;
            int status = driver.BeginSend(reliablePipeline, connection, out writer, bytes.Length);
            if (status != 0) return;
            using (NativeArray<byte> data = new NativeArray<byte>(bytes, Allocator.Temp))
            {
                writer.WriteBytes(data);
            }
            driver.EndSend(writer);
        }

        private NetMessage ReadMessage(DataStreamReader reader)
        {
            int length = reader.Length;
            if (length <= 0) return null;
            using (NativeArray<byte> data = new NativeArray<byte>(length, Allocator.Temp))
            {
                reader.ReadBytes(data);
                string json = Encoding.UTF8.GetString(data.ToArray());
                try { return JsonUtility.FromJson<NetMessage>(json); }
                catch (Exception) { return null; }
            }
        }

        private void UpdateSun()
        {
            if (sun == null || Snapshot == null) return;
            float angle = (Snapshot.dayTime - 0.25f) * 360f;
            sun.transform.rotation = Quaternion.Euler(angle, -35f, 0f);
            bool night = Snapshot.dayTime > 0.72f || Snapshot.dayTime < 0.22f;
            sun.intensity = night ? 0.18f : 1.15f;
            sun.color = night ? new Color(0.55f, 0.65f, 0.95f) : new Color(1f, 0.95f, 0.85f);
            RenderSettings.ambientLight = night
                ? new Color(0.16f, 0.19f, 0.28f)
                : new Color(0.55f, 0.58f, 0.55f);
            Camera cam = Camera.main;
            if (cam != null)
                cam.backgroundColor = night ? new Color(0.03f, 0.05f, 0.12f) : new Color(0.55f, 0.75f, 0.92f);
        }

        private string CleanName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Jugador";
            name = name.Trim();
            return name.Length > 20 ? name.Substring(0, 20) : name;
        }

        private void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void DisposeDriver()
        {
            if (driverCreated)
            {
                driver.Dispose();
                driverCreated = false;
            }
        }

        private void OnDestroy() { DisposeDriver(); }
    }
}
