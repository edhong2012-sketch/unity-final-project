using UnityEngine;
namespace LowSignal.Core {
[CreateAssetMenu(menuName="LOW SIGNAL/Game Balance")]
public sealed class GameBalance : ScriptableObject, IMovementBalance {
 public float walk=2, adsWalk=1.3f, crouchWalk=1.2f, proneWalk=.5f, sprint=5;
 public float standEye=1.65f, crouchEye=1.1f, proneEye=.35f, step=.35f;
 public float crouchTransition=.25f, proneTransition=.8f, standProneTransition=1;
 public float sprintDuration=20, regenDelay=1.5f, regenDuration=30, aimDuration=120, aimRamp=5, aimRecovery=2;
 public float diveDistance=2.5f, diveDuration=.6f, diveCost=.2f, leanAngle=15, leanOffset=.35f, proneLeanAngle=5;
 public float standHeight=1.8f, crouchHeight=1.25f, proneHeight=.6f, radius=.25f, controllerSkinWidth=.03f, gravity=20, lookSensitivity=.09f, pitchLimit=85, leanProbe=.12f, motionResponse=12;
 public float worldFov=70, viewFov=55, adsFov=55, adsTime=.22f, bobAmount=.012f, bobFrequency=9, tiredSway=.008f;
 public float magHold=.5f, magTextDuration=1.5f, objectiveDuration=5, targetReset=4;
 public float unpenalizedWeightKg=20, maximumPenaltyWeightKg=40, maximumWeightPenalty=.3f;
 public float hospitalCondition=100, hospitalExtractionSeconds=5, hospitalInteractRange=2.2f,
     hospitalExtractionRadius=3, hospitalArrivalRadius=4, hospitalDamageFlashSeconds=.35f;
 public bool headBob=true;
 float IMovementBalance.Walk => walk;
 float IMovementBalance.AdsWalk => adsWalk;
 float IMovementBalance.CrouchWalk => crouchWalk;
 float IMovementBalance.ProneWalk => proneWalk;
 float IMovementBalance.Sprint => sprint;
 float IMovementBalance.SprintDuration => sprintDuration;
 float IMovementBalance.RegenDelay => regenDelay;
 float IMovementBalance.RegenDuration => regenDuration;
 float IMovementBalance.DiveCost => diveCost;
 float IMovementBalance.AimDuration => aimDuration;
 float IMovementBalance.AimRamp => aimRamp;
 float IMovementBalance.AimRecovery => aimRecovery;
 float IMovementBalance.CrouchTransition => crouchTransition;
 float IMovementBalance.ProneTransition => proneTransition;
 float IMovementBalance.StandProneTransition => standProneTransition;
 float IMovementBalance.UnpenalizedWeightKg => unpenalizedWeightKg;
 float IMovementBalance.MaximumPenaltyWeightKg => maximumPenaltyWeightKg;
 float IMovementBalance.MaximumWeightPenalty => maximumWeightPenalty;
}
}
