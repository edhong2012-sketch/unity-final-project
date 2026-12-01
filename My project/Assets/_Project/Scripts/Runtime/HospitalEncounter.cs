using System.Linq;
using LowSignal.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LowSignal
{
    public sealed class HospitalEncounter : MonoBehaviour
    {
        [SerializeField] FpsPrototype player;
        [SerializeField] Transform[] entrances;
        [SerializeField] Transform keycard, gate, lab, sample, extraction;
        [SerializeField] HospitalGuard[] guards;
        [SerializeField] TMP_Text resumeLabel;
        [SerializeField] Image damageFlash;
        [SerializeField, TextArea] string deploymentInstructions;

        HospitalRun run;
        bool deployed, launchedFromMenu, survival, savedResult;
        float flashTime, survivalElapsed, waveBreak;
        int waves;
        RaidSupplies supplies;

        public bool HasDeployed => deployed;
        internal HospitalGuard[] Guards => guards;
        public bool InGas
        {
            get
            {
                Vector3 offset = player.transform.position - sample.position;
                return Mathf.Abs(offset.y) < player.balance.gasHeight &&
                    new Vector2(offset.x, offset.z).sqrMagnitude < player.balance.gasRadius * player.balance.gasRadius;
            }
        }

        public HospitalRun Run => run;

        public void Configure(FpsPrototype controller, Transform[] entryPoints, Transform key,
            Transform door, Transform labPoint, Transform caseObject, Transform extractionPoint,
            HospitalGuard[] encounterGuards)
        {
            player = controller;
            entrances = entryPoints;
            keycard = key;
            gate = door;
            lab = labPoint;
            sample = caseObject;
            extraction = extractionPoint;
            guards = encounterGuards;
        }

        public void ConfigureMenu(TMP_Text label, Image flash)
        {
            resumeLabel = label;
            damageFlash = flash;
            deploymentInstructions = player.instructions.text;
        }

        void Awake()
        {
            run = new HospitalRun(player.balance.hospitalCondition, player.balance.hospitalExtractionSeconds);
            gate.GetComponent<NavMeshObstacle>().enabled = true;
        }

        void Start()
        {
            launchedFromMenu = RaidSession.ConsumeDeployment();
            survival = launchedFromMenu && RaidSession.Mode == RaidMode.Survival;
            supplies = new RaidSupplies(transform, RaidEnemy.All.ToArray(), SceneMaterial(sample), new SeededRandom(System.Environment.TickCount));
            var gasMarker = new GameObject("Contaminated air");
            gasMarker.transform.SetParent(sample.parent, true);
            gasMarker.transform.position = sample.position + Vector3.up * 1.15f;
            var warning = gasMarker.AddComponent<TextMeshPro>();
            warning.font = player.rec.font;
            warning.fontSize = 2;
            warning.alignment = TextAlignmentOptions.Center;
            warning.color = new Color(1f, .65f, .29f);
            warning.text = "CONTAMINATED AIR";
            warning.rectTransform.sizeDelta = new Vector2(4, .55f);
            gasMarker.transform.rotation = sample.rotation;
            if (survival)
            {
                gate.gameObject.SetActive(false);
                keycard.gameObject.SetActive(false);
                sample.gameObject.SetActive(false);
                deploymentInstructions = deploymentInstructions.Replace("CLEAN ROOM", "SURVIVAL");
            }

            var ui = new DeskUi(player.rec.font);
            ui.Button(player.pausePanel.transform, "Main Menu", new Rect(50, 620, 225, 48), ReturnToMenu);
            if (launchedFromMenu) StartOrRestart();
        }

        internal static Material SceneMaterial(Transform source)
        {
            var renderer = source ? source.GetComponentInChildren<Renderer>(true) : null;
            return renderer ? renderer.sharedMaterial : null;
        }

        public void ReturnToMenu()
        {
            if (deployed && run.Result == HospitalResult.InProgress)
                RaidSession.Complete(player.balance, HospitalResult.Killed, waves);
            SceneManager.LoadScene(OperationsMenu.MenuScene);
        }

        public void StartOrRestart()
        {
            if (run.Result != HospitalResult.InProgress)
            {
                SceneManager.LoadScene(launchedFromMenu ? OperationsMenu.MenuScene : gameObject.scene.path);
                return;
            }

            if (!deployed)
            {
                RoomZone.ResetChecks();
                int index = 0;
                foreach (var mate in Teammate.Active.ToArray())
                    mate.Deploy(player.transform.position - player.transform.forward * 1.5f + player.transform.right * (index++ == 0 ? -1.2f : 1.2f));
            }
            deployed = true;
            player.Resume();
        }

        public void ShowMenu()
        {
            // OnEnable may run before the encounter's Awake.
            var result = run?.Result ?? HospitalResult.InProgress;
            resumeLabel.text = result == HospitalResult.InProgress
                ? (deployed ? "RESUME" : "DEPLOY")
                : (launchedFromMenu ? "OPERATIONS" : "REDEPLOY");

            player.instructions.text = result switch
            {
                HospitalResult.Extracted when survival => $"SURVIVAL COMPLETE\n\nWaves cleared  {waves}. Extracted at the loading dock.",
                HospitalResult.Extracted => "CLEAN ROOM COMPLETE\n\nSample secured. Extracted at the loading dock.",
                HospitalResult.MissingSample => "MISSION FAILED\n\nYou extracted without the sample case.",
                HospitalResult.Killed => "KILLED IN ACTION\n\nThe Clean Room operation ended inside St. Aldric.",
                _ => deploymentInstructions
            };
        }

        public void HearShot(Vector3 source, float loudness)
        {
            foreach (var enemy in RaidEnemy.All) enemy.HearNoise(source, loudness);
        }

        public void HearNoise(Vector3 source, float radius)
        {
            foreach (var enemy in RaidEnemy.All) enemy.HearNoise(source, radius);
        }

        internal void OnConditionDamage(bool flash = true)
        {
            run.InterruptExtraction();
            if (flash)
            {
                flashTime = player.balance.hospitalDamageFlashSeconds;
                VhsController.Pulse(player.balance.vhsDamageGlitchSeconds);
            }
            if (!player.Condition.Dead) return;
            run.Kill();
            Finish();
        }

        void Finish()
        {
            if (!savedResult)
            {
                savedResult = true;
                RaidSession.Complete(player.balance, run.Result, waves);
            }
            player.SetPaused(true);
        }

        public void Tick(float dt, bool pressed, bool held)
        {
            if (survival)
            {
                TickSurvival(dt, held);
                return;
            }
            var balance = player.balance;
            if (run.Stage == HospitalStage.Entry)
                foreach (var entry in entrances)
                    if (Near(entry, balance.hospitalArrivalRadius))
                    {
                        run.EnterHospital();
                        break;
                    }
            if (Near(lab, balance.hospitalArrivalRadius)) run.EnterLab();

            bool nearKeycard = Available(keycard);
            bool nearGate = Available(gate, gate);
            bool nearSample = Available(sample);
            bool nearExtraction = run.HasKeycard && Near(extraction, balance.hospitalExtractionRadius);

            if (pressed && nearKeycard)
            {
                run.TakeKeycard();
                keycard.gameObject.SetActive(false);
                nearKeycard = false;
            }
            else if (pressed && nearGate && run.HasKeycard)
            {
                gate.gameObject.SetActive(false);
                nearGate = false;
            }
            else if (pressed && nearSample && run.Stage == HospitalStage.Sample)
            {
                run.TakeSample();
                player.Carried.Add(RaidSettlement.SampleCase);
                sample.gameObject.SetActive(false);
                nearSample = false;
            }

            bool carrying = player.Carried.Contains(RaidSettlement.SampleCase);
            if (run.HasSample && !carrying) run.LoseSample();
            else if (!run.HasSample && carrying && run.Stage == HospitalStage.Sample) run.TakeSample();
            run.TickExtraction(dt, held && nearExtraction);
            if (run.Result != HospitalResult.InProgress)
            {
                Finish();
                return;
            }
            var text = run.Stage switch
            {
                HospitalStage.Entry => "Enter St. Aldric Regional Hospital",
                HospitalStage.Keycard => "Find the keycard in the director's office",
                HospitalStage.Lab => "Unlock maintenance access and descend to the lab",
                HospitalStage.Sample => "Recover the sample case from cold storage",
                _ => "Extract at the loading dock"
            };

            if (nearKeycard) text += "\nF  Take lab keycard";
            else if (nearGate) text += run.HasKeycard ? "\nF  Unlock maintenance access" : "\nLab keycard required";
            else if (nearSample && run.Stage == HospitalStage.Sample) text += "\nF  Take sample case";
            else if (nearExtraction)
                text += run.HoldTimeLeft > 0
                    ? $"\nKeep holding F  {Mathf.CeilToInt(run.HoldTimeLeft)} s"
                    : (run.HasSample ? "\nHold F to extract" : "\nHold F to leave without the sample");

            ShowObjective(dt, text, held && !nearExtraction);
        }

        void TickSurvival(float dt, bool held)
        {
            var balance = player.balance;
            survivalElapsed += dt;
            if (System.Array.TrueForAll(guards, guard => guard.IsDown))
            {
                if (waveBreak <= 0)
                {
                    waveBreak = balance.survivalBreakSeconds;
                    waves++;
                }
                waveBreak -= dt;
                if (waveBreak <= 0)
                {
                    if (System.Array.TrueForAll(guards, guard => !Near(guard.transform, balance.survivalSpawnClearance)))
                    {
                        foreach (var guard in guards) guard.ResetForWave();
                        supplies.RestockGuards();
                        waveBreak = 0;
                    }
                    else waveBreak = float.Epsilon;
                }
            }
            bool open = survivalElapsed >= balance.survivalExtractionTime;
            bool atDock = open && Near(extraction, balance.hospitalExtractionRadius);
            run.TickExtraction(dt, held && atDock, true);
            if (run.Result != HospitalResult.InProgress)
            {
                Finish();
                return;
            }
            var text = $"Survival  /  Wave {waves + 1}";
            if (waveBreak > 0) text += waveBreak > 1 ? $" — Next wave in {Mathf.CeilToInt(waveBreak)} s" : " — Clear the area for the next wave";
            if (atDock) text += run.HoldTimeLeft > 0 ? $"\nKeep holding F  {Mathf.CeilToInt(run.HoldTimeLeft)} s" : "\nHold F to extract";
            else text += open ? "\nLoading dock extraction open" : $"\nExtraction opens in {Mathf.CeilToInt(balance.survivalExtractionTime - survivalElapsed)} s";
            ShowObjective(dt, text, held && !atDock);
        }

        void ShowObjective(float dt, string text, bool held)
        {
            if (!player.InInventory)
            {
                var found = supplies.Search(player, held, dt, out string prompt);
                if (prompt != null) text += "\n" + prompt;
                if (found != null) player.OpenInventory(found);
            }
            if (player.Squad?.Prompt != null) text += "\n" + player.Squad.Prompt;
            if (InGas) text += "\nContaminated air";
            player.objective.text = text;
            flashTime = Mathf.Max(0, flashTime - dt);
            damageFlash.color = new Color(.66f, .10f, .075f,
                .26f * flashTime / player.balance.hospitalDamageFlashSeconds);
        }

        bool Near(Transform point, float radius) =>
            (player.transform.position - point.position).sqrMagnitude <= radius * radius;

        bool Available(Transform item, Transform targetCollider = null)
        {
            if (!item.gameObject.activeInHierarchy) return false;
            var delta = item.position - player.eye.position;
            float range = player.balance.hospitalInteractRange;
            return delta.sqrMagnitude <= range * range
                && (!Physics.Raycast(player.eye.position, delta.normalized, out var hit, delta.magnitude,
                    ~(1 << player.gameObject.layer), QueryTriggerInteraction.Ignore)
                    || (targetCollider && hit.transform.IsChildOf(targetCollider)));
        }
    }
}
