using UnityEngine;

namespace Supervivencia
{
    /// <summary>
    /// Genera el mundo procedural con primitivas: terreno, carreteras, cinco
    /// pueblos con edificios, bosque, rocas y el lugar del accidente.
    /// Es determinista (semilla fija), así todos los jugadores ven lo mismo
    /// sin necesidad de sincronizar el escenario por red.
    /// Sustituir estas primitivas por modelos CC0: ver ASSETS-GRATUITOS.md.
    /// </summary>
    public static class WorldGenerator
    {
        public static void Generate(Transform parent)
        {
            Random.InitState(20261217);
            Material ground = MaterialLibrary.Get("Suelo", new Color(0.23f, 0.34f, 0.20f));
            Material road = MaterialLibrary.Get("Carretera", new Color(0.16f, 0.16f, 0.17f));
            Material trunk = MaterialLibrary.Get("Tronco", new Color(0.32f, 0.20f, 0.12f));
            Material leaves = MaterialLibrary.Get("Hojas", new Color(0.12f, 0.32f, 0.14f));
            Material leaves2 = MaterialLibrary.Get("Hojas2", new Color(0.18f, 0.42f, 0.18f));
            Material rock = MaterialLibrary.Get("Roca", new Color(0.45f, 0.45f, 0.47f));

            // Terreno
            MaterialLibrary.Primitive(PrimitiveType.Cube, "Terreno",
                new Vector3(0f, -0.5f, 0f), new Vector3(WorldMap.Width, 1f, WorldMap.Depth), ground, parent, true);

            // Carretera principal que une los pueblos
            for (int i = 0; i < WorldMap.Towns.Length - 1; i++)
            {
                Vector3 a = new Vector3(WorldMap.Towns[i].center.x, 0.06f, WorldMap.Towns[i].center.y);
                Vector3 b = new Vector3(WorldMap.Towns[i + 1].center.x, 0.06f, WorldMap.Towns[i + 1].center.y);
                RoadSegment(a, b, road, parent);
            }
            RoadSegment(WorldMap.Spawn, new Vector3(WorldMap.Towns[0].center.x, 0.06f, WorldMap.Towns[0].center.y), road, parent);

            // Pueblos
            foreach (TownInfo town in WorldMap.Towns) BuildTown(town, parent);

            // Bosque denso fuera de los pueblos y de la carretera
            int trees = 0;
            for (int i = 0; i < 2600 && trees < 850; i++)
            {
                float x = Random.Range(-WorldMap.Width / 2f + 30f, WorldMap.Width / 2f - 30f);
                float z = Random.Range(-WorldMap.Depth / 2f + 30f, WorldMap.Depth / 2f - 30f);
                if (InsideTown(x, z, 25f)) continue;
                Tree(new Vector3(x, 0f, z), trunk, Random.value < 0.5f ? leaves : leaves2, parent);
                trees++;
            }
            for (int i = 0; i < 160; i++)
            {
                float x = Random.Range(-WorldMap.Width / 2f + 20f, WorldMap.Width / 2f - 20f);
                float z = Random.Range(-WorldMap.Depth / 2f + 20f, WorldMap.Depth / 2f - 20f);
                float s = Random.Range(0.8f, 2.6f);
                MaterialLibrary.Primitive(PrimitiveType.Sphere, "Roca",
                    new Vector3(x, s * 0.3f, z), new Vector3(s, s * 0.7f, s), rock, parent);
            }

            // Lugar del accidente (inicio de la historia)
            Material wreck = MaterialLibrary.Get("Restos", new Color(0.55f, 0.56f, 0.58f));
            GameObject plane = MaterialLibrary.Primitive(PrimitiveType.Cube, "AvionEstrellado",
                WorldMap.Spawn + new Vector3(0f, 1.2f, -14f), new Vector3(22f, 2.4f, 4f), wreck, parent);
            plane.transform.rotation = Quaternion.Euler(0f, 24f, 7f);
            MaterialLibrary.Primitive(PrimitiveType.Cube, "Ala",
                WorldMap.Spawn + new Vector3(2f, 0.5f, -20f), new Vector3(4f, 0.4f, 14f), wreck, parent);
            MaterialLibrary.Label("Lugar del accidente", WorldMap.Spawn + new Vector3(0f, 6f, -14f), parent, 1.4f);
        }

        private static bool InsideTown(float x, float z, float margin)
        {
            foreach (TownInfo town in WorldMap.Towns)
                if (Vector2.Distance(new Vector2(x, z), town.center) < town.radius + margin) return true;
            return false;
        }

        private static void RoadSegment(Vector3 a, Vector3 b, Material material, Transform parent)
        {
            Vector3 mid = (a + b) * 0.5f;
            float length = Vector3.Distance(a, b);
            GameObject segment = MaterialLibrary.Primitive(PrimitiveType.Cube, "Carretera",
                mid, new Vector3(9f, 0.12f, length), material, parent);
            segment.transform.rotation = Quaternion.LookRotation(b - a, Vector3.up);
        }

