using HKMirror;                  // for LocateMyFSM
using HutongGames.PlayMaker;     // for PlayMakerFSM, FsmFloat
using UnityEngine;
using Modding;

namespace JadeCharmsRebalanced
{
	public static class HivebloodAnimationHelper
	{
		private static PlayMakerFSM hiveFsm;
		private const string charmNameInHUD = "Charm_Hiveblood";
		private const string fsmName = "Charm_Hiveblood";
		private const string playEventName = "PLAY";

		// These must exactly match the names you gave the two FsmFloats in the FSM:
		private const string stage1VarName = "dripStage1Duration";
		private const string stage2VarName = "dripStage2Duration";

		public static PlayMakerFSM GetHivebloodFSM()
		{
			if (hiveFsm != null)
				return hiveFsm;

			GameObject hud = GameObject.Find("UI Canvas/HUD");
			if (hud == null)
				return null;

			Transform charmTf = hud.transform.Find($"CharmSnacks/{charmNameInHUD}");
			if (charmTf == null || charmTf.gameObject == null)
				return null;

			hiveFsm = charmTf.gameObject.LocateMyFSM(fsmName);
			if (hiveFsm == null)
				Modding.Logger.Log($"[HivebloodAnimationHelper] Could not find FSM '{fsmName}'.");
			return hiveFsm;
		}

		/// <summary>
		/// Splits 'totalSeconds' into two halves, assigns them to the FSM,
		/// and then fires the PLAY event so Hiveblood will run DripDelay→LargeDrip→Spark.
		/// </summary>
		public static void PlayHivebloodAnimation(float totalSeconds)
		{
			PlayMakerFSM fsm = GetHivebloodFSM();
			if (fsm == null)
				return;

			// Split totalSeconds into two equal halves:
			float half = totalSeconds / 2f;

			// Assign the two FsmFloats:
			FsmFloat fsmStage1 = fsm.FsmVariables.FindFsmFloat(stage1VarName);
			FsmFloat fsmStage2 = fsm.FsmVariables.FindFsmFloat(stage2VarName);

			if (fsmStage1 != null)
				fsmStage1.Value = half;
			else
				Modding.Logger.Log($"[HivebloodAnimationHelper] Missing FsmFloat '{stage1VarName}'.");

			if (fsmStage2 != null)
				fsmStage2.Value = half;
			else
				Modding.Logger.Log($"[HivebloodAnimationHelper] Missing FsmFloat '{stage2VarName}'.");

			// Now send PLAY so the FSM runs: DripDelay (half), LargeDrip (half), then Spark.
			fsm.SendEvent(playEventName);
		}
	}
}
