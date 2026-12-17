using System.Collections.Generic;
using UnityEngine;

namespace Supervivencia
{
    /// <summary>Materiales compartidos creados por código (sin assets externos).</summary>
    public static class MaterialLibrary
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Material Get(string name, Color color)
        {
            Material mat;
            if (Cache.TryGetValue(name, out mat)) return mat;
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            mat = new Material(shader) { name = name, color = color };
            Cache[name] = mat;
            return mat;
        }

        public static GameObject Primitive(PrimitiveType type, string name, Vector3 pos,
            Vector3 scale, Material material, Transform parent, bool collider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            Collider col = go.GetComponent<Collider>();
            if (col != null && !collider) Object.Destroy(col);
            return go;
        }

        public static void Label(string text, Vector3 pos, Transform parent, float size = 1f)
        {
            GameObject go = new GameObject("Etiqueta");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = 0.08f * size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.color = Color.white;
            go.AddComponent<Billboard>();
        }
    }

    /// <summary>Hace que una etiqueta mire siempre a la cámara.</summary>
    public class Billboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
