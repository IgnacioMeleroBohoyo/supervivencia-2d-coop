using UnityEngine;

namespace Supervivencia
{
    /// <summary>
    /// Acciones del jugador validadas en el anfitrión: saquear, reclutar,
    /// talar, construir asentamiento/huerto/muros, almacén y consumibles.
    /// El inventario tiene límite de peso; las mochilas lo amplían.
    /// </summary>
    public static class InventoryActions
    {
        public static void DoAction(HostSimulation sim, PlayerState player, string action)
        {
            switch (action)
            {
                case "weapon0": player.weapon = 0; return;
                case "weapon1": player.weapon = 1; return;
                case "weapon2": player.weapon = 2; return;
                case "medkit": UseConsumable(sim, player, ResourceType.Botiquin); return;
                case "eat": UseConsumable(sim, player, ResourceType.Comida); return;
                case "drink": UseConsumable(sim, player, ResourceType.Agua); return;
                case "interact": Interact(sim, player); return;
                case "settlement": BuildSettlement(sim, player); return;
                case "garden": BuildGarden(sim, player); return;
                case "walls": UpgradeWalls(sim, player); return;
                case "storage": UseStorage(sim, player); return;
            }
        }

        private static void UseConsumable(HostSimulation sim, PlayerState player, ResourceType type)
        {
            int index = (int)type;
            if (player.inventory[index] <= 0)
            {
                sim.Snapshot.message = player.name + ": no tienes " + ResourcesInfo.Names[index] + ".";
                return;
            }
            player.inventory[index]--;
            if (type == ResourceType.Botiquin) player.health = Mathf.Min(100f, player.health + 45f);
            else if (type == ResourceType.Comida) player.hunger = Mathf.Min(100f, player.hunger + 48f);
            else if (type == ResourceType.Agua) player.thirst = Mathf.Min(100f, player.thirst + 55f);
        }

        private static bool TryAdd(PlayerState player, ResourceType type, int amount)
        {
            float newWeight = ResourcesInfo.InventoryWeight(player.inventory)
                + ResourcesInfo.Weights[(int)type] * amount;
            if (newWeight > ResourcesInfo.CapacityForBackpack(player.backpackLevel)) return false;
            player.inventory[(int)type] += amount;
            return true;
        }

        private static void Interact(HostSimulation sim, PlayerState player)
        {
            // 1) Reclutar superviviente cercano
            foreach (EntityState survivor in sim.Snapshot.survivors)
            {
                if (survivor.state == "libre" &&
                    Vector3.Distance(survivor.Position, player.Position) < 6f)
                {
                    survivor.state = "siguiendo";
                    survivor.leaderId = player.id;
                    sim.Snapshot.message = survivor.name + " se une a " + player.name +
                        ". Llévalo a un asentamiento para que cultive y defienda.";
                    return;
                }
            }
            // 2) Recoger loot cercano
            EntityState nearestLoot = null; float best = 6f;
            foreach (EntityState loot in sim.Snapshot.loots)
            {
                float d = Vector3.Distance(loot.Position, player.Position);
                if (d < best) { best = d; nearestLoot = loot; }
            }
            if (nearestLoot != null)
            {
                if (nearestLoot.type == "Mochila")
                {
                    if (nearestLoot.amount > player.backpackLevel)
                    {
                        player.backpackLevel = nearestLoot.amount;
                        sim.Snapshot.message = player.name + " consigue: " +
                            ResourcesInfo.BackpackName(player.backpackLevel) +
                            " (capacidad " + ResourcesInfo.CapacityForBackpack(player.backpackLevel) + " kg).";
                    }
                    else sim.Snapshot.message = player.name + " ya tiene una mochila igual o mejor.";
                    sim.Snapshot.loots.Remove(nearestLoot);
                    return;
                }
                ResourceType type = TypeFromName(nearestLoot.type);
                if (TryAdd(player, type, nearestLoot.amount))
                {
                    sim.Snapshot.message = player.name + " recoge " + nearestLoot.amount +
                        " x " + nearestLoot.type + ".";
                    sim.Snapshot.loots.Remove(nearestLoot);
                }
                else sim.Snapshot.message = player.name + ": inventario lleno. Busca una mochila mejor o guarda en el asentamiento (R).";
                return;
            }
            // 3) Talar / recolectar en el campo
            if (TryAdd(player, ResourceType.Madera, 4))
            {
                if (Random.value < 0.35f) TryAdd(player, ResourceType.Semillas, 1);
                if (Random.value < 0.25f) TryAdd(player, ResourceType.Piedra, 2);
                sim.Snapshot.message = player.name + " recolecta madera.";
            }
            else sim.Snapshot.message = player.name + ": inventario lleno.";
        }

