using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Security.Policy;
using HKMirror.Hooks.OnHooks;
using HutongGames.PlayMaker;
using Modding;
using Satchel;
using UnityEngine;
using UnityEngine.Timeline;

namespace JadeCharmsRebalanced.CharmPatches
{
    public partial class JonisBlessingPatch : ICharmPatch
    {
        public string Name => "Joni's Blessing Spell Streak Lifesteal";

        private const int JonisBlessingCharmID = 27;
        private const int QuickFocusCharmID = 7;
        private const int DeepFocusCharmID = 34;
        private const int HeartCharmID = 23;
        private Queue<float> ComboTracker = new Queue<float>();
        private int ComboRequired {
            get{
                PlayerData pd = PlayerData.instance;
                if (pd.GetBool($"equippedCharm_{QuickFocusCharmID}") && pd.GetBool($"equippedCharm_{DeepFocusCharmID}")) {return 3;}
                else if (pd.GetBool($"equippedCharm_{QuickFocusCharmID}")) {return 2;} 
                else if (pd.GetBool($"equippedCharm_{DeepFocusCharmID}")) {return 4;}  
                else {return 3;}
            }
        }
        private int MasksHealed {
            get{
                PlayerData pd = PlayerData.instance;
                if (pd.GetBool($"equippedCharm_{DeepFocusCharmID}")) {return 2;}
                return 1;
            }
        }
        private float ComboWindowSeconds = 10f;
        private readonly Dictionary<String, HitMarker> HitMarkerLibrary = new() {
                { "Quake", new HitMarker() },
                { "Scream", new HitMarker() },
        };
        private PlayMakerFSM blueHealthControlFsm;
        //P2 give deep focus a synergy to have a longer heal window, but a longer combo requirement, and heal 2 masks
        //P2 give quick focus a synergy to speed up spellcasting tick speed?

        // --- Bonus health granted when benching ---
        private float JonisBaseHealthMult = 1f; // multiplier on base health
        // --- Lifesteal-specific ceiling, represents how many masks lifesteal can bring you up to ---
        private float JonisMaxLifestealMult = 1.4f; // multiplier on base health
        public int JonisMaxLifesteal { get; set; } // auto-property, identical behavior, less code



        public void Initialize()
        {
            ModHooks.CharmUpdateHook += OnCharmUpdate;
            On.HealthManager.TakeDamage += OnDealDamage;
            ModHooks.AfterTakeDamageHook += OnTakeDamage;
            ModHooks.SceneChanged += OnSceneChanged;
        }

        private void OnCharmUpdate(PlayerData pd, HeroController hc)
        {
            if (!pd.GetBool($"equippedCharm_{JonisBlessingCharmID}"))
            {
                return;
            }

            int baseHealth = GetEffectiveBaseHealth(pd);

            int newJoniHealthBlue = Mathf.CeilToInt(baseHealth * JonisBaseHealthMult) - 1;  // we need to manually calculate and override joni health
            pd.SetInt("joniHealthBlue", newJoniHealthBlue);

            JonisMaxLifesteal = Mathf.CeilToInt(baseHealth * JonisMaxLifestealMult);
        }

        private int GetEffectiveBaseHealth(PlayerData pd)
        {
            int baseMasks = pd.GetInt("maxHealthBase");
            if (pd.GetBool($"equippedCharm_{HeartCharmID}") && !pd.GetBool($"brokenCharm_{HeartCharmID}"))
            {
                baseMasks += 2;
            }
            return baseMasks;
        }

        private void RegisterHit(string spellFamily)
        {
            PlayerData pd = PlayerData.instance;
            if (!pd.GetBool($"equippedCharm_{JonisBlessingCharmID}")) { return; }
            if ((pd.health + pd.healthBlue) >= JonisMaxLifesteal) { return; }

            float now = Time.time;
            while (ComboTracker.Count > 0 && ComboTracker.Peek() < now - ComboWindowSeconds)
            {
                ComboTracker.Dequeue();
            }
            ComboTracker.Enqueue(now);
            JadeCharmsRebalanced.Instance.Log($"[JonisBlessing] Registered {spellFamily} hit at t-{now}, streak={ComboTracker.Count}");
            if (ComboTracker.Count >= ComboRequired)
            {
                ComboTracker.Clear();
                JadeCharmsRebalanced.Instance.Log("[JonisBlessing] Combo complete, adding health, clearing combo tracker");
                for (int i = 0; i < MasksHealed; i++){
                    blueHealthControlFsm?.SendEvent("ADD BLUE HEALTH");
                }
            }
        }

