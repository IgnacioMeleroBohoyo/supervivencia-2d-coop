using System.Collections.Generic;
using UnityEngine;

namespace Supervivencia
{
    /// <summary>
    /// Crea y sincroniza las vistas 3D (primitivas) de jugadores, zombis,
    /// saqueadores, supervivientes, hijo, loot y asentamientos a partir
    /// del estado que simula el anfitrión. Igual en host y en clientes.
    /// </summary>
    public class EntityViews
    {
        private readonly Transform root;
        private readonly Dictionary<string, GameObject> views = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, string> signatures = new Dictionary<string, string>();

        public EntityViews(Transform parent)
        {
            GameObject go = new GameObject("Entidades");
            go.transform.SetParent(parent, false);
            root = go.transform;
        }

        public void Sync(WorldSnapshot snapshot, float deltaTime)
        {
            HashSet<string> alive = new HashSet<string>();
            foreach (PlayerState p in snapshot.players)
                SyncHumanoid("player:" + p.id, p.Position, p.yaw, p.alive,
                    p.id == 1 ? new Color(0.20f, 0.45f, 0.90f) : new Color(0.92f, 0.65f, 0.20f),
                    1f, p.name, alive, deltaTime);
            foreach (EntityState z in snapshot.zombies)
                SyncZombie(z, alive, deltaTime);
            foreach (EntityState l in snapshot.looters)
                SyncHumanoid("looter:" + l.id, l.Position, l.yaw, true,
                    new Color(0.55f, 0.16f, 0.16f), 1f, "Saqueador", alive, deltaTime);
            foreach (EntityState s in snapshot.survivors)
                SyncHumanoid("survivor:" + s.id, s.Position, s.yaw, true,
                    s.state == "libre" ? new Color(0.15f, 0.65f, 0.60f) : new Color(0.35f, 0.75f, 0.35f),
                    1f, s.name + (s.state == "libre" ? " (F)" : ""), alive, deltaTime);
            if (snapshot.son != null)
                SyncHumanoid("son", snapshot.son.Position, snapshot.son.yaw, true,
                    new Color(0.95f, 0.80f, 0.35f), 0.72f,
                    snapshot.sonRescued ? "Tu hijo" : "¡Papá!", alive, deltaTime);
            foreach (EntityState loot in snapshot.loots)
                SyncLoot(loot, alive);
            foreach (SettlementState settlement in snapshot.settlements)
                SyncSettlement(settlement, alive);

            List<string> remove = new List<string>();
            foreach (KeyValuePair<string, GameObject> pair in views)
                if (!alive.Contains(pair.Key)) remove.Add(pair.Key);
            foreach (string key in remove)
            {
                Object.Destroy(views[key]);
                views.Remove(key);
                signatures.Remove(key);
            }
        }

        private GameObject GetOrCreate(string key, HashSet<string> alive, System.Func<GameObject> factory)
        {
            alive.Add(key);
            GameObject go;
            if (!views.TryGetValue(key, out go) || go == null)
            {
                go = factory();
                go.transform.SetParent(root, false);
                views[key] = go;
            }
            return go;
        }

        private void MoveTowards(GameObject go, Vector3 target, float yaw, float deltaTime)
        {
            float speed = 14f * deltaTime;
            go.transform.position = Vector3.Lerp(go.transform.position, target, Mathf.Clamp01(speed));
            go.transform.rotation = Quaternion.Slerp(go.transform.rotation,
                Quaternion.Euler(0f, yaw, 0f), Mathf.Clamp01(12f * deltaTime));
        }

        private void SyncHumanoid(string key, Vector3 pos, float yaw, bool aliveState,
            Color color, float scale, string label, HashSet<string> alive, float deltaTime)
        {
            GameObject go = GetOrCreate(key, alive, () => BuildHumanoid(color, scale, label));
            MoveTowards(go, pos, yaw, deltaTime);
            go.SetActive(aliveState);
            AnimateLimbs(go, pos);
        }

        private void SyncZombie(EntityState z, HashSet<string> alive, float deltaTime)
        {
            float scale = 1f;
            Color color = new Color(0.32f, 0.50f, 0.24f);
            switch (z.type)
            {
                case "corredor": color = new Color(0.55f, 0.75f, 0.28f); scale = 0.94f; break;
                case "tanque": color = new Color(0.18f, 0.38f, 0.16f); scale = 1.55f; break;
                case "escupidor": color = new Color(0.48f, 0.22f, 0.62f); break;
                case "explosivo": color = new Color(0.90f, 0.42f, 0.10f); break;
                case "sigiloso": color = new Color(0.14f, 0.16f, 0.18f); break;
                case "jefe": color = new Color(0.68f, 0.12f, 0.12f); scale = 2.05f; break;
            }
            string label = z.type == "normal" ? "" : z.type.ToUpperInvariant();
            GameObject go = GetOrCreate("zombie:" + z.id, alive, () => BuildHumanoid(color, scale, label, true));
            MoveTowards(go, z.Position, z.yaw, deltaTime);
            AnimateLimbs(go, z.Position);
        }