        private static ResourceType TypeFromName(string name)
        {
            for (int i = 0; i < ResourcesInfo.Count; i++)
                if (ResourcesInfo.Names[i] == name) return (ResourceType)i;
            return ResourceType.Madera;
        }

        private static SettlementState NearestSettlement(HostSimulation sim, PlayerState player, float maxDistance)
        {
            SettlementState best = null; float bestDistance = maxDistance;
            foreach (SettlementState settlement in sim.Snapshot.settlements)
            {
                float d = Vector3.Distance(settlement.Position, player.Position);
                if (d < bestDistance) { bestDistance = d; best = settlement; }
            }
            return best;
        }

        private static void BuildSettlement(HostSimulation sim, PlayerState player)
        {
            if (NearestSettlement(sim, player, 45f) != null)
            {
                sim.Snapshot.message = "Ya hay un asentamiento cerca. Busca otro lugar si quieres otro.";
                return;
            }
            int wood = (int)ResourceType.Madera;
            if (player.inventory[wood] < 20)
            {
                sim.Snapshot.message = "Crear un asentamiento cuesta 20 de madera (F para talar).";
                return;
            }
            player.inventory[wood] -= 20;
            sim.CreateSettlement(player.Position);
            sim.Snapshot.message = player.name + " funda un asentamiento. " +
                "T = huerto (10 madera), V = mejorar muros, R = almacén.";
        }

        private static void BuildGarden(HostSimulation sim, PlayerState player)
        {
            SettlementState settlement = NearestSettlement(sim, player, 35f);
            if (settlement == null) { sim.Snapshot.message = "Acércate a tu asentamiento para construir."; return; }
            int wood = (int)ResourceType.Madera;
            int seeds = (int)ResourceType.Semillas;
            if (player.inventory[wood] < 10 || player.inventory[seeds] < 1)
            {
                sim.Snapshot.message = "Un huerto cuesta 10 de madera y 1 de semillas.";
                return;
            }
            player.inventory[wood] -= 10;
            player.inventory[seeds] -= 1;
            settlement.gardens++;
            sim.Snapshot.message = "Huerto construido. Los supervivientes del asentamiento lo trabajarán.";
        }

        private static void UpgradeWalls(HostSimulation sim, PlayerState player)
        {
            SettlementState settlement = NearestSettlement(sim, player, 35f);
            if (settlement == null) { sim.Snapshot.message = "Acércate a tu asentamiento para construir."; return; }
            int cost = 15 * settlement.wallLevel;
            int wood = (int)ResourceType.Madera;
            int metal = (int)ResourceType.Metal;
            if (player.inventory[wood] < cost)
            {
                sim.Snapshot.message = "Mejorar los muros cuesta " + cost + " de madera.";
                return;
            }
            player.inventory[wood] -= cost;
            if (settlement.wallLevel >= 2 && player.inventory[metal] >= 4) player.inventory[metal] -= 4;
            settlement.wallLevel++;
            sim.Snapshot.message = "Muros mejorados a nivel " + settlement.wallLevel + ".";
        }

        private static void UseStorage(HostSimulation sim, PlayerState player)
        {
            SettlementState settlement = NearestSettlement(sim, player, 35f);
            if (settlement == null) { sim.Snapshot.message = "El almacén está en tu asentamiento."; return; }
            // Guardar materiales pesados y coger comida/agua/munición si faltan.
            ResourceType[] deposit = { ResourceType.Madera, ResourceType.Piedra, ResourceType.Metal,
                ResourceType.Tela, ResourceType.Combustible, ResourceType.Semillas };
            foreach (ResourceType type in deposit)
            {
                settlement.storage[(int)type] += player.inventory[(int)type];
                player.inventory[(int)type] = 0;
            }
            ResourceType[] withdraw = { ResourceType.Comida, ResourceType.Agua, ResourceType.Municion, ResourceType.Botiquin };
            foreach (ResourceType type in withdraw)
            {
                int want = type == ResourceType.Municion ? 30 : 3;
                int take = Mathf.Min(want - player.inventory[(int)type], settlement.storage[(int)type]);
                if (take > 0 && TryAdd(player, type, take)) settlement.storage[(int)type] -= take;
            }
            sim.Snapshot.message = player.name + " usa el almacén del asentamiento.";
        }
    }
}
