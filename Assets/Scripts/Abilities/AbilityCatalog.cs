using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// All abilities that exist in the game. Built-in abilities use the values from the code; an
/// asset in a "Resources/Abilities" folder replaces the built-in ability with the same Id.
/// Instances are shared (abilities keep no state) and survive scene changes.
/// </summary>
public static class AbilityCatalog
{
    public const int LoadoutSize = 3;

    /// <summary>Loadout for new players.</summary>
    public static readonly string[] DefaultLoadout = { "power", "spin", "phase" };

    private static List<ShotAbility> abilities;

    public static IList<ShotAbility> All
    {
        get
        {
            Ensure();
            return abilities;
        }
    }

    public static ShotAbility Get(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }
        Ensure();
        for (int i = 0; i < abilities.Count; i++)
        {
            if (abilities[i].Id == id)
            {
                return abilities[i];
            }
        }
        return null;
    }

    /// <summary>Valid, distinct abilities for the given ids, filled up with the default loadout.</summary>
    public static List<ShotAbility> FromIds(IList<string> ids)
    {
        List<ShotAbility> result = new List<ShotAbility>();
        if (ids != null)
        {
            for (int i = 0; i < ids.Count && result.Count < LoadoutSize; i++)
            {
                AddUnique(result, Get(ids[i]));
            }
        }
        for (int i = 0; i < DefaultLoadout.Length && result.Count < LoadoutSize; i++)
        {
            AddUnique(result, Get(DefaultLoadout[i]));
        }
        return result;
    }

    public static List<string> ToIds(IList<ShotAbility> loadout)
    {
        List<string> ids = new List<string>();
        for (int i = 0; i < loadout.Count; i++)
        {
            if (loadout[i] != null)
            {
                ids.Add(loadout[i].Id);
            }
        }
        return ids;
    }

    private static void AddUnique(List<ShotAbility> list, ShotAbility ability)
    {
        if (ability != null && !list.Contains(ability))
        {
            list.Add(ability);
        }
    }

    private static void Ensure()
    {
        if (abilities != null)
        {
            bool intact = true;
            for (int i = 0; i < abilities.Count; i++)
            {
                if (abilities[i] == null)
                {
                    intact = false;
                    break;
                }
            }
            if (intact)
            {
                return;
            }
        }

        abilities = new List<ShotAbility>();
        Add(ScriptableObject.CreateInstance<PowerShotAbility>());
        Add(ScriptableObject.CreateInstance<SpinShotAbility>());
        Add(ScriptableObject.CreateInstance<PhaseShotAbility>());
        Add(ScriptableObject.CreateInstance<BankShotAbility>());
        Add(ScriptableObject.CreateInstance<FakeShotAbility>());

        // Tuned assets replace the built-in versions.
        ShotAbility[] assets = Resources.LoadAll<ShotAbility>("Abilities");
        for (int i = 0; i < assets.Length; i++)
        {
            for (int j = 0; j < abilities.Count; j++)
            {
                if (abilities[j].Id == assets[i].Id)
                {
                    abilities[j] = assets[i];
                    break;
                }
            }
        }
    }

    private static void Add(ShotAbility ability)
    {
        // Keep the runtime instances alive across scene loads (UnloadUnusedAssets).
        ability.hideFlags = HideFlags.HideAndDontSave;
        abilities.Add(ability);
    }
}
