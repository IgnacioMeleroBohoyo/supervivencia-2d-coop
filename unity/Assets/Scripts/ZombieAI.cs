using UnityEngine;

namespace Supervivencia
{
    /// <summary>Tipos de zombi mutante e IA que corre solo en el anfitrión.</summary>
    public static class ZombieAI
    {
        public static float HealthFor(string type)
        {
            switch (type)
            {
                case "corredor": return 55f;
                case "tanque": return 380f;
                case "escupidor": return 75f;
                case "explosivo": return 50f;
                case "sigiloso": return 95f;
                case "jefe": return 1100f;
                default: return 85f;
            }
        }

        private static float SpeedFor(string type)
        {
            switch (type)
            {
                case "corredor": return 6.4f;
                case "tanque": return 2.4f;
                case "escupidor": return 3.0f;
                case "explosivo": return 4.8f;
                case "sigiloso": return 5.4f;
                case "jefe": return 3.6f;
                default: return 3.4f;
            }
        }

        private static float DamageFor(string type)
        {
            switch (type)
            {
                case "corredor": return 7f;
                case "tanque": return 22f;
                case "escupidor": return 6f;
                case "explosivo": return 26f;
                case "sigiloso": return 14f;
                case "jefe": return 32f;
                default: return 9f;
            }
        }

        public static string TypeForRisk(int risk)
        {
            float roll = Random.value;
            if (risk >= 5 && roll < 0.06f) return "jefe";
            if (risk >= 4 && roll < 0.16f) return "tanque";
            if (risk >= 3 && roll < 0.30f) return "explosivo";
            if (risk >= 3 && roll < 0.44f) return "sigiloso";
            if (risk >= 2 && roll < 0.60f) return "escupidor";
            if (risk >= 2 && roll < 0.80f) return "corredor";
            return "normal";
        }

        /// <summary>El ruido de los disparos atrae a los zombis cercanos.</summary>
        public static void AlertByNoise(HostSimulation sim, Vector3 origin, float radius)
        {
            foreach (EntityState zombie in sim.Snapshot.zombies)
            {
                if (Vector3.Distance(zombie.Position, origin) <= radius)
                {
                    zombie.state = "investigando";
                    zombie.investigateX = origin.x;
                    zombie.investigateZ = origin.z;
                    zombie.investigateTimer = 14f;
                }
            }
        }

        public static void Tick(HostSimulation sim, float dt, bool night)
        {
            foreach (EntityState zombie in sim.Snapshot.zombies.ToArray())
            {
                zombie.attackCooldown -= dt;
                PlayerState target = sim.NearestPlayer(zombie.Position, zombie.type == "sigiloso" ? 95f : 75f);
                Vector3 destination;
                bool hasDestination = false;

                if (target != null)
                {
                    destination = target.Position;
                    hasDestination = true;
                    zombie.state = "cazando";
                }
                else if (zombie.state == "investigando" && zombie.investigateTimer > 0f)
                {
                    zombie.investigateTimer -= dt;
                    destination = new Vector3(zombie.investigateX, 0f, zombie.investigateZ);
                    hasDestination = true;
                    if (Vector3.Distance(zombie.Position, destination) < 4f) zombie.state = "vagando";
                }
                else
                {
                    zombie.state = "vagando";
                    if (Random.value < dt * 0.08f) zombie.wanderYaw = Random.Range(0f, 360f);
                    destination = zombie.Position + new Vector3(
                        Mathf.Sin(zombie.wanderYaw * Mathf.Deg2Rad), 0f,
                        Mathf.Cos(zombie.wanderYaw * Mathf.Deg2Rad)) * 10f;
                    hasDestination = true;
                }

                if (!hasDestination) continue;
                Vector3 to = destination - zombie.Position;
                float distance = to.magnitude;
                float attackRange = zombie.type == "tanque" || zombie.type == "jefe" ? 4.2f : 2.4f;

                if (target != null && zombie.type == "escupidor" && distance < 34f && distance > 13f)
                {
                    zombie.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    if (zombie.attackCooldown <= 0f)
                    {
                        zombie.attackCooldown = 1.7f;
                        target.health -= DamageFor(zombie.type);
                    }
                    continue;
                }

                if (target != null && distance <= attackRange)
                {
                    zombie.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    if (zombie.attackCooldown <= 0f)
                    {
                        zombie.attackCooldown = 0.9f;
                        target.health -= DamageFor(zombie.type);
                        if (zombie.type == "explosivo")
                        {
                            sim.Snapshot.zombies.Remove(zombie);
                            sim.Snapshot.message = "¡Un explosivo ha detonado!";
                        }
                    }
                    continue;
                }

                float speed = SpeedFor(zombie.type) * (night ? 1.30f : 1f);
                if (zombie.state == "vagando") speed *= 0.35f;
                if (distance > 0.1f)
                {
                    Vector3 step = to.normalized * speed * dt;
                    zombie.x += step.x;
                    zombie.z += step.z;
                    zombie.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
            }
        }
    }

    /// <summary>Saqueadores humanos armados que patrullan pueblos y zonas de riesgo.</summary>
    public static class LooterAI
    {
        public static void Tick(HostSimulation sim, float dt)
        {
            foreach (EntityState looter in sim.Snapshot.looters)
            {
                looter.attackCooldown -= dt;
                PlayerState target = sim.NearestPlayer(looter.Position, 95f);
                if (target == null)
                {
                    if (Random.value < dt * 0.10f) looter.wanderYaw = Random.Range(0f, 360f);
                    looter.x += Mathf.Sin(looter.wanderYaw * Mathf.Deg2Rad) * 2.2f * dt;
                    looter.z += Mathf.Cos(looter.wanderYaw * Mathf.Deg2Rad) * 2.2f * dt;
                    looter.yaw = looter.wanderYaw;
                    continue;
                }
                Vector3 to = target.Position - looter.Position;
                float distance = to.magnitude;
                looter.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                if (distance > 42f)
                {
                    looter.x += to.normalized.x * 4.6f * dt;
                    looter.z += to.normalized.z * 4.6f * dt;
                }
                else if (distance < 18f)
                {
                    looter.x -= to.normalized.x * 3.4f * dt;
                    looter.z -= to.normalized.z * 3.4f * dt;
                }
                if (distance < 70f && looter.attackCooldown <= 0f)
                {
                    looter.attackCooldown = 1.25f;
                    if (Random.value < 0.52f) target.health -= 9f;
                    ZombieAI.AlertByNoise(sim, looter.Position, 150f);
                }
            }
        }
    }
}