        public void RegisterMiss(string spellFamily)
        {
            ComboTracker.Clear();
        }

        public int OnTakeDamage(int hazardType, int damageAmount)
        {
            JadeCharmsRebalanced.Instance.Log($"[JonisBlessing] Took Damage - Combo Interrupted");
            ComboTracker.Clear();
            return damageAmount;
        }

        public void OnSceneChanged(string sceneName)
        {
            ComboTracker.Clear();
        }

        private void OnDealDamage(On.HealthManager.orig_TakeDamage orig, HealthManager self, HitInstance hitInstance)
        {
            orig(self, hitInstance);

            if (hitInstance.AttackType != AttackTypes.Spell) { return; }

            string srcName = hitInstance.Source?.name ?? "";
            string parentName = hitInstance.Source?.transform.parent?.name ?? "";

            if (srcName.Contains("Fireball"))
                HandleHit(hitInstance, "Fireball");
            else if (parentName.Contains("Scr Heads"))
                HandleHit(hitInstance, "Scream");
            else if (srcName.Contains("Q Fall Damage") || parentName.Contains("Q Slam") || parentName.Contains("Q Mega"))
                HandleHit(hitInstance, "Quake");
            else JadeCharmsRebalanced.Instance.Log($"[JonisBlessing] Spell source not recognized: srcName: {srcName}, parentName: {parentName}");
        }

        private void HandleHit(HitInstance hitInstance, String spellFamily)
        {
            HitMarker marker;
            if (spellFamily == "Fireball") { marker = GetFireballHitMarker(hitInstance); }
            else { marker = HitMarkerLibrary[spellFamily]; }

            if (!marker.HasHit)
            {
                marker.HasHit = true;
                RegisterHit(spellFamily);
            } else
            {
                JadeCharmsRebalanced.Instance.Log($"[JonisBlessing] Duplicate {spellFamily} Hit - Ignored");
            }
        }
        
        // fireball hitmarkers are attached to the gameObject instead of JonisBlessingPatch HitMarkerLibrary, since multiple instances of fireballs can coexist
        private HitMarker GetFireballHitMarker(HitInstance hitInstance)
        {
            GameObject castObject = hitInstance.Source?.transform.parent != null
                ? hitInstance.Source.transform.parent.gameObject
                : hitInstance.Source?.gameObject;
            if (castObject == null) { JadeCharmsRebalanced.Instance.Log("[JonisBlessing] ERROR Fireball hit but Source was null, can't attribute cast"); }

            HitMarker marker = castObject.GetComponent<HitMarker>();
            if (marker == null) { JadeCharmsRebalanced.Instance.Log("[JonisBlessing] ERROR FOR SOME REASON THIS FIREBALL DIDN'T GET A HITMARKER ATTACHED ON CREATION"); }
            return marker;
        }

        public bool Matches(PlayMakerFSM fsm) {
            return (fsm.gameObject.name == "Knight" && fsm.FsmName == "Spell Control")
                    || (fsm.gameObject.name == "Health" && fsm.FsmName == "Blue Health Control")
                    || fsm.FsmName == "Fireball Control"
                    || fsm.FsmName.Contains("Hit Box Control")  // Q Slam / Q Slam 2 / Q Mega hitboxes / Scr Heads
                    || fsm.gameObject.name.Contains("Scr Heads");
        }

