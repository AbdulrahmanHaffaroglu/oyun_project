using UnityEngine;

/// <summary>
/// Implemented by AI enemies that react to sound (ground robots, robo-dogs).
/// A Decoy calls <see cref="HearNoise"/> on every pulse while the listener is within its radius.
/// </summary>
public interface IHearNoise
{
    /// <param name="noisePosition">Where the sound came from - move there to investigate.</param>
    /// <param name="investigateUntil">Time.time at which the noise stops (Decoy expiry).</param>
    /// <param name="source">The emitting object (may be destroyed later - null-check it).</param>
    void HearNoise(Vector2 noisePosition, float investigateUntil, Object source);
}
