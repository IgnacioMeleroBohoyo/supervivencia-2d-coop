using UnityEngine;

namespace Supervivencia
{
    /// <summary>Cámara en tercera persona: orbita con el ratón y sigue al jugador.</summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        private Vector3 target = WorldMap.Spawn;
        private Camera cam;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null) cam = gameObject.AddComponent<Camera>();
            cam.farClipPlane = 900f;
            Yaw = 90f;
            Pitch = 18f;
        }

        public void Rotate(float mouseX, float mouseY)
        {
            Yaw += mouseX * 2.4f;
            Pitch = Mathf.Clamp(Pitch - mouseY * 2.0f, -8f, 55f);
        }

        public void Follow(Vector3 playerPosition)
        {
            target = Vector3.Lerp(target, playerPosition, 0.35f);
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 offset = rotation * new Vector3(0f, 0f, -11f);
            transform.position = target + Vector3.up * 2.4f + offset;
            transform.LookAt(target + Vector3.up * 2.0f);
        }
    }

    /// <summary>Recoge el input local y lo convierte en InputState para el anfitrión.</summary>
    public static class PlayerInput
    {
        public static InputState Collect(ThirdPersonCamera cameraRig, string playerName)
        {
            if (cameraRig != null && Cursor.lockState == CursorLockMode.Locked)
                cameraRig.Rotate(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));

            InputState input = new InputState
            {
                name = playerName,
                moveX = Input.GetAxisRaw("Horizontal"),
                moveZ = Input.GetAxisRaw("Vertical"),
                yaw = cameraRig != null ? cameraRig.Yaw : 0f,
                run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                shoot = Input.GetMouseButton(0) && Cursor.lockState == CursorLockMode.Locked,
                melee = Input.GetMouseButtonDown(1)
            };

            if (Input.GetKeyDown(KeyCode.F)) input.action = "interact";
            else if (Input.GetKeyDown(KeyCode.B)) input.action = "settlement";
            else if (Input.GetKeyDown(KeyCode.T)) input.action = "garden";
            else if (Input.GetKeyDown(KeyCode.V)) input.action = "walls";
            else if (Input.GetKeyDown(KeyCode.R)) input.action = "storage";
            else if (Input.GetKeyDown(KeyCode.Q)) input.action = "medkit";
            else if (Input.GetKeyDown(KeyCode.E)) input.action = "eat";
            else if (Input.GetKeyDown(KeyCode.X)) input.action = "drink";
            else if (Input.GetKeyDown(KeyCode.Alpha1)) input.action = "weapon0";
            else if (Input.GetKeyDown(KeyCode.Alpha2)) input.action = "weapon1";
            else if (Input.GetKeyDown(KeyCode.Alpha3)) input.action = "weapon2";
            return input;
        }
    }
}
