using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ability HUD (uGUI, built at runtime): energy bar, three slots that are also touch buttons,
/// "opponent armed" warning and the big call-outs. Created by <see cref="AbilityController"/>.
/// </summary>
public class AbilityHud : MonoBehaviour
{
    private static AbilityHud instance;

    private AbilityController controller;
    private Canvas canvas;
    private RectTransform panel;
    private RectTransform energyFill;
    private readonly Button[] slotButtons = new Button[AbilityCatalog.LoadoutSize];
    private readonly Image[] slotImages = new Image[AbilityCatalog.LoadoutSize];
    private readonly TextMeshProUGUI[] slotLabels = new TextMeshProUGUI[AbilityCatalog.LoadoutSize];
    private TextMeshProUGUI opponentLabel;
    private TextMeshProUGUI messageLabel;
    private float messageUntil;

    /// <summary>True if the screen point lies on the HUD (touches there do not move the rods).</summary>
    public static bool IsOverHud(Vector2 screenPoint)
    {
        if (instance == null || instance.canvas == null || !instance.canvas.enabled)
        {
            return false;
        }
        return RectTransformUtility.RectangleContainsScreenPoint(instance.panel, screenPoint, null);
    }

    public static AbilityHud Create(AbilityController controller)
    {
        Canvas canvas = UiFactory.CreateCanvas("AbilityHud", 20);
        AbilityHud hud = canvas.gameObject.AddComponent<AbilityHud>();
        hud.controller = controller;
        hud.canvas = canvas;
        hud.Build();
        return hud;
    }

    public void ShowMessage(string text, Color color, float duration)
    {
        if (messageLabel == null)
        {
            return;
        }
        messageLabel.text = text;
        messageLabel.color = color;
        messageUntil = Time.unscaledTime + duration;
    }

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Build()
    {
        Transform root = canvas.transform;

        // Panel at the bottom centre
        Image background = UiFactory.CreateImage(root, "Panel", new Color(0f, 0f, 0f, 0.55f));
        panel = background.rectTransform;
        UiFactory.Place(panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(760f, 150f));

        Image energyBack = UiFactory.CreateImage(panel, "Energy", new Color(1f, 1f, 1f, 0.15f));
        RectTransform energyRect = energyBack.rectTransform;
        energyRect.anchorMin = new Vector2(0f, 1f);
        energyRect.anchorMax = new Vector2(1f, 1f);
        energyRect.pivot = new Vector2(0.5f, 1f);
        energyRect.offsetMin = new Vector2(16f, -30f);
        energyRect.offsetMax = new Vector2(-16f, -14f);
        energyBack.raycastTarget = false;

        Image fill = UiFactory.CreateImage(energyRect, "Fill", new Color(1f, 0.85f, 0.2f, 0.95f));
        energyFill = fill.rectTransform;
        energyFill.anchorMin = Vector2.zero;
        energyFill.anchorMax = new Vector2(0f, 1f);
        energyFill.offsetMin = Vector2.zero;
        energyFill.offsetMax = Vector2.zero;
        fill.raycastTarget = false;

        RectTransform slots = UiFactory.CreateRect(panel, "Slots");
        slots.anchorMin = Vector2.zero;
        slots.anchorMax = Vector2.one;
        slots.offsetMin = new Vector2(16f, 12f);
        slots.offsetMax = new Vector2(-16f, -40f);
        HorizontalLayoutGroup layout = UiFactory.AddHorizontalLayout(slots.gameObject, 12f);
        layout.childForceExpandWidth = true;

        for (int i = 0; i < slotButtons.Length; i++)
        {
            int slot = i;
            TextMeshProUGUI label;
            Button button = UiFactory.CreateButton(slots, string.Empty, 24f, () => controller.RequestArm(slot), out label);
            UiFactory.DisableNavigation(button);
            slotButtons[i] = button;
            slotImages[i] = (Image)button.targetGraphic;
            slotLabels[i] = label;
        }

        opponentLabel = UiFactory.CreateText(root, string.Empty, 30f, TextAlignmentOptions.Center);
        UiFactory.Place(opponentLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 180f), new Vector2(900f, 44f));
        opponentLabel.fontStyle = FontStyles.Bold;

        messageLabel = UiFactory.CreateText(root, string.Empty, 72f, TextAlignmentOptions.Center);
        UiFactory.Place(messageLabel.rectTransform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1600f, 120f));
        messageLabel.fontStyle = FontStyles.Bold;
    }

    private void LateUpdate()
    {
        bool visible = controller != null && controller.ShowHud && Time.timeScale > 0f && !controller.IsLoadoutOpen;
        if (canvas.enabled != visible)
        {
            canvas.enabled = visible;
        }
        if (!visible)
        {
            return;
        }

        AbilityUser user = controller.LocalUser;
        energyFill.anchorMax = new Vector2(Mathf.Clamp01(user.Energy / user.MaxEnergy), 1f);

        for (int i = 0; i < slotButtons.Length; i++)
        {
            ShotAbility ability = user.GetSlot(i);
            bool show = ability != null;
            if (slotButtons[i].gameObject.activeSelf != show)
            {
                slotButtons[i].gameObject.SetActive(show);
            }
            if (!show)
            {
                continue;
            }

            bool armed = user.Armed == ability;
            bool affordable = user.Energy >= ability.EnergyCost;
            Color tint = ability.AbilityColor;
            slotImages[i].color = armed ? tint : new Color(tint.r, tint.g, tint.b, affordable ? 0.4f : 0.12f);

            if (armed)
            {
                slotLabels[i].text = ability.DisplayName + "\n<size=80%>READY - shoot!</size>";
                slotLabels[i].color = Color.black;
            }
            else
            {
                string hint = KickerInput.GetAbilityHint(i);
                string prefix = hint.Length > 0 ? "<size=75%>[" + hint + "]</size> " : string.Empty;
                slotLabels[i].text = prefix + ability.DisplayName + "\n<size=75%>" + Mathf.RoundToInt(ability.EnergyCost) + " energy</size>";
                slotLabels[i].color = affordable ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        ShotAbility opponentArmed = controller.OtherUser.Armed;
        opponentLabel.text = opponentArmed != null ? "Opponent: " + opponentArmed.DisplayName + " ready!" : string.Empty;
        if (opponentArmed != null)
        {
            opponentLabel.color = opponentArmed.AbilityColor;
        }

        if (messageLabel.text.Length > 0 && Time.unscaledTime > messageUntil)
        {
            messageLabel.text = string.Empty;
        }
    }
}
