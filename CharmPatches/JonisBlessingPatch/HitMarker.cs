using UnityEngine;

namespace JadeCharmsRebalanced.CharmPatches
{
    /// <summary>
    /// Attached to a spell cast's GameObject to dedup multi-hit spells
    /// so one cast only ever counts as one spell hit for the JonisBlessing combo tracker.
    /// </summary>
    public class HitMarker : MonoBehaviour, IHitMarker
    {
        public JonisBlessingPatch Owner;
        public bool HasHit { get; set; }
    }
}