// using System;
// using System.Linq;
// using HutongGames.PlayMaker;
// using HutongGames.PlayMaker.Actions;
// using Satchel;

// namespace JadeCharmsRebalanced.CharmPatches
// {
//     public class HeavyBlowPatch : ICharmPatch
//     {
//         public string Name => "Heavy Blow Enemy Stun";

//         private const int HeavyBlowCharmID = 15;

//         public float StunnedEnemySpeed = 0.8f;
//        
//         public void Initialize() { }

//         public bool Matches(PlayMakerFSM fsm)
//         {
//             return fsm.gameObject.name == "Health" && fsm.FsmName == "Hive Health Regen";
//         }

//         public void Patch(PlayMakerFSM fsm)
//         {
//             FsmState idleState = fsm.GetValidState("Idle");
//             idleState.AddAction(new TriggerHealAction(this));
//             idleState.AddTransition("TRIGGER HEAL", "Start Recovery");

//             fsm.GetValidState("Recover 1").AddAction(new UpdateHealDelayAction(this));
//             fsm.GetValidState("Recover 2").AddAction(new UpdateHealDelayAction(this));
//         }

//         private class TriggerHealAction : FsmStateAction
//         {
//             private readonly HivebloodPatch owner;
//             public TriggerHealAction(HivebloodPatch owner) { this.owner = owner; }

//             public override void OnEnter()
//             {
//                 PlayerData pd = PlayerData.instance;
//                 if (pd.equippedCharm_29 && pd.health < pd.maxHealth && pd.health < owner.MaxHealThreshold)
//                 {
//                     Fsm.Event("TRIGGER HEAL");
//                 }
//             }
//         }

//         private class UpdateHealDelayAction : FsmStateAction
//         {
//             private readonly HivebloodPatch owner;
//             public UpdateHealDelayAction(HivebloodPatch owner) { this.owner = owner; }

//             public override void OnEnter()
//             {
//                 FloatCompare compareAction = State.Actions.OfType<FloatCompare>().FirstOrDefault();
//                 if (compareAction != null)
//                 {
//                     compareAction.float2.Value = owner.BaseHealDelay / 2f;
//                 }
//                 else
//                 {
//                     JadeCharmsRebalanced.Instance.Log($"[{owner.Name}] No FloatCompare action found in state");
//                 }
//             }
//         }
//     }
// }