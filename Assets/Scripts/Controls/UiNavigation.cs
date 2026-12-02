using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Makes every menu usable with a controller (and the keyboard):
///  - replaces the old StandaloneInputModule with the Input System UI module (sticks, d-pad,
///    A / Cross, B / Circle work on every controller),
///  - selects a button as soon as a controller is used in a menu and nothing is selected,
///  - clears the selection during the match so Space / Enter / A do not "click" UI buttons.
/// Lives on the KickerInput object.
/// </summary>
public class UiNavigation : MonoBehaviour
{
    private EventSystem upgraded;

    private void LateUpdate()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            return;
        }
        if (eventSystem != upgraded)
        {
            Upgrade(eventSystem);
            upgraded = eventSystem;
        }

        GameObject selected = eventSystem.currentSelectedGameObject;
        if (KickerInput.IsPlaying)
        {
            if (selected != null && !IsTextInput(selected))
            {
                eventSystem.SetSelectedGameObject(null);
            }
            return;
        }

        if (KickerInput.ActiveScheme != InputScheme.Gamepad)
        {
            return;
        }
        if (IsUsable(selected))
        {
            return;
        }
        Selectable best = FindBestSelectable();
        if (best != null)
        {
            eventSystem.SetSelectedGameObject(best.gameObject);
        }
    }

    private static void Upgrade(EventSystem eventSystem)
    {
        if (eventSystem.GetComponent<InputSystemUIInputModule>() != null)
        {
            return;
        }
        StandaloneInputModule legacy = eventSystem.GetComponent<StandaloneInputModule>();
        if (legacy != null)
        {
            legacy.enabled = false;
            Destroy(legacy);
        }
        // Added from code, the module assigns its default UI actions by itself.
        eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
    }

    private static bool IsUsable(GameObject selected)
    {
        if (selected == null || !selected.activeInHierarchy)
        {
            return false;
        }
        Selectable selectable = selected.GetComponent<Selectable>();
        return selectable != null && selectable.IsInteractable() && selectable.navigation.mode != Navigation.Mode.None;
    }

    private static bool IsTextInput(GameObject selected)
    {
        return selected.GetComponent<TMP_InputField>() != null || selected.GetComponent<InputField>() != null;
    }

    /// <summary>Top-most menu first (highest canvas order), then the button highest up on the screen.</summary>
    private static Selectable FindBestSelectable()
    {
        Selectable best = null;
        int bestOrder = int.MinValue;
        float bestY = float.MinValue;
        float bestX = float.MaxValue;

        Selectable[] all = Selectable.allSelectablesArray;
        for (int i = 0; i < all.Length; i++)
        {
            Selectable selectable = all[i];
            if (selectable == null || !selectable.IsInteractable() || selectable.navigation.mode == Navigation.Mode.None)
            {
                continue;
            }
            if (!selectable.gameObject.activeInHierarchy)
            {
                continue;
            }

            Canvas canvas = selectable.GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.enabled)
            {
                continue;
            }
            int order = canvas.rootCanvas.sortingOrder;
            Vector3 position = selectable.transform.position;

            bool better = order > bestOrder
                          || (order == bestOrder && position.y > bestY + 1f)
                          || (order == bestOrder && Mathf.Abs(position.y - bestY) <= 1f && position.x < bestX);
            if (better)
            {
                best = selectable;
                bestOrder = order;
                bestY = position.y;
                bestX = position.x;
            }
        }
        return best;
    }
}
