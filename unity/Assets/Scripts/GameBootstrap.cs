using UnityEngine;

namespace Supervivencia
{
    /// <summary>
    /// Arranque del juego: crea cámara, sol, red, HUD y mundo procedural.
    /// La escena Main solo contiene este objeto; todo lo demás nace por código,
    /// así el proyecto se abre y se juega sin montar nada a mano en el editor.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.shadows = ShadowQuality.All;

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject cameraGo = new GameObject("Main Camera");
                cameraGo.tag = "MainCamera";
                cam = cameraGo.AddComponent<Camera>();
                cameraGo.AddComponent<AudioListener>();
            }
            ThirdPersonCamera cameraRig = cam.GetComponent<ThirdPersonCamera>();
            if (cameraRig == null) cameraRig = cam.gameObject.AddComponent<ThirdPersonCamera>();

            Light sun = null;
            foreach (Light light in FindObjectsOfType<Light>())
                if (light.type == LightType.Directional) sun = light;
            if (sun == null)
            {
                GameObject sunGo = new GameObject("Sol");
                sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 180f;
            RenderSettings.fogEndDistance = 850f;
            RenderSettings.fogColor = new Color(0.62f, 0.72f, 0.80f);

            NetworkGame game = gameObject.AddComponent<NetworkGame>();
            game.Initialize(cameraRig, sun);
            HudMenu hud = gameObject.AddComponent<HudMenu>();
            hud.Initialize(game);
        }
    }
}
