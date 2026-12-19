using UnityEngine;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Anything a punch can hit. The attacker doesn't need to know if it hit the player or an enemy:
    /// each one decides for itself what happens (block, dodge, stagger). Course concept: interfaces.
    /// </summary>
    public interface IHittable
    {
        /// <summary>Returns true if the hit landed (false = dodged or ignored).</summary>
        bool ReceiveHit(float damage, Transform attacker);
    }
}
