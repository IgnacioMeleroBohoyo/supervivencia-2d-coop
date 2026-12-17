using System.Collections.Generic;
using UnityEngine;

namespace Supervivencia
{
    /// <summary>
    /// Simulación autoritativa del anfitrión: jugadores, zombis por zonas,
    /// saqueadores, supervivientes, asentamientos, loot e historia del hijo.
    /// En solitario también corre esta simulación en local.
    /// </summary>
    public class HostSimulation
    {
        public WorldSnapshot Snapshot { get; private set; }
        private readonly Dictionary<int, InputState> inputs = new Dictionary<int, InputState>();
        private readonly HashSet<string> exploredChunks = new HashSet<string>();
        private int nextId = 100;
        private float elapsed;

        private static readonly string[] SurvivorNames =
            { "Lucía", "Marco", "Elena", "Hugo", "Carmen", "Raúl", "Nora", "Iván", "Sara", "Diego" };

        public HostSimulation()
        {
            Snapshot = new WorldSnapshot { day = 1, dayTime = 0.32f };
            // El hijo está en un lugar aleatorio y lejano, SIN marcador ni indicaciones.
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(1300f, 1900f);
            Vector3 sonPos = WorldMap.Spawn + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance * 0.72f);
            sonPos.x = Mathf.Clamp(sonPos.x, -WorldMap.Width / 2f + 80f, WorldMap.Width / 2f - 80f);
            sonPos.z = Mathf.Clamp(sonPos.z, -WorldMap.Depth / 2f + 80f, WorldMap.Depth / 2f - 80f);
            Snapshot.son = new EntityState
            {
                id = NextId(), kind = "son", name = "Hijo",
                x = sonPos.x, z = sonPos.z, health = 100f, maxHealth = 100f, state = "perdido"
            };
            // Jefes fijos en las zonas de alto riesgo.
            SpawnZombie("jefe", TownPos(4) + new Vector3(40f, 0f, 20f));
            SpawnZombie("jefe", TownPos(3) + new Vector3(-60f, 0f, 45f));
            SpawnZombie("tanque", TownPos(4) + new Vector3(-70f, 0f, -30f));
            Snapshot.message = "Encuentra a tu hijo. No hay marcador: explora, saquea y sobrevive.";
        }

        private int NextId() { return nextId++; }
        private Vector3 TownPos(int index)
        {
            return new Vector3(WorldMap.Towns[index].center.x, 0f, WorldMap.Towns[index].center.y);
        }

        public PlayerState AddPlayer(string name)
        {
            PlayerState player = new PlayerState
            {
                id = NextId(),
                name = string.IsNullOrWhiteSpace(name) ? "Jugador" : name.Trim(),
                x = WorldMap.Spawn.x + Random.Range(-6f, 6f),
                z = WorldMap.Spawn.z + Random.Range(-6f, 6f)
            };
            player.inventory[(int)ResourceType.Comida] = 2;
            player.inventory[(int)ResourceType.Agua] = 2;
            player.inventory[(int)ResourceType.Municion] = 24;
            player.inventory[(int)ResourceType.Botiquin] = 1;
            player.inventory[(int)ResourceType.Semillas] = 2;
            Snapshot.players.Add(player);
            inputs[player.id] = new InputState { name = player.name };
            return player;
        }

        public void RemovePlayer(int playerId)
        {
            Snapshot.players.RemoveAll(p => p.id == playerId);
            inputs.Remove(playerId);
        }

        public void SetInput(int playerId, InputState input)
        {
            if (input != null) inputs[playerId] = input;
        }

        public void Tick(float dt)
        {
            elapsed += dt;
            Snapshot.dayTime += dt / 600f; // un día completo cada 10 minutos
            if (Snapshot.dayTime >= 1f) { Snapshot.dayTime -= 1f; Snapshot.day++; }
            bool night = Snapshot.dayTime > 0.72f || Snapshot.dayTime < 0.22f;

            foreach (PlayerState player in Snapshot.players) TickPlayer(player, dt);
            ExploreChunks();
            ZombieAI.Tick(this, dt, night);
            LooterAI.Tick(this, dt);
            SurvivorAI.Tick(this, dt);
            SettlementLogic.Tick(this, dt);
            StoryLogic.Tick(this, dt);
            CleanupFarEntities();
        }

