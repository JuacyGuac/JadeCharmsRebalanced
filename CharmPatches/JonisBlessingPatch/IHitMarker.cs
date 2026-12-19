using System.Collections.Generic;

namespace JadeCharmsRebalanced.CharmPatches
{
    /// <summary>
    /// Attached to an instance of a spell
    /// tracks whether, when, and how many times a spell has hit
    /// </summary>
    public interface IHitMarker
    {
        bool HasHit { get; set; }
        // List<float> HitAtT { get; set; }  // would be nice as a P2. seems like a natural property of a HitMarker
    }
}