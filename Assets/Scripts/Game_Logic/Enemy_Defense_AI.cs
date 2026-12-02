/// <summary>
/// AI defence rod: stays 3 units to the side of the ball so one of its two figures covers it
/// (switches side near the edge). Logic: <see cref="EnemyRodAI"/>.
/// </summary>
public class Enemy_Defense_AI : EnemyRodAI
{
    protected override float TargetX(float ballX)
    {
        float x = ballX - 3f;
        if (x < left)
            x += 6f;
        // The old script stopped moving when the target was still left of the range; the base
        // class now clamps it to the range instead.
        return x;
    }
}