        private GameObject BuildHumanoid(Color color, float scale, string label, bool zombie = false)
        {
            GameObject rootGo = new GameObject(zombie ? "Zombi" : "Persona");
            Material body = MaterialLibrary.Get("Cuerpo" + color, color);
            Material skin = MaterialLibrary.Get(zombie ? "PielZombi" : "Piel",
                zombie ? new Color(0.62f, 0.70f, 0.54f) : new Color(0.98f, 0.80f, 0.62f));
            Material pants = MaterialLibrary.Get("Pantalon", new Color(0.16f, 0.18f, 0.22f));
            Material gun = MaterialLibrary.Get("Arma", new Color(0.10f, 0.10f, 0.11f));

            MaterialLibrary.Primitive(PrimitiveType.Capsule, "Torso",
                new Vector3(0f, 1.25f, 0f), new Vector3(0.72f, 0.85f, 0.48f), body, rootGo.transform);
            MaterialLibrary.Primitive(PrimitiveType.Sphere, "Cabeza",
                new Vector3(0f, 2.05f, 0f), new Vector3(0.52f, 0.58f, 0.52f), skin, rootGo.transform);
            GameObject legL = MaterialLibrary.Primitive(PrimitiveType.Capsule, "PiernaIzq",
                new Vector3(-0.20f, 0.48f, 0f), new Vector3(0.30f, 0.52f, 0.30f), pants, rootGo.transform);
            GameObject legR = MaterialLibrary.Primitive(PrimitiveType.Capsule, "PiernaDer",
                new Vector3(0.20f, 0.48f, 0f), new Vector3(0.30f, 0.52f, 0.30f), pants, rootGo.transform);
            GameObject armL = MaterialLibrary.Primitive(PrimitiveType.Capsule, "BrazoIzq",
                new Vector3(-0.52f, 1.28f, zombie ? 0.28f : 0f), new Vector3(0.26f, 0.58f, 0.26f), body, rootGo.transform);
            GameObject armR = MaterialLibrary.Primitive(PrimitiveType.Capsule, "BrazoDer",
                new Vector3(0.52f, 1.28f, zombie ? 0.28f : 0.12f), new Vector3(0.26f, 0.58f, 0.26f), body, rootGo.transform);
            if (zombie)
            {
                armL.transform.rotation = Quaternion.Euler(72f, 0f, 0f);
                armR.transform.rotation = Quaternion.Euler(72f, 0f, 0f);
            }
            else
            {
                MaterialLibrary.Primitive(PrimitiveType.Cube, "Arma",
                    new Vector3(0.42f, 1.42f, 0.55f), new Vector3(0.13f, 0.18f, 0.95f), gun, rootGo.transform);
                MaterialLibrary.Primitive(PrimitiveType.Cube, "Mochila",
                    new Vector3(0f, 1.35f, -0.38f), new Vector3(0.58f, 0.78f, 0.30f),
                    MaterialLibrary.Get("Mochila", new Color(0.36f, 0.28f, 0.16f)), rootGo.transform);
            }
            rootGo.transform.localScale = Vector3.one * scale;
            if (!string.IsNullOrEmpty(label))
                MaterialLibrary.Label(label, new Vector3(0f, 2.75f, 0f), rootGo.transform, 0.85f);
            return rootGo;
        }

        private void AnimateLimbs(GameObject go, Vector3 worldPos)
        {
            float phase = Time.time * 7f + worldPos.x * 0.05f + worldPos.z * 0.03f;
            Transform legL = go.transform.Find("PiernaIzq");
            Transform legR = go.transform.Find("PiernaDer");
            if (legL != null) legL.localRotation = Quaternion.Euler(Mathf.Sin(phase) * 24f, 0f, 0f);
            if (legR != null) legR.localRotation = Quaternion.Euler(-Mathf.Sin(phase) * 24f, 0f, 0f);
        }