        private void TickPlayer(PlayerState player, float dt)
        {
            InputState input;
            if (!inputs.TryGetValue(player.id, out input)) input = new InputState();
            if (!player.alive)
            {
                player.respawnTimer -= dt;
                if (player.respawnTimer <= 0f)
                {
                    player.alive = true;
                    player.health = 55f; player.hunger = Mathf.Max(player.hunger, 55f);
                    player.thirst = Mathf.Max(player.thirst, 55f);
                    Vector3 respawn = Snapshot.settlements.Count > 0
                        ? Snapshot.settlements[0].Position : WorldMap.Spawn;
                    player.x = respawn.x; player.z = respawn.z;
                }
                return;
            }

            player.yaw = input.yaw;
            Vector3 forward = new Vector3(Mathf.Sin(input.yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(input.yaw * Mathf.Deg2Rad));
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            Vector3 move = right * input.moveX + forward * input.moveZ;
            bool running = input.run && player.energy > 2f && move.sqrMagnitude > 0.01f;
            float speed = running ? 8.2f : 5.0f;
            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                player.x = Mathf.Clamp(player.x + move.x * speed * dt, -WorldMap.Width / 2f + 10f, WorldMap.Width / 2f - 10f);
                player.z = Mathf.Clamp(player.z + move.z * speed * dt, -WorldMap.Depth / 2f + 10f, WorldMap.Depth / 2f - 10f);
                player.energy = Mathf.Clamp(player.energy + (running ? -7f : 3.5f) * dt, 0f, 100f);
            }
            else player.energy = Mathf.Clamp(player.energy + 5f * dt, 0f, 100f);

            player.hunger = Mathf.Clamp(player.hunger - dt * 0.16f, 0f, 100f);
            player.thirst = Mathf.Clamp(player.thirst - dt * 0.22f, 0f, 100f);
            if (player.hunger <= 0f || player.thirst <= 0f) player.health -= dt * 1.6f;
            if (player.health <= 0f)
            {
                player.alive = false;
                player.respawnTimer = 6f;
                Snapshot.message = player.name + " ha caído. Reaparecerá en el asentamiento o en el accidente.";
                return;
            }

            player.shootCooldown -= dt;
            if (input.shoot) Weapons.Fire(this, player);
            if (input.melee) Weapons.Melee(this, player);
            if (!string.IsNullOrEmpty(input.action))
            {
                InventoryActions.DoAction(this, player, input.action);
                input.action = "";
            }
        }

        /// <summary>
        /// Sin oleadas: los infectados ya viven en el mundo. Al entrar en un
        /// trozo nuevo del mapa se puebla según el riesgo de la zona.
        /// </summary>
        private void ExploreChunks()
        {
            foreach (PlayerState player in Snapshot.players)
            {
                string key = Mathf.FloorToInt(player.x / 260f) + ":" + Mathf.FloorToInt(player.z / 260f);
                if (exploredChunks.Contains(key)) continue;
                exploredChunks.Add(key);
                int risk = WorldMap.RiskAt(player.Position);
                int zombies = risk * 3 + Random.Range(0, 5);
                for (int i = 0; i < zombies; i++)
                {
                    Vector3 pos = RandomAround(player.Position, 180f, 420f);
                    if (Vector3.Distance(pos, player.Position) < 110f) continue;
                    SpawnZombie(ZombieAI.TypeForRisk(WorldMap.RiskAt(pos)), pos);
                }
                if (risk >= 2 && Random.value < 0.55f)
                    SpawnLooter(RandomAround(player.Position, 160f, 340f));
                if (Random.value < 0.45f)
                    SpawnSurvivor(RandomAround(player.Position, 120f, 300f));
                for (int i = 0; i < 4; i++)
                    SpawnRandomLoot(RandomAround(player.Position, 40f, 300f));
                if (risk >= 4 && Random.value < 0.22f)
                    SpawnZombie("tanque", RandomAround(player.Position, 240f, 420f));
                if (risk >= 5 && Random.value < 0.10f)
                    SpawnZombie("jefe", RandomAround(player.Position, 300f, 480f));
            }
        }

