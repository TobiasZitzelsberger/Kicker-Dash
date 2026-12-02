using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pre-match screen to pick 3 abilities (built at runtime). The order of picking is the slot
/// order (Q / E / Space, RT / LT / RB). The game is paused while it is open.
/// </summary>
public class LoadoutMenu : MonoBehaviour
{
    private readonly List<ShotAbility> picked = new List<ShotAbility>();
    private readonly List<Button> optionButtons = new List<Button>();
    private readonly List<TextMeshProUGUI> optionLabels = new List<TextMeshProUGUI>();
    private IList<ShotAbility> options;
    private Action<List<ShotAbility>> onConfirm;
    private Button playButton;
    private TextMeshProUGUI playLabel;
    private TextMeshProUGUI askLabel;
    private float previousTimeScale = 1f;

    public static LoadoutMenu Open(IList<ShotAbility> current, Action<List<ShotAbility>> onConfirm)
    {
        Canvas canvas = UiFactory.CreateCanvas("LoadoutMenu", 60);
        LoadoutMenu menu = canvas.gameObject.AddComponent<LoadoutMenu>();
        menu.options = AbilityCatalog.All;
        menu.onConfirm = onConfirm;
        if (current != null)
        {
            for (int i = 0; i < current.Count && menu.picked.Count < AbilityCatalog.LoadoutSize; i++)
            {
                if (current[i] != null && !menu.picked.Contains(current[i]))
                {
                    menu.picked.Add(current[i]);
                }
            }
        }
        menu.Build(canvas.transform);
        menu.previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        menu.Refresh();
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(menu.playButton.gameObject);
        }
        return menu;
    }

    private void Build(Transform root)
    {
        Image dim = UiFactory.CreateImage(root, "Dim", new Color(0f, 0f, 0f, 0.6f));
        UiFactory.Stretch(dim.rectTransform, 0f);

        Image panel = UiFactory.CreateImage(root, "Panel", UiFactory.PanelColor);
        UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 900f));
        UiFactory.AddVerticalLayout(panel.gameObject, 14f, 36);

        TextMeshProUGUI title = UiFactory.CreateText(panel.transform, "CHOOSE YOUR ABILITIES", 54f, TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        UiFactory.Size(title, -1f, 70f, 1f);

        TextMeshProUGUI subtitle = UiFactory.CreateText(panel.transform,
            "Pick 3. The order is the button order: 1st = Q / RT, 2nd = E / LT, 3rd = Space / RB.", 26f, TextAlignmentOptions.Center);
        UiFactory.Size(subtitle, -1f, 70f, 1f);

        for (int i = 0; i < options.Count; i++)
        {
            ShotAbility ability = options[i];
            TextMeshProUGUI label;
            Button button = UiFactory.CreateButton(panel.transform, string.Empty, 28f, () => Toggle(ability), out label);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.rectTransform.offsetMin = new Vector2(24f, 8f);
            UiFactory.Size(button, -1f, 96f, 1f);
            optionButtons.Add(button);
            optionLabels.Add(label);
        }

        RectTransform bottom = UiFactory.CreateRect(panel.transform, "Bottom");
        UiFactory.AddHorizontalLayout(bottom.gameObject, 20f);
        UiFactory.Size(bottom, -1f, 90f, 1f);

        Button ask = UiFactory.CreateButton(bottom, string.Empty, 26f, ToggleAskBeforeMatch, out askLabel);
        UiFactory.Size(ask, 520f, 80f, 0f);

        playButton = UiFactory.CreateButton(bottom, "PLAY", 36f, Confirm, out playLabel);
        playLabel.fontStyle = FontStyles.Bold;
        UiFactory.Size(playButton, 300f, 80f, 0f);
    }

    private void Toggle(ShotAbility ability)
    {
        if (picked.Contains(ability))
        {
            picked.Remove(ability);
        }
        else
        {
            if (picked.Count >= AbilityCatalog.LoadoutSize)
            {
                picked.RemoveAt(0);
            }
            picked.Add(ability);
        }
        Refresh();
    }

    private void ToggleAskBeforeMatch()
    {
        PlayerData.save.chooseLoadoutBeforeMatch = !PlayerData.save.chooseLoadoutBeforeMatch;
        PlayerData.Persist();
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < options.Count; i++)
        {
            ShotAbility ability = options[i];
            int slot = picked.IndexOf(ability);
            Color color = ability.AbilityColor;
            UiFactory.SetButtonColor(optionButtons[i], slot >= 0
                ? new Color(color.r * 0.55f, color.g * 0.55f, color.b * 0.55f, 1f)
                : UiFactory.ButtonColor);

            string marker = slot >= 0 ? "<b>" + (slot + 1) + "</b>  " : "-  ";
            optionLabels[i].text = marker + "<b>" + ability.DisplayName + "</b>  <size=75%>(" + Mathf.RoundToInt(ability.EnergyCost)
                + " energy)</size>\n<size=75%>" + ability.Description + "</size>";
        }

        playButton.interactable = picked.Count == AbilityCatalog.LoadoutSize;
        playLabel.text = picked.Count == AbilityCatalog.LoadoutSize ? "PLAY" : picked.Count + " / " + AbilityCatalog.LoadoutSize;
        askLabel.text = PlayerData.save.chooseLoadoutBeforeMatch ? "Ask before every match: ON" : "Ask before every match: OFF";
    }

    private void Confirm()
    {
        if (picked.Count != AbilityCatalog.LoadoutSize)
        {
            return;
        }
        PlayerData.save.loadout = AbilityCatalog.ToIds(picked);
        PlayerData.Persist();

        if (Mathf.Approximately(Time.timeScale, 0f))
        {
            Time.timeScale = previousTimeScale;
        }
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        Action<List<ShotAbility>> callback = onConfirm;
        Destroy(gameObject);
        if (callback != null)
        {
            callback(new List<ShotAbility>(picked));
        }
    }
}
