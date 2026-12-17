using UnityEngine;

namespace Supervivencia
{
    /// <summary>Supervivientes rescatados: siguen, se instalan, cultivan y defienden.</summary>
    public static class SurvivorAI
    {
        public static void Tick(HostSimulation sim, float dt)
        {
            foreach (EntityState survivor in sim.Snapshot.survivors)
            {
                survivor.attackCooldown -= dt;
                if (survivor.state == "siguiendo")
                {
                    SettlementState settlement = NearestSettlement(sim, survivor.Position, 34f);
                    if (settlement != null)
                    {
                        survivor.state = "base";
                        sim.Snapshot.message = survivor.name + " se instala en el asentamiento.";
                        continue;
                    }
                    PlayerState leader = null;
                    foreach (PlayerState player in sim.Snapshot.players)
                        if (player.id == survivor.leaderId) leader = player;
                    if (leader != null) MoveTowards(survivor, leader.Position, 6.2f, dt, 5f);
                }
                else if (survivor.state == "base")
                {
                    SettlementState settlement = NearestSettlement(sim, survivor.Position, 90f);
                    if (settlement == null) { survivor.state = "libre"; continue; }
                    Vector3 workSpot = settlement.Position + new Vector3(
                        ((survivor.id * 37) % 17) - 8f, 0f, 9f + ((survivor.id * 13) % 9));
                    MoveTowards(survivor, workSpot, 3.6f, dt, 2.5f);
                    // Defender el asentamiento
                    if (survivor.attackCooldown <= 0f)
                    {
                        foreach (EntityState zombie in sim.Snapshot.zombies.ToArray())
                        {
                            if (Vector3.Distance(zombie.Position, survivor.Position) < 55f)
                            {
                                survivor.attackCooldown = 1.5f;
                                survivor.yaw = Mathf.Atan2(zombie.x - survivor.x, zombie.z - survivor.z) * Mathf.Rad2Deg;
                                sim.DamageZombie(zombie, 26f);
                                break;
                            }
                        }
                    }
                }
            }
        }

        private static SettlementState NearestSettlement(HostSimulation sim, Vector3 pos, float maxDistance)
        {
            SettlementState best = null; float bestDistance = maxDistance;
            foreach (SettlementState settlement in sim.Snapshot.settlements)
            {
                float d = Vector3.Distance(settlement.Position, pos);
                if (d < bestDistance) { bestDistance = d; best = settlement; }
            }
            return best;
        }

        private static void MoveTowards(EntityState entity, Vector3 target, float speed, float dt, float stopDistance)
        {
            Vector3 to = target - entity.Position;
            if (to.magnitude <= stopDistance) return;
            entity.x += to.normalized.x * speed * dt;
            entity.z += to.normalized.z * speed * dt;
            entity.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }
    }

    /// <summary>Producción del asentamiento: huertos, almacén y recursos con el tiempo.</summary>
    public static class SettlementLogic
    {
        public static void Tick(HostSimulation sim, float dt)
        {
            foreach (SettlementState settlement in sim.Snapshot.settlements)
            {
                int workers = 0;
                foreach (EntityState survivor in sim.Snapshot.survivors)
                    if (survivor.state == "base" &&
                        Vector3.Distance(survivor.Position, settlement.Position) < 90f) workers++;

                settlement.productionTimer += dt;
                if (settlement.productionTimer >= 45f)
                {
                    settlement.productionTimer = 0f;
                    if (workers > 0)
                    {
                        settlement.storage[(int)ResourceType.Madera] += workers * 3;
                        settlement.storage[(int)ResourceType.Comida] += workers;
                        settlement.storage[(int)ResourceType.Agua] += workers;
                    }
                    if (settlement.gardens > 0)
                    {
                        int harvest = settlement.gardens * (2 + workers);
                        settlement.storage[(int)ResourceType.Comida] += harvest;
                        settlement.storage[(int)ResourceType.Semillas] += settlement.gardens;
                        if (workers > 0)
                            sim.Snapshot.message = "Cosecha en el asentamiento: +" + harvest + " de comida al almacén.";
                    }
                }
            }
        }
    }

    /// <summary>Historia: encontrar al hijo sin marcador y llevarlo a salvo.</summary>
    public static class StoryLogic
    {
        public static void Tick(HostSimulation sim, float dt)
        {
            EntityState son = sim.Snapshot.son;
            if (son == null) return;
            if (!sim.Snapshot.sonRescued)
            {
                PlayerState rescuer = sim.NearestPlayer(son.Position, 7f);
                if (rescuer != null)
                {
                    sim.Snapshot.sonRescued = true;
                    son.state = "rescatado";
                    sim.Snapshot.message = "¡" + rescuer.name + " ha encontrado a tu hijo! " +
                        "Llevadlo a un asentamiento y seguid haciendo crecer la colonia.";
                }
                return;
            }
            // Tras el rescate se instala en el asentamiento más cercano o sigue a los jugadores.
            Vector3 target;
            if (sim.Snapshot.settlements.Count > 0)
            {
                SettlementState nearest = sim.Snapshot.settlements[0];
                float best = Vector3.Distance(son.Position, nearest.Position);
                foreach (SettlementState settlement in sim.Snapshot.settlements)
                {
                    float d = Vector3.Distance(son.Position, settlement.Position);
                    if (d < best) { best = d; nearest = settlement; }
                }
                target = nearest.Position;
                if (best < 12f) { son.state = "en la base"; return; }
            }
            else
            {
                PlayerState nearest = sim.NearestPlayer(son.Position, 10000f);
                if (nearest == null) return;
                target = nearest.Position;
                if (Vector3.Distance(son.Position, target) < 5f) return;
            }
            Vector3 to = target - son.Position;
            son.x += to.normalized.x * 5.6f * dt;
            son.z += to.normalized.z * 5.6f * dt;
            son.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }
    }
}
