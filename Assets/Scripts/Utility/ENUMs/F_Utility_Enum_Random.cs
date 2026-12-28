/// <summary>How a random value is distributed between its minimum and maximum.</summary>
public enum enumRandomCurve
{
    // One roll: every value is equally likely
    Random,
    // Average of three rolls: middle values are more common than the extremes
    BellCurve,
    // Lowest of three rolls: low values are most common, fading off towards higher ones
    CliffCurve,
    // Highest of three rolls: high values are most common, fading off towards lower ones
    RampCurve
}
