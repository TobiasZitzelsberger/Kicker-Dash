using System;
using System.Collections.Generic;

/// <summary>
/// Score of the running match as numbers instead of comparing the scoreboard text with "5".
/// Every <see cref="Goal_Script"/> registers itself; <see cref="GoalScored"/> fires for each goal.
/// </summary>
public static class MatchScore
{
    /// <summary>Goals needed to win a match.</summary>
    public static int GoalLimit = 5;

    /// <summary>Raised after a goal was counted. The argument is the goal the ball went into.</summary>
    public static event Action<Goal_Script> GoalScored;

    private static readonly List<Goal_Script> goals = new List<Goal_Script>();

    /// <summary>Highest score of all goals in the loaded scene.</summary>
    public static int HighestScore
    {
        get
        {
            int highest = 0;
            for (int i = 0; i < goals.Count; i++)
            {
                if (goals[i] != null && goals[i].Score > highest)
                {
                    highest = goals[i].Score;
                }
            }
            return highest;
        }
    }

    /// <summary>True as soon as one side reached <see cref="GoalLimit"/> (host / single player).</summary>
    public static bool LimitReached
    {
        get { return HighestScore >= GoalLimit; }
    }

    /// <summary>For scores that only exist as text, e.g. on the multiplayer client.</summary>
    public static bool LimitReachedByText(string scoreA, string scoreB)
    {
        return Parse(scoreA) >= GoalLimit || Parse(scoreB) >= GoalLimit;
    }

    public static void Register(Goal_Script goal)
    {
        if (goal != null && !goals.Contains(goal))
        {
            goals.Add(goal);
        }
    }

    public static void Unregister(Goal_Script goal)
    {
        goals.Remove(goal);
    }

    public static void NotifyGoal(Goal_Script goal)
    {
        Action<Goal_Script> handler = GoalScored;
        if (handler != null)
        {
            handler(goal);
        }
    }

    private static int Parse(string text)
    {
        int value;
        return int.TryParse(text, out value) ? value : 0;
    }
}
