using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using HutongGames.PlayMaker;

namespace JadeCharmsRebalanced.CharmPatches
{
    public partial class JonisBlessingPatch
    {
        public class GameObjectWatcher : MonoBehaviour
        {
            public JonisBlessingPatch Owner;
            public string SpellFamily;
            public string Label;

            private void OnEnable()
            {
                if (Label == null) { return; }
                JadeCharmsRebalanced.Instance.Log($"[JonisBlessing DEBUG] {Label} enabled at t-{Time.time}");
            }

            private void OnDisable()
            {
                JadeCharmsRebalanced.Instance.Log($"[JonisBlessing DEBUG] {Label} disabled at t-{Time.time}");
            }
        }

        private class DebugStateEnterAction : FsmStateAction
        {
            private readonly string stateName;
            public DebugStateEnterAction(string stateName) { this.stateName = stateName; }
            public override void OnEnter()
            {

                JadeCharmsRebalanced.Instance.Log($"[JonisBlessing DEBUG] Entered state: {stateName} at t-{Time.time}");
            }
        }
    }
}