        public Vector3 RandomAround(Vector3 center, float minDistance, float maxDistance)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(minDistance, maxDistance);
            return new Vector3(
                Mathf.Clamp(center.x + Mathf.Cos(angle) * distance, -WorldMap.Width / 2f + 20f, WorldMap.Width / 2f - 20f),
                0f,
                Mathf.Clamp(center.z + Mathf.Sin(angle) * distance, -WorldMap.Depth / 2f + 20f, WorldMap.Depth / 2f - 20f));
        }

        public EntityState SpawnZombie(string type, Vector3 pos)
        {
            float health = ZombieAI.HealthFor(type);
            EntityState zombie = new EntityState
            {
                id = NextId(), kind = "zombie", type = type,
                x = pos.x, z = pos.z, yaw = Random.Range(0f, 360f),
                health = health, maxHealth = health, state = "vagando",
                wanderYaw = Random.Range(0f, 360f)
            };
            Snapshot.zombies.Add(zombie);
            return zombie;
        }

        public void SpawnLooter(Vector3 pos)
        {
            Snapshot.looters.Add(new EntityState
            {
                id = NextId(), kind = "looter", name = "Saqueador",
                x = pos.x, z = pos.z, health = 95f, maxHealth = 95f,
                state = "patrullando", wanderYaw = Random.Range(0f, 360f)
            });
        }

        public void SpawnSurvivor(Vector3 pos)
        {
            Snapshot.survivors.Add(new EntityState
            {
                id = NextId(), kind = "survivor",
                name = SurvivorNames[Random.Range(0, SurvivorNames.Length)],
                x = pos.x, z = pos.z, health = 100f, maxHealth = 100f, state = "libre"
            });
        }

        public void SpawnLoot(string type, Vector3 pos, int amount)
        {
            Snapshot.loots.Add(new EntityState
            {
                id = NextId(), kind = "loot", type = type, name = type,
                x = pos.x, z = pos.z, amount = amount, health = 1f, maxHealth = 1f
            });
        }

        public void SpawnRandomLoot(Vector3 pos)
        {
            int roll = Random.Range(0, 100);
            if (roll < 8) SpawnLoot("Mochila", pos, Random.Range(1, 4));
            else if (roll < 24) SpawnLoot("Comida", pos, Random.Range(1, 4));
            else if (roll < 38) SpawnLoot("Agua", pos, Random.Range(1, 4));
            else if (roll < 52) SpawnLoot("Munición", pos, Random.Range(6, 20));
            else if (roll < 62) SpawnLoot("Botiquín", pos, 1);
            else if (roll < 72) SpawnLoot("Metal", pos, Random.Range(2, 6));
            else if (roll < 80) SpawnLoot("Piedra", pos, Random.Range(2, 6));
            else if (roll < 88) SpawnLoot("Tela", pos, Random.Range(1, 4));
            else if (roll < 95) SpawnLoot("Semillas", pos, Random.Range(1, 4));
            else SpawnLoot("Combustible", pos, Random.Range(1, 3));
        }

        public SettlementState CreateSettlement(Vector3 pos)
        {
            SettlementState settlement = new SettlementState
            {
                id = NextId(), x = pos.x, z = pos.z, wallLevel = 1, gardens = 0
            };
            Snapshot.settlements.Add(settlement);
            return settlement;
        }

        public PlayerState NearestPlayer(Vector3 pos, float maxDistance)
        {
            PlayerState best = null;
            float bestDistance = maxDistance;
            foreach (PlayerState player in Snapshot.players)
            {
                if (!player.alive) continue;
                float d = Vector3.Distance(pos, player.Position);
                if (d < bestDistance) { bestDistance = d; best = player; }
            }
            return best;
        }

        public void DamageZombie(EntityState zombie, float damage)
        {
            zombie.health -= damage;
            if (zombie.health <= 0f)
            {
                Snapshot.zombies.Remove(zombie);
                if (Random.value < 0.35f) SpawnRandomLoot(zombie.Position);
                if (zombie.type == "jefe")
                {
                    Snapshot.message = "¡Habéis derrotado a un jefe mutante!";
                    SpawnLoot("Mochila", zombie.Position, 3);
                    SpawnLoot("Munición", zombie.Position + new Vector3(2f, 0f, 0f), 40);
                }
            }
        }

        public void DamageLooter(EntityState looter, float damage)
        {
            looter.health -= damage;
            if (looter.health <= 0f)
            {
                Snapshot.looters.Remove(looter);
                SpawnLoot("Munición", looter.Position, Random.Range(8, 22));
                if (Random.value < 0.5f) SpawnLoot("Comida", looter.Position + new Vector3(1.5f, 0f, 0f), 2);
            }
        }

        private void CleanupFarEntities()
        {
            // Rendimiento: fuera entidades muy lejos de todos los jugadores
            // (excepto jefes, supervivientes reclutados y el hijo).
            Snapshot.zombies.RemoveAll(z => z.type != "jefe" && NearestPlayer(z.Position, 900f) == null);
            Snapshot.looters.RemoveAll(l => NearestPlayer(l.Position, 900f) == null);
            Snapshot.loots.RemoveAll(l => NearestPlayer(l.Position, 1100f) == null);
        }
    }
}
