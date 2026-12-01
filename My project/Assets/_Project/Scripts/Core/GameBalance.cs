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
 public float vhsDamageGlitchSeconds=.45f, vhsShockGlitchSeconds=1.5f;
 public float[] bodyRegionHp = {30, 10, 10, 25, 80, 60, 60, 45, 45, 35, 35, 55, 55, 45, 45};
 public float painSeconds=20, shockSeconds=30, lungAfterExposure=10, lungDamagePerSecond=1,
     lungHpFloor=5, woundHpPerSecond=.5f, bodyDamageSpread=.25f, destroyedOverflow=.5f,
     fractureDamage=30, injuredLegSpeed=.6f, fracturedArmSway=1.5f, destroyedArmSway=2;
 public float armorClassStep=10, armorPenOffset=10, armorPenRange=20, armorDamageReductionPerClass=.08f,
     armorPenetratedWear=.5f, armorBlockedWear=1, armorBluntFraction=.25f, destroyedArmReload=1.4f;
 public float splitUpRadius=25, teammateArmorFactor=.7f, teammateBleedOutSeconds=90, reviveSeconds=5, revivedTorsoDamage=50, teammateShotLoudness=45, followDistance=3, radioLineSeconds=2.5f;
 public float litAmbient=.3f, outdoorLight=.6f, reloadNoiseRadius=5;
 public float grenadeHearingRadius=60, flashBlindSeconds=3, flashStunSeconds=4;
 public float distantShotMeters=35, suppressedLoudness=30, earDamageVolume=.45f;
 public int survivalMaxActive=8; public float survivalSpawnDistance=30, survivalFirstWaveSeconds=10;
 public int pocketSlots=4, sellPercent=50, survivalMilestoneEvery=5;
 public float quickHealSlowdown=1.25f, painkillerSeconds=90, hemoStimHealPerSecond=1;
 public float bandageSeconds=3, medkitSeconds=2, surgicalSeconds=8, medkitHeal=20,
     surgicalMaxHp=.7f, surgicalRestore=1f/3, injurySaturation=-85, shockBlur=1.2f;
 public float lootSearchSeconds=.45f, grenadeFuse=3.5f, grenadeRadius=6, grenadeThrowSpeed=9,
     grenadeDamage=16, survivalExtractionTime=300, survivalBreakSeconds=20, survivalSpawnClearance=12,
     gasRadius=2.5f, gasHeight=1.8f;
 public int raidSlots=12, startingCredits=12000, survivalWaveCredits=1000,
     missionFirstCredits=10000, missionReplayCredits=4000;
 public int[] itemPrices = { 100, 450, 1200, 200, 650, 6000, 500 };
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