        private void SyncLoot(EntityState loot, HashSet<string> alive)
        {
            GameObject go = GetOrCreate("loot:" + loot.id, alive, () =>
            {
                GameObject rootGo = new GameObject("Loot");
                Color color = Color.yellow;
                if (loot.type == "Botiquín" || loot.type == "Mochila") color = Color.white;
                else if (loot.type == "Comida") color = new Color(0.95f, 0.62f, 0.20f);
                else if (loot.type == "Agua") color = new Color(0.25f, 0.55f, 0.95f);
                else if (loot.type == "Madera") color = new Color(0.48f, 0.32f, 0.16f);
                MaterialLibrary.Primitive(PrimitiveType.Cube, "Caja",
                    new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f),
                    MaterialLibrary.Get("Loot" + loot.type, color), rootGo.transform);
                MaterialLibrary.Label(loot.type, new Vector3(0f, 1.55f, 0f), rootGo.transform, 0.75f);
                return rootGo;
            });
            go.transform.position = loot.Position;
            go.transform.rotation = Quaternion.Euler(0f, Time.time * 45f, 0f);
        }

        private void SyncSettlement(SettlementState settlement, HashSet<string> alive)
        {
            string key = "settlement:" + settlement.id;
            string signature = settlement.wallLevel + ":" + settlement.gardens;
            string old;
            if (signatures.TryGetValue(key, out old) && old != signature && views.ContainsKey(key))
            {
                Object.Destroy(views[key]);
                views.Remove(key);
            }
            signatures[key] = signature;
            GameObject go = GetOrCreate(key, alive, () => BuildSettlement(settlement));
            go.transform.position = settlement.Position;
        }

        private GameObject BuildSettlement(SettlementState settlement)
        {
            GameObject rootGo = new GameObject("Asentamiento");
            Material wood = MaterialLibrary.Get("MaderaBase", new Color(0.48f, 0.33f, 0.18f));
            Material tent = MaterialLibrary.Get("Tienda", new Color(0.42f, 0.36f, 0.24f));
            Material fire = MaterialLibrary.Get("Hoguera", new Color(1f, 0.48f, 0.10f));
            Material soil = MaterialLibrary.Get("Huerto", new Color(0.30f, 0.20f, 0.12f));
            Material crop = MaterialLibrary.Get("Cultivo", new Color(0.30f, 0.72f, 0.28f));

            GameObject tentGo = MaterialLibrary.Primitive(PrimitiveType.Cube, "Tienda",
                new Vector3(-4f, 1.6f, -3f), new Vector3(6f, 3.2f, 5f), tent, rootGo.transform, true);
            tentGo.transform.rotation = Quaternion.Euler(0f, 0f, 18f);
            MaterialLibrary.Primitive(PrimitiveType.Sphere, "Fuego",
                new Vector3(2.5f, 0.8f, 1f), new Vector3(1.5f, 1.5f, 1.5f), fire, rootGo.transform);
            Light light = new GameObject("LuzHoguera").AddComponent<Light>();
            light.transform.SetParent(rootGo.transform, false);
            light.transform.localPosition = new Vector3(2.5f, 2.2f, 1f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.20f);
            light.range = 24f;
            light.intensity = 1.6f;
            MaterialLibrary.Label("ASENTAMIENTO", new Vector3(0f, 7.5f, 0f), rootGo.transform, 1.5f);

            float radius = 15f;
            float wallHeight = 1.6f + settlement.wallLevel * 0.9f;
            int segments = 18;
            for (int i = 0; i < segments; i++)
            {
                if (i == 4) continue; // puerta
                float angle = i / (float)segments * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, wallHeight * 0.5f, Mathf.Sin(angle) * radius);
                GameObject wall = MaterialLibrary.Primitive(PrimitiveType.Cube, "Muro",
                    pos, new Vector3(5.2f, wallHeight, 0.55f), wood, rootGo.transform, true);
                wall.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);
            }
            for (int i = 0; i < settlement.gardens; i++)
            {
                Vector3 pos = new Vector3(-9f + (i % 4) * 6f, 0.25f, 9f + (i / 4) * 6f);
                MaterialLibrary.Primitive(PrimitiveType.Cube, "Huerto", pos,
                    new Vector3(5f, 0.5f, 4f), soil, rootGo.transform);
                for (int cropIndex = 0; cropIndex < 5; cropIndex++)
                    MaterialLibrary.Primitive(PrimitiveType.Sphere, "Cultivo",
                        pos + new Vector3(-1.8f + cropIndex * 0.9f, 0.75f, 0f),
                        new Vector3(0.65f, 0.9f, 0.65f), crop, rootGo.transform);
            }
            return rootGo;
        }
    }
}
