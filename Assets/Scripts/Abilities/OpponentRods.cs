using System.Collections.Generic;
using UnityEngine;

/// <summary>Finds the colliders of the opponent rods: AI rods and rods not driven by the local player.</summary>
public static class OpponentRods
{
    /// <param name="shooter">Rod that took the shot (defines the attack direction).</param>
    /// <param name="includeGoalkeeper">False = the opponent rod closest to its goal is left out.</param>
    public static List<Collider> CollectColliders(KickerRodMotor shooter, bool includeGoalkeeper)
    {
        List<Transform> roots = new List<Transform>();
        AddRoots<Enemy_AI>(roots);
        AddRoots<Enemy_Defense_AI>(roots);
        AddRoots<Enemy_Goalkeeper_AI>(roots);

        KickerRodMotor[] motors = Object.FindObjectsOfType<KickerRodMotor>();
        for (int i = 0; i < motors.Length; i++)
        {
            if (!motors[i].IsDriven && !roots.Contains(motors[i].transform))
            {
                roots.Add(motors[i].transform);
            }
        }

        if (!includeGoalkeeper && shooter != null && roots.Count > 1)
        {
            // The opponent rod furthest along our attack direction guards the goal.
            Transform keeper = null;
            float furthest = float.MinValue;
            Vector3 attack = shooter.AttackDirection;
            Vector3 origin = shooter.transform.position;
            for (int i = 0; i < roots.Count; i++)
            {
                float distance = Vector3.Dot(roots[i].position - origin, attack);
                if (distance > furthest)
                {
                    furthest = distance;
                    keeper = roots[i];
                }
            }
            roots.Remove(keeper);
        }

        List<Collider> colliders = new List<Collider>();
        for (int i = 0; i < roots.Count; i++)
        {
            Collider[] found = roots[i].GetComponentsInChildren<Collider>();
            for (int j = 0; j < found.Length; j++)
            {
                // IgnoreCollision only works (and only matters) for enabled, solid colliders.
                if (found[j].enabled && !found[j].isTrigger)
                {
                    colliders.Add(found[j]);
                }
            }
        }
        return colliders;
    }

    private static void AddRoots<T>(List<Transform> roots) where T : Component
    {
        T[] found = Object.FindObjectsOfType<T>();
        for (int i = 0; i < found.Length; i++)
        {
            if (!roots.Contains(found[i].transform))
            {
                roots.Add(found[i].transform);
            }
        }
    }
}
