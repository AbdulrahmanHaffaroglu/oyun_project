using UnityEngine;

/// <summary>
/// Implemented by AI enemies (drones, ground robots, turrets) that the Pulse Gun can temporarily disable.
/// While stunned an enemy must stop patrolling, aiming, firing and detecting the player.
/// </summary>
public interface IStunnable
{
    bool IsStunned { get; }

    /// <param name="duration">Seconds to stay disabled (Pulse Gun default: 3).</param>
    /// <param name="source">World position of the hit (for VFX / knock direction).</param>
    void Stun(float duration, Vector2 source);
}