        private static void Tree(Vector3 pos, Material trunk, Material leaves, Transform parent)
        {
            float height = Random.Range(3.2f, 5.2f);
            MaterialLibrary.Primitive(PrimitiveType.Cylinder, "ArbolTronco",
                pos + new Vector3(0f, height * 0.5f, 0f), new Vector3(0.55f, height * 0.5f, 0.55f), trunk, parent);
            MaterialLibrary.Primitive(PrimitiveType.Sphere, "ArbolCopa",
                pos + new Vector3(0f, height + 1.5f, 0f),
                new Vector3(Random.Range(2.6f, 3.8f), Random.Range(3.2f, 4.6f), Random.Range(2.6f, 3.8f)), leaves, parent);
            MaterialLibrary.Primitive(PrimitiveType.Sphere, "ArbolCopaAlta",
                pos + new Vector3(0.5f, height + 3.1f, 0.3f), new Vector3(2f, 2.6f, 2f), leaves, parent);
        }

        private static void BuildTown(TownInfo town, Transform parent)
        {
            GameObject root = new GameObject("Pueblo_" + town.name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(town.center.x, 0f, town.center.y);
            MaterialLibrary.Label(town.name + "  (riesgo " + town.risk + ")",
                new Vector3(0f, 17f, 0f), root.transform, 2.2f);

            Color[] wallColors =
            {
                new Color(0.72f, 0.64f, 0.52f), new Color(0.62f, 0.58f, 0.55f),
                new Color(0.70f, 0.52f, 0.42f), new Color(0.55f, 0.60f, 0.62f),
                new Color(0.76f, 0.70f, 0.60f)
            };
            Material roof = MaterialLibrary.Get("Tejado", new Color(0.36f, 0.20f, 0.15f));
            Material window = MaterialLibrary.Get("Ventana", new Color(0.55f, 0.75f, 0.90f));
            Material door = MaterialLibrary.Get("Puerta", new Color(0.25f, 0.16f, 0.10f));
            Material plaza = MaterialLibrary.Get("Plaza", new Color(0.42f, 0.40f, 0.37f));

            MaterialLibrary.Primitive(PrimitiveType.Cylinder, "Plaza",
                new Vector3(0f, 0.08f, 0f), new Vector3(town.radius * 0.55f, 0.08f, town.radius * 0.55f), plaza, root.transform);

            int buildings = 12 + town.risk * 4;
            for (int i = 0; i < buildings; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(town.radius * 0.30f, town.radius * 0.88f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                float w = Random.Range(9f, 17f);
                float d = Random.Range(9f, 15f);
                float h = Random.Range(6f, 7f + town.risk * 3.2f);
                Material wall = MaterialLibrary.Get("Pared" + (i % wallColors.Length), wallColors[i % wallColors.Length]);

                GameObject building = new GameObject("Edificio");
                building.transform.SetParent(root.transform, false);
                building.transform.localPosition = pos;
                building.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                MaterialLibrary.Primitive(PrimitiveType.Cube, "Cuerpo",
                    new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), wall, building.transform, true);
                GameObject roofGo = MaterialLibrary.Primitive(PrimitiveType.Cube, "Tejado",
                    new Vector3(0f, h + 0.7f, 0f), new Vector3(w + 1.2f, 1.4f, d + 1.2f), roof, building.transform);
                roofGo.transform.rotation = Quaternion.Euler(0f, building.transform.eulerAngles.y, 4f);
                MaterialLibrary.Primitive(PrimitiveType.Cube, "Puerta",
                    new Vector3(0f, 1.6f, d * 0.5f + 0.06f), new Vector3(1.7f, 3.2f, 0.12f), door, building.transform);
                int floors = Mathf.Max(1, Mathf.FloorToInt(h / 3.4f));
                for (int floor = 0; floor < floors; floor++)
                {
                    for (int win = -1; win <= 1; win++)
                    {
                        if (win == 0 && floor == 0) continue;
                        MaterialLibrary.Primitive(PrimitiveType.Cube, "Ventana",
                            new Vector3(win * w * 0.28f, 2.4f + floor * 3.4f, d * 0.5f + 0.06f),
                            new Vector3(1.5f, 1.7f, 0.12f), window, building.transform);
                    }
                }
            }

            // Coches abandonados y farolas: ambiente de pueblo/ciudad
            Material car = MaterialLibrary.Get("Coche", new Color(0.45f, 0.20f, 0.18f));
            Material car2 = MaterialLibrary.Get("Coche2", new Color(0.20f, 0.30f, 0.48f));
            for (int i = 0; i < 7; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = Random.Range(18f, town.radius * 0.8f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * distance, 0.75f, Mathf.Sin(angle) * distance);
                GameObject vehicle = MaterialLibrary.Primitive(PrimitiveType.Cube, "CocheAbandonado",
                    pos, new Vector3(2.1f, 1.1f, 4.6f), i % 2 == 0 ? car : car2, root.transform, true);
                vehicle.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                MaterialLibrary.Primitive(PrimitiveType.Cube, "Cabina",
                    pos + new Vector3(0f, 0.85f, -0.2f), new Vector3(1.8f, 0.8f, 2.2f), window, root.transform);
            }
        }
    }
}
