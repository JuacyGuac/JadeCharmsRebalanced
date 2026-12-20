using System;
using System.Collections.Generic;
using Modding;
using JadeCharmsRebalanced.CharmPatches;

namespace JadeCharmsRebalanced
{
    public class JadeCharmsRebalanced : Mod
    {
        public static JadeCharmsRebalanced Instance { get; private set; }
        public JadeCharmsRebalanced() : base("JadeCharmsRebalanced") { }

        public override string GetVersion()
        {
            return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString();
        }

        private readonly List<ICharmPatch> charmPatches = new()
        {
            new JonisBlessingPatch(),
            new HivebloodPatch(),
            new HeavyBlowPatch(),
        };

        private class PatchedMarker : UnityEngine.MonoBehaviour
        {
            public HashSet<string> AppliedPatchNames = new();
        }

        public override void Initialize()
        {
            Instance = this;
            On.PlayMakerFSM.OnEnable += OnFsmEnable;

            foreach (ICharmPatch patch in charmPatches)
            {
                try
                {
                    patch.Initialize();
                }
                catch (Exception e)
                {
                    Log($"Charm patch '{patch.Name}' failed to initialize: {e}");
                }
            }

            Log($"JadeCharmsRebalanced Initialized! ({charmPatches.Count} charm patch(es) registered)");
        }

        // Every time an FSM is enabled, we're going to check against our CharmPatches to see if we need to patch it
        private void OnFsmEnable(On.PlayMakerFSM.orig_OnEnable orig, PlayMakerFSM self)
        {
            orig(self);

            foreach (ICharmPatch patch in charmPatches)
            {
                try
                {
                    if (!patch.Matches(self))
                        continue;

                    var marker = self.gameObject.GetComponent<PatchedMarker>()  // recall that patchedMarker is just a Set data structure that we've attached to a gameobject
                                 ?? self.gameObject.AddComponent<PatchedMarker>();

                    string patchKey = $"{patch.Name}:{self.FsmName}";
                    if (marker.AppliedPatchNames.Contains(patchKey))
                        continue;

                    patch.Patch(self);
                    marker.AppliedPatchNames.Add(patchKey);
                    // Log($"Applied charm patch: {patch.Name} -> {self.gameObject.name}/{self.FsmName}");
                }
                catch (Exception e)
                {
                    Log($"Charm patch '{patch.Name}' failed on {self.gameObject.name}/{self.FsmName}: {e}");
                }
            }
        }
    }
}