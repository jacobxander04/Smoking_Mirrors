using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class DebugActionButtons : MonoBehaviour
{
    private enum ArmedMode { None, Rain, Fan, Plant }

    [Header("References")]
    [SerializeField] private RainController rainController;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private ArmedMode armed = ArmedMode.None;
    private bool waitingForButtonRelease = false;

    private void Update()
    {
        if (armed == ArmedMode.None) return;

        var mouse = Mouse.current;
        if (mouse == null) return; // no mouse (e.g. mobile) — nothing to do

        // After ArmX() is called from a button, the mouse button is still down
        // on the same frame. Wait until the player lets go before accepting the
        // next click, so the button press itself isn't consumed as a world click.
        if (waitingForButtonRelease)
        {
            if (!mouse.leftButton.isPressed)
                waitingForButtonRelease = false;
            return;
        }

        if (!mouse.leftButton.wasPressedThisFrame) return;

        // Don't fire the world action if the cursor is over the Canvas.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (Camera.main == null)
        {
            Debug.LogError("[DebugButtons] No Camera.main in scene.");
            armed = ArmedMode.None;
            return;
        }

        Vector2 screenPos = mouse.position.ReadValue();
        Vector3 world = Camera.main.ScreenToWorldPoint(screenPos);
        world.z = 0f;

        switch (armed)
        {
            case ArmedMode.Rain:
            {
                int n = rainController != null ? rainController.MakeRain(world) : 0;
                if (debugLogs) Debug.Log($"[DebugButtons] Rain cast at {world}, extinguished {n}.");
                break;
            }
            case ArmedMode.Fan:
            {
                bool accepted = SmokeManager.Instance != null && SmokeManager.Instance.FanPushBack();
                if (debugLogs) Debug.Log($"[DebugButtons] Fan cast — accepted={accepted}.");
                break;
            }
            case ArmedMode.Plant:
            {
                if (TreeManager.Instance == null)
                {
                    Debug.LogWarning("[DebugButtons] TreeManager not found in scene.");
                    break;
                }

                TreeEntity tree = TreeManager.Instance.TryPlant(world);

                if (tree == null)
                {
                    if (debugLogs) Debug.Log("[DebugButtons] Plant blocked — see TreeManager warning above.");
                }
                else if (debugLogs)
                {
                    Debug.Log($"[DebugButtons] Planted tree at {world}.");
                }
                break;
            }
        }

        armed = ArmedMode.None;
    }

    // --- UI button hooks ---
    public void ArmRain()
    {
        armed = ArmedMode.Rain;
        waitingForButtonRelease = true;
        if (debugLogs) Debug.Log("[DebugButtons] Rain armed — click in the world.");
    }

    public void ArmFan()
    {
        armed = ArmedMode.Fan;
        waitingForButtonRelease = true;
        if (debugLogs) Debug.Log("[DebugButtons] Fan armed — click in the world.");
    }

    public void ArmPlant()
    {
        armed = ArmedMode.Plant;
        waitingForButtonRelease = true;
        if (debugLogs) Debug.Log("[DebugButtons] Plant armed — click in the world.");
    }
}