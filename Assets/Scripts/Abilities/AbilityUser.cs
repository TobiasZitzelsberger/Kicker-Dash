using System.Collections.Generic;
using UnityEngine;

public enum ArmResult
{
    Armed,
    NotEnoughEnergy,
    Invalid
}

/// <summary>
/// Energy, loadout and armed ability of one side (local player, AI or the other player).
/// Plain C# so the same rules apply to everyone; <see cref="AbilityController"/> drives it.
/// </summary>
public class AbilityUser
{
    private readonly List<ShotAbility> loadout = new List<ShotAbility>();
    private float armedUntil;

    public AbilityUser(KickerTeam team, float maxEnergy, float startEnergy)
    {
        Team = team;
        MaxEnergy = maxEnergy;
        Energy = Mathf.Clamp(startEnergy, 0f, maxEnergy);
        ArmedSlot = -1;
    }

    public KickerTeam Team { get; private set; }
    public float Energy { get; private set; }
    public float MaxEnergy { get; private set; }

    /// <summary>The ability waiting for the next shot, null if none.</summary>
    public ShotAbility Armed { get; private set; }

    /// <summary>Loadout slot of <see cref="Armed"/>, -1 if none or unknown.</summary>
    public int ArmedSlot { get; private set; }

    public string ArmedId
    {
        get { return Armed != null ? Armed.Id : string.Empty; }
    }

    public int SlotCount
    {
        get { return loadout.Count; }
    }

    public ShotAbility GetSlot(int slot)
    {
        return slot >= 0 && slot < loadout.Count ? loadout[slot] : null;
    }

    public int SlotOf(ShotAbility ability)
    {
        return ability != null ? loadout.IndexOf(ability) : -1;
    }

    public void SetLoadout(IList<ShotAbility> abilities)
    {
        loadout.Clear();
        if (abilities != null)
        {
            for (int i = 0; i < abilities.Count; i++)
            {
                if (abilities[i] != null)
                {
                    loadout.Add(abilities[i]);
                }
            }
        }
        if (Armed != null && !loadout.Contains(Armed))
        {
            Disarm();
        }
    }

    public void Tick(float deltaTime, float regenPerSecond, float time)
    {
        AddEnergy(regenPerSecond * deltaTime);
        if (Armed != null && time > armedUntil)
        {
            Disarm();
        }
    }

    public void AddEnergy(float amount)
    {
        Energy = Mathf.Clamp(Energy + amount, 0f, MaxEnergy);
    }

    public ArmResult TryArm(ShotAbility ability, float time, float duration)
    {
        if (ability == null)
        {
            return ArmResult.Invalid;
        }
        if (Energy < ability.EnergyCost)
        {
            return ArmResult.NotEnoughEnergy;
        }
        Armed = ability;
        ArmedSlot = SlotOf(ability);
        armedUntil = time + duration;
        return ArmResult.Armed;
    }

    public void Disarm()
    {
        Armed = null;
        ArmedSlot = -1;
    }

    /// <summary>Returns the armed ability (and pays for it) if this shot may trigger it, otherwise null.</summary>
    public ShotAbility ConsumeFor(ShotInfo shot)
    {
        if (Armed == null || shot.ForwardSpeed < Armed.MinSwingSpeed || Energy < Armed.EnergyCost)
        {
            return null;
        }
        ShotAbility ability = Armed;
        Energy -= ability.EnergyCost;
        Disarm();
        return ability;
    }

    /// <summary>Multiplayer client: the host is authoritative, this only mirrors its state.</summary>
    public void SetMirror(float energy, ShotAbility armed)
    {
        Energy = Mathf.Clamp(energy, 0f, MaxEnergy);
        Armed = armed;
        ArmedSlot = SlotOf(armed);
    }
}