        // TODO: FIND THE DAMAGE INTERRUPT CONTROL PATH FOR QUAKE
        public void Patch(PlayMakerFSM fsm)
        {
            if (fsm.gameObject.name == "Health" && fsm.FsmName == "Blue Health Control")
            {
                blueHealthControlFsm = fsm;
            }
            if (fsm.gameObject.name == "Knight" && fsm.FsmName == "Spell Control")
            {
                fsm.GetValidState("Quake Antic").AddAction(new SpellCastStartAction(this, "Quake"));
                fsm.GetValidState("Scream Antic1").AddAction(new SpellCastStartAction(this, "Scream"));
                fsm.GetValidState("Scream Antic2").AddAction(new SpellCastStartAction(this, "Scream"));
                fsm.GetValidState("SG Antic").AddAction(new SpellCastStartAction(this, "Scream"));  // I think this might only happen when acquiring howling wraiths for the first time, rather than being a normal part of the control flow
            }
            if (fsm.FsmName.Contains("Hit Box Control"))
            {
                if (fsm.gameObject.name == "Q Slam")
                {
                    // Level 1 Quake spawns only "Q Slam" — no Q Mega — so this is the natural end.
                    fsm.GetValidState("Deactivate Hit").AddAction(new SpellCastEndAction(this, "Quake", () => HitMarkerLibrary["Quake"].HasHit));
                }
                else if (fsm.gameObject.name == "Q Mega")
                {
                    // Level 2 Quake spawns Q Slam 2 first and Q Mega, but we only capture Q Mega since it resolves strictly after Q Slam 2
                    // If that ordering turns out to be inconsistent/non-deterministic, this needs revisiting
                    fsm.GetValidState("Deactivate Hit").AddAction(new SpellCastEndAction(this, "Quake", () => HitMarkerLibrary["Quake"].HasHit));
                }
                else if (fsm.gameObject.name == "Scr Heads")
                {
                    fsm.GetValidState("Deactivate Hit").AddAction(new SpellCastEndAction(this, "Scream", () => HitMarkerLibrary["Scream"].HasHit));
                }
            }
            if (fsm.gameObject.name.Contains("Scr Heads"))
            {
                if (fsm.FsmName == "Deactivate on Hit")
                {
                    fsm.GetValidState("State 2").AddAction(new SpellCastEndAction(this, "Scream", () => HitMarkerLibrary["Scream"].HasHit));
                }
                if (fsm.FsmName == "FSM" && fsm.gameObject.name == "Scr Heads 2")
                {
                    fsm.GetValidState("Destroy").AddAction(new SpellCastEndAction(this, "Scream", () => HitMarkerLibrary["Scream"].HasHit));
                }
            }
            if (fsm.FsmName == "Fireball Control")
            {
                HitMarker marker = fsm.gameObject.GetComponent<HitMarker>() ?? fsm.gameObject.AddComponent<HitMarker>();  // find or create marker if it doesn't exist
                marker.Owner = this;

                if (fsm.gameObject.name.Contains("Fireball2 Spiral"))
                {
                    fsm.GetValidState("Idle").AddAction(new FireballCastStartAction(marker));
                    fsm.GetValidState("Shrink").AddAction(new FireballCastEndAction(marker));
                }
                else
                {
                    fsm.GetValidState("Pause").AddAction(new FireballCastStartAction(marker));
                    fsm.GetValidState("Wall Impact").AddAction(new FireballCastEndAction(marker));
                    fsm.GetValidState("Dissipate").AddAction(new FireballCastEndAction(marker));
                }
            }
        }

        private class FireballCastStartAction: FsmStateAction
        {
            private readonly HitMarker marker;
            public FireballCastStartAction(HitMarker marker) { this.marker = marker; }

            public override void OnEnter()
            {
                marker.HasHit = false;
                JadeCharmsRebalanced.Instance.Log($"[JonisBlessing] Fireball cast start at t-{Time.time}");
            }
        }

        private class FireballCastEndAction : FsmStateAction
        {
            private readonly HitMarker marker;
            public FireballCastEndAction(HitMarker marker) { this.marker = marker; }      
            public override void OnEnter()
            {
                JadeCharmsRebalanced.Instance.Log($"[JonisBlessing] Fireball cast end at t-{Time.time}, {(marker.HasHit ? "HIT" : "MISS")}");
                if (!marker.HasHit)
                {
                    marker.Owner?.RegisterMiss("Fireball");
                }
            }
        }

        private class SpellCastStartAction : FsmStateAction
        {
            private readonly JonisBlessingPatch owner;
            private readonly string spellFamily;

            public SpellCastStartAction(JonisBlessingPatch owner, string spellFamily)
            {
                this.owner = owner;
                this.spellFamily = spellFamily;
            }

            public override void OnEnter()
            {
                if (owner.HitMarkerLibrary.TryGetValue(spellFamily, out HitMarker marker))
                {
                    marker.HasHit = false;
                }

                JadeCharmsRebalanced.Instance.Log($"[JonisBlessing] {spellFamily} cast started at t-{Time.time}");
            }
        }


        private class SpellCastEndAction : FsmStateAction
        {
            private readonly JonisBlessingPatch owner;
            private readonly string spellFamily;
            private readonly Func<bool> hasHitCheck;

            public SpellCastEndAction(JonisBlessingPatch owner, string spellFamily, Func<bool> hasHitCheck)
            {
                this.owner = owner;
                this.spellFamily = spellFamily;
                this.hasHitCheck = hasHitCheck;
            }

            public override void OnEnter()
            {
                bool landed = hasHitCheck();
                JadeCharmsRebalanced.Instance.Log($"[JonisBlessing] {spellFamily} cast ended at t-{Time.time}, {(landed ? "HIT" : "MISS")}");
                if (!landed)
                    owner.RegisterMiss(spellFamily);
            }
        }
    }
}
