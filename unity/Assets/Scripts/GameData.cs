using System;
using System.Collections.Generic;
using UnityEngine;

namespace Supervivencia
{
    /// <summary>Tipos de recursos que puede llevar el jugador.</summary>
    public enum ResourceType
    {
        Madera = 0, Piedra = 1, Metal = 2, Comida = 3, Agua = 4,
        Municion = 5, Botiquin = 6, Semillas = 7, Tela = 8, Combustible = 9
    }

    public static class ResourcesInfo
    {
        public static readonly string[] Names =
        {
            "Madera", "Piedra", "Metal", "Comida", "Agua",
            "Munición", "Botiquín", "Semillas", "Tela", "Combustible"
        };

        // Peso por unidad. El inventario tiene un tope y las mochilas lo amplían.
        public static readonly float[] Weights =
        {
            1.0f, 1.5f, 1.2f, 0.5f, 0.7f,
            0.05f, 0.4f, 0.1f, 0.3f, 1.4f
        };

        public const int Count = 10;

        public static int[] EmptyInventory() { return new int[Count]; }

        public static float InventoryWeight(int[] inventory)
        {
            float total = 0f;
            if (inventory == null) return total;
            for (int i = 0; i < Count && i < inventory.Length; i++)
                total += inventory[i] * Weights[i];
            return total;
        }

        /// <summary>Capacidad según nivel de mochila: 0 = bolsillos, 1..3 = mochilas mejores.</summary>
        public static float CapacityForBackpack(int backpackLevel)
        {
            switch (backpackLevel)
            {
                case 1: return 45f;
                case 2: return 70f;
                case 3: return 100f;
                default: return 25f;
            }
        }

        public static string BackpackName(int level)
        {
            switch (level)
            {
                case 1: return "Mochila pequeña";
                case 2: return "Mochila de senderismo";
                case 3: return "Mochila militar";
                default: return "Sin mochila";
            }
        }
    }

    [Serializable]
    public class PlayerState
    {
        public int id;
        public string name = "Jugador";
        public float x; public float z; public float yaw;
        public float health = 100f; public float hunger = 100f;
        public float thirst = 100f; public float energy = 100f;
        public bool alive = true;
        public int[] inventory = ResourcesInfo.EmptyInventory();
        public int backpackLevel;
        public int weapon; // 0 pistola, 1 rifle, 2 cuerpo a cuerpo
        public float shootCooldown;
        public float respawnTimer;
        public Vector3 Position { get { return new Vector3(x, 0f, z); } }
    }

    [Serializable]
    public class EntityState
    {
        public int id;
        public string kind = "";   // zombie, looter, survivor, son, loot
        public string type = "";   // tipo de zombi o de recurso
        public string name = "";
        public float x; public float z; public float yaw;
        public float health = 100f; public float maxHealth = 100f;
        public string state = "";  // libre, siguiendo, base, investigando...
        public int amount = 1;
        public int leaderId;
        public float attackCooldown;
        public float wanderYaw;
        public float investigateX; public float investigateZ; public float investigateTimer;
        public Vector3 Position { get { return new Vector3(x, 0f, z); } }
    }

    [Serializable]
    public class SettlementState
    {
        public int id;
        public float x; public float z;
        public int wallLevel = 1;
        public int gardens;
        public int[] storage = ResourcesInfo.EmptyInventory();
        public float productionTimer;
        public Vector3 Position { get { return new Vector3(x, 0f, z); } }
    }

    [Serializable]
    public class WorldSnapshot
    {
        public int day = 1;
        public float dayTime; // 0..1, 0.25 amanecer, 0.75 atardecer aprox.
        public bool sonRescued;
        public string message = "";
        public List<PlayerState> players = new List<PlayerState>();
        public List<EntityState> zombies = new List<EntityState>();
        public List<EntityState> looters = new List<EntityState>();
        public List<EntityState> survivors = new List<EntityState>();
        public List<EntityState> loots = new List<EntityState>();
        public List<SettlementState> settlements = new List<SettlementState>();
        public EntityState son;
    }

    [Serializable]
    public class InputState
    {
        public string name = "Jugador";
        public float moveX; public float moveZ; // relativo a la cámara
        public float yaw;                      // dirección a la que mira la cámara
        public bool run;
        public bool shoot;
        public bool melee;
        public string action = ""; // interact, settlement, garden, walls, storage, medkit, eat, drink, weapon0...
    }

    [Serializable]
    public class NetMessage
    {
        public string kind = ""; // join, welcome, input, snapshot
        public int playerId;
        public InputState input;
        public WorldSnapshot snapshot;
    }

    /// <summary>Pueblos y zonas del mapa. Compartido por generación visual y simulación.</summary>
    public class TownInfo
    {
        public string name; public Vector2 center; public float radius; public int risk; // 1..5
        public TownInfo(string name, float x, float z, float radius, int risk)
        {
            this.name = name; center = new Vector2(x, z); this.radius = radius; this.risk = risk;
        }
    }

    public static class WorldMap
    {
        public const float Width = 2400f;
        public const float Depth = 1800f;
        public static readonly Vector3 Spawn = new Vector3(-950f, 0f, 0f);

        public static readonly TownInfo[] Towns =
        {
            new TownInfo("Aldea del Accidente", -760f, 120f, 150f, 1),
            new TownInfo("Villanueva", -380f, -420f, 190f, 2),
            new TownInfo("Puerto Seco", -80f, 430f, 210f, 3),
            new TownInfo("Ciudad Gris", 420f, -180f, 300f, 4),
            new TownInfo("Hospital y Base Militar", 860f, 380f, 260f, 5),
        };

        public static int RiskAt(Vector3 pos)
        {
            int risk = 1;
            foreach (TownInfo town in Towns)
            {
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), town.center);
                if (d < town.radius) risk = Mathf.Max(risk, town.risk);
            }
            float fromSpawn = Vector3.Distance(pos, Spawn);
            if (fromSpawn > 1500f) risk = Mathf.Max(risk, 4);
            else if (fromSpawn > 1000f) risk = Mathf.Max(risk, 3);
            else if (fromSpawn > 550f) risk = Mathf.Max(risk, 2);
            return risk;
        }

        public static string ZoneNameAt(Vector3 pos)
        {
            foreach (TownInfo town in Towns)
            {
                if (Vector2.Distance(new Vector2(pos.x, pos.z), town.center) < town.radius)
                    return town.name;
            }
            return "Campo y bosque";
        }
    }
}
