using System;
using System.Collections.Generic;
using System.Reflection;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Modding;
using UnityEngine;

namespace JadeCharmsRebalanced.CharmPatches
{
    public class HeavyBlowPatch : ICharmPatch
    {
        public string Name => "Heavy Blow Enemy Stun";
        private const int HeavyBlowCharmID = 15;

        private const float StunBehaviorSpeed = 0.8f;
        private const float StunDuration = 3.0f;

        // Wait.timer is private; we nudge it backwards so net progress per frame is 0.8 * dt
        private static readonly FieldInfo WaitTimer =
            typeof(Wait).GetField("timer", BindingFlags.NonPublic | BindingFlags.Instance);

        // object ID -> the stun covering it (enemy hierarchy or projectile hierarchy)
        private static readonly Dictionary<int, StunBehavior> StunnedObjects = new();
        // all bosses are immune to stun by default
        private static readonly HashSet<string> StunImmune = new()
        {
            "Giant Fly",
            "Giant Buzzer",
            "Mawlek Body",
            "False Knight New",
            "False Knight Dream",
            "Hornet Boss 1",
            "Hornet Boss 2",
            "Mega Moss Charger",
            "Fluke Mother",
            "Mantis Lord",
            "Mega Fat Bee",
            "Hive Knight",
            "Infected Knight",
            "Lost Kin",
            "Mimic Spider",
            "Hornet Nosk",
            "Grey Prince",
            "Mantis Traitor Lord",
            "Mega Jellyfish GG", 
            "Mega Jellyfish", 
            "Mega Zombie Beam Miner",
            "Zombie Beam Miner Rematch",
            "Lobster",
            "Lancer",
            "Jar Collector",
            "Mage Knight",
            "Mage Lord",
            "Dream Mage Lord",
            "Dung Defender",
            "White Defender",
            "Black Knight",
            "Ghost Warrior No Eyes",
            "Ghost Warrior Slug",
            "Ghost Warrior Xero",
            "Ghost Warrior Marmu",
            "Ghost Warrior Galien",
            "Ghost Warrior Hu",
            "Ghost Warrior Markoth",
            "Oro",
            "Mato",
            "Sheo Boss",
            "Sly Boss",
            "Hollow Knight Boss",
            "HK Prime",
            "Grimm Boss",
            "Nightmare Grimm Boss",
            "Radiance",
            "Absolute Radiance"
        };
        // allows tuning the effectiveness of stun on specific enemies
        private static readonly Dictionary<string, float> StunResist = new() {};

        // GameObject names with "(Clone)" and trailing " (n)" stripped.
        private static string NormalizeName(string raw)
        {
            return System.Text.RegularExpressions.Regex.Replace(raw, @"(\(Clone\))|(\s*\(\d+\))|(\s+\d+$)", "").Trim();
        }

        private static bool Equipped
        {
            get
            {
                PlayerData pd = PlayerData.instance;
                return pd != null && pd.GetBool($"equippedCharm_{HeavyBlowCharmID}");
            }
        }

        public void Initialize()
        {
            On.HealthManager.TakeDamage += OnTakeDamage;
            On.HutongGames.PlayMaker.Actions.Wait.OnUpdate += SlowWait;

            On.HutongGames.PlayMaker.Actions.SpawnObjectFromGlobalPool.OnEnter +=
                (orig, self) => RunAsSpawner(self.Owner, () => orig(self));
            On.HutongGames.PlayMaker.Actions.FlingObjectsFromGlobalPool.OnEnter +=
                (orig, self) => RunAsSpawner(self.Owner, () => orig(self));
            ModHooks.ObjectPoolSpawnHook += OnPoolSpawn;

            if (WaitTimer == null)
                JadeCharmsRebalanced.Instance.Log("HeavyBlowPatch: Wait.timer field not found; waits won't be slowed.");
        }

        // We don't edit particular FSMs.
        public bool Matches(PlayMakerFSM fsm) => false;
        public void Patch(PlayMakerFSM fsm) { }

        // ---- Applying the stun ----
        private static void OnTakeDamage(On.HealthManager.orig_TakeDamage orig, HealthManager self, HitInstance hitInstance)
        {
            orig(self, hitInstance);
            
            if (hitInstance.AttackType != AttackTypes.Nail || !Equipped) return;
            if (self.hp <= 0 || IsStunImmune(self)) return;

            float multiplier = StunBehaviorSpeed;
            if (StunResist.TryGetValue(NormalizeName(self.name), out float resisted)) {multiplier = resisted;}
            // find or attach StunBehavior if it doesn't yet exist
            StunBehavior stun = self.GetComponent<StunBehavior>() ?? self.gameObject.AddComponent<StunBehavior>();
            stun.Stun(StunDuration, multiplier);

            // debug
            // JadeCharmsRebalanced.Instance.Log($"[HB] hit {self.name} stunDuration={StunDuration} multiplier={multiplier}");
        }

