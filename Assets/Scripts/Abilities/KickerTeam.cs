/// <summary>
/// Side of the table, always seen from this screen: <see cref="Player"/> = the rods driven here,
/// <see cref="Opponent"/> = AI rods or the other player's rods in multiplayer.
/// </summary>
public enum KickerTeam
{
    Player,
    Opponent
}

public static class KickerTeamExtensions
{
    public static KickerTeam Other(this KickerTeam team)
    {
        return team == KickerTeam.Player ? KickerTeam.Opponent : KickerTeam.Player;
    }
}
