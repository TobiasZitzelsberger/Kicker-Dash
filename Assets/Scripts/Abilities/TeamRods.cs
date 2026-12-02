using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds the rods of a team. <see cref="KickerTeam.Player"/>: rods driven by this screen's input.
/// <see cref="KickerTeam.Opponent"/>: AI rods and the other player's rods (everything with a
/// <see cref="RodVelocityTracker"/>) plus player rods that are not driven right now.
/// </summary>
public static class TeamRods
{
    public static List<Transform> FindRoots(KickerTeam team)
    {
        List<Transform> roots = new List<Transform>();
        KickerRodMotor[] motors = Object.FindObjectsOfType<KickerRodMotor>();

        if (team == KickerTeam.Player)
        {
            for (int i = 0; i < motors.Length; i++)
            {
                if (motors[i].IsDriven)
                {
                    roots.Add(motors[i].transform);
                }
            }
            return roots;
        }

        RodVelocityTracker[] trackers = Object.FindObjectsOfType<RodVelocityTracker>();
        for (int i = 0; i < trackers.Length; i++)
        {
            KickerRodMotor motor = trackers[i].GetComponent<KickerRodMotor>();
            if (motor != null && motor.IsDriven)
            {
                continue;
            }
            if (!roots.Contains(trackers[i].transform))
            {
                roots.Add(trackers[i].transform);
            }
        }
        for (int i = 0; i < motors.Length; i++)
        {
            if (!motors[i].IsDriven && !roots.Contains(motors[i].transform))
            {
                roots.Add(motors[i].transform);
            }
        }
        return roots;
    }

    /// <summary>
    /// Solid colliders of the given team.
    /// </summary>
    /// <param name="attackDirection">Direction of the attacking team (towards <paramref name="team"/>'s goal).</param>
    /// <param name="origin">Position of the shooting rod.</param>
    /// <param name="includeGoalkeeper">False = the rod of <paramref name="team"/> closest to its own goal is left out.</param>
    public static List<Collider> CollectColliders(KickerTeam team, Vector3 attackDirection, Vector3 origin, bool includeGoalkeeper)
    {
        List<Transform> roots = FindRoots(team);

        if (!includeGoalkeeper && roots.Count > 1)
        {
            // The rod furthest along the attack direction guards the goal.
            Transform keeper = null;
            float furthest = float.MinValue;
            for (int i = 0; i < roots.Count; i++)
            {
                float distance = Vector3.Dot(roots[i].position - origin, attackDirection);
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
}
