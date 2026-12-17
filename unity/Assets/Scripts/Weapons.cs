using UnityEngine;

namespace Supervivencia
{
    /// <summary>Armas de fuego (con ruido que atrae zombis) y cuerpo a cuerpo.</summary>
    public static class Weapons
    {
        public static string Name(int weapon)
        {
            switch (weapon)
            {
                case 1: return "Rifle";
                case 2: return "Bate (melee)";
                default: return "Pistola";
            }
        }

        public static void Fire(HostSimulation sim, PlayerState player)
        {
            if (player.weapon == 2) { Melee(sim, player); return; }
            if (player.shootCooldown > 0f) return;
            int ammoIndex = (int)ResourceType.Municion;
            if (player.inventory[ammoIndex] <= 0)
            {
                sim.Snapshot.message = player.name + ": sin munición. Usa el bate con la tecla 3.";
                player.shootCooldown = 0.5f;
                return;
            }
            bool rifle = player.weapon == 1;
            player.shootCooldown = rifle ? 0.55f : 0.32f;
            player.inventory[ammoIndex]--;
            float range = rifle ? 130f : 85f;
            float damage = rifle ? 68f : 38f;
            float noiseRadius = rifle ? 260f : 190f;

            Vector3 origin = player.Position + Vector3.up * 1.5f;
            Vector3 direction = new Vector3(
                Mathf.Sin(player.yaw * Mathf.Deg2Rad), 0f,
                Mathf.Cos(player.yaw * Mathf.Deg2Rad));

            EntityState bestZombie = null; float bestDistance = range;
            foreach (EntityState zombie in sim.Snapshot.zombies)
            {
                Vector3 to = zombie.Position + Vector3.up * 1.2f - origin;
                float distance = to.magnitude;
                if (distance > range) continue;
                float angle = Vector3.Angle(direction, to.normalized);
                float tolerance = zombie.type == "jefe" || zombie.type == "tanque" ? 5.5f : 3.2f;
                if (angle < tolerance && distance < bestDistance)
                {
                    bestDistance = distance; bestZombie = zombie;
                }
            }
            EntityState bestLooter = null;
            foreach (EntityState looter in sim.Snapshot.looters)
            {
                Vector3 to = looter.Position + Vector3.up * 1.2f - origin;
                float distance = to.magnitude;
                if (distance > range) continue;
                if (Vector3.Angle(direction, to.normalized) < 3.2f && distance < bestDistance)
                {
                    bestDistance = distance; bestLooter = looter; bestZombie = null;
                }
            }
            if (bestZombie != null) sim.DamageZombie(bestZombie, damage);
            else if (bestLooter != null) sim.DamageLooter(bestLooter, damage);

            // Disparar tiene un precio: el ruido atrae infectados.
            ZombieAI.AlertByNoise(sim, player.Position, noiseRadius);
        }

        public static void Melee(HostSimulation sim, PlayerState player)
        {
            if (player.shootCooldown > 0f) return;
            player.shootCooldown = 0.55f;
            Vector3 direction = new Vector3(
                Mathf.Sin(player.yaw * Mathf.Deg2Rad), 0f,
                Mathf.Cos(player.yaw * Mathf.Deg2Rad));
            foreach (EntityState zombie in sim.Snapshot.zombies.ToArray())
            {
                Vector3 to = zombie.Position - player.Position;
                if (to.magnitude <= 3.4f && Vector3.Angle(direction, to.normalized) < 65f)
                    sim.DamageZombie(zombie, 34f);
            }
            foreach (EntityState looter in sim.Snapshot.looters.ToArray())
            {
                Vector3 to = looter.Position - player.Position;
                if (to.magnitude <= 3.4f && Vector3.Angle(direction, to.normalized) < 65f)
                    sim.DamageLooter(looter, 30f);
            }
            ZombieAI.AlertByNoise(sim, player.Position, 28f); // ruido leve
        }
    }
}