        private static bool IsStunImmune(HealthManager hm)
        {
            string name = NormalizeName(hm.name);
            if (StunImmune.Contains(name))
            {
                // debug
                // JadeCharmsRebalanced.Instance.Log($"[HB] {hm.name} is stun-immune");
                return true;
            }
            return false;
        }

        private static bool IsStunned(GameObject go)
        {
            // Count check first: this is the fast path for the overwhelming majority of calls.
            return StunnedObjects.Count > 0 && go != null && StunnedObjects.ContainsKey(go.GetInstanceID());
        }

        // ---- Waits ----
        private static void SlowWait(On.HutongGames.PlayMaker.Actions.Wait.orig_OnUpdate orig, Wait self)
        {
            if (StunnedObjects.Count > 0 && WaitTimer != null && !self.realTime
                && self.Owner != null
                && StunnedObjects.TryGetValue(self.Owner.GetInstanceID(), out StunBehavior stun))
            {
                float t = (float)WaitTimer.GetValue(self);
                WaitTimer.SetValue(self, t - Time.deltaTime * (1f - stun.Multiplier));
            }
            orig(self);
        }

        // ---- Projectiles ----
        private static StunBehavior _spawner;

        private static void RunAsSpawner(GameObject owner, Action run)
        {
            StunBehavior previous = _spawner;
            _spawner = null;
            if (StunnedObjects.Count > 0 && owner != null
                && StunnedObjects.TryGetValue(owner.GetInstanceID(), out StunBehavior stun))
                _spawner = stun;

            try { run(); }
            finally { _spawner = previous; }
        }

        private static GameObject OnPoolSpawn(GameObject go)
        {
            if (_spawner != null && go != null)
            {
                StunBehavior stun = go.GetComponent<StunBehavior>() ?? go.AddComponent<StunBehavior>();
                stun.Stun(_spawner.Remaining, _spawner.Multiplier);
            }
            return go;
        }

        // ---- Per-enemy stun state ----
        private class StunBehavior : MonoBehaviour
        {
            private const float MaxStepPerFrame = 1.5f; // ignore teleports

            private readonly List<int> _ids = new();
            private tk2dSpriteAnimator[] _anims = new tk2dSpriteAnimator[0];
            private Vector3 _lastPos;
            private float _expiry;
            private bool _active;

            public float Multiplier { get; private set; } = StunBehaviorSpeed;
            public float Remaining => _active ? Mathf.Max(0f, _expiry - Time.time) : 0f;

            public void Stun(float duration, float multiplier)
            {
                float expiry = Time.time + duration;
                if (_active)
                {
                    _expiry = Mathf.Max(_expiry, expiry);
                    Multiplier = Mathf.Min(Multiplier, multiplier); // keep the stronger slow
                    return;
                }

                _expiry = expiry;
                Multiplier = multiplier;
                _active = true;
                _lastPos = transform.position;

                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                {
                    int id = t.gameObject.GetInstanceID();
                    _ids.Add(id);
                    StunnedObjects[id] = this;
                }

                _anims = GetComponentsInChildren<tk2dSpriteAnimator>(true);
            }

            private void Update()
            {
                if (_active && Time.time >= _expiry)
                    Unstun();
            }

            private void LateUpdate() // must have no parameters, or Unity never calls it
            {
                if (!_active) return;

                Vector3 pos = transform.position;
                Vector3 delta = pos - _lastPos;
                if (delta.sqrMagnitude < MaxStepPerFrame * MaxStepPerFrame)
                {
                    pos = _lastPos + delta * Multiplier;
                    transform.position = pos;
                }
                _lastPos = pos;

                foreach (tk2dSpriteAnimator anim in _anims)
                {
                    if (anim != null && anim.CurrentClip != null)
                        anim.ClipFps = anim.CurrentClip.fps * Multiplier;
                }
            }

            private void Unstun()
            {
                if (!_active) return;
                _active = false;

                foreach (int id in _ids)
                {
                    // only remove entries that still point at us
                    if (StunnedObjects.TryGetValue(id, out StunBehavior owner) && owner == this)
                        StunnedObjects.Remove(id);
                }
                _ids.Clear();

                foreach (tk2dSpriteAnimator anim in _anims)
                {
                    if (anim != null)
                        anim.ClipFps = 0f; // setter resets to the clip's own fps
                }
            }

            private void OnDisable() => Unstun();
            private void OnDestroy() => Unstun();
        }
    }
}