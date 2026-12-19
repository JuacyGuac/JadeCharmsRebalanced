using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine.UIElements.Experimental;
using HutongGames.PlayMaker;

namespace JadeCharmsRebalanced
{
    /// <summary>
    /// Shape that every charm's FSM patch must follow. Contains no logic —
    /// just the contract the dispatcher in JadeCharmsRebalanced.cs relies on.
    /// </summary>
    public interface ICharmPatch
    {
        /// <summary>Human-readable name, used for logging and the "already patched" check.</summary>
        string Name { get; }

        /// <summary>Called once at mod load, for this patch to set up any hooks it needs
        /// beyond the shared FSM dispatcher (e.g. ModHooks subscriptions).</summary>
        void Initialize();

        /// <summary>Return true if this FSM is the one this charm needs to edit.</summary>
        bool Matches(PlayMakerFSM fsm);

        /// <summary>Dispatcher guarantees this is called at most once per FSM instance. Apply the edit. </summary>
        void Patch(PlayMakerFSM fsm);
    }
}