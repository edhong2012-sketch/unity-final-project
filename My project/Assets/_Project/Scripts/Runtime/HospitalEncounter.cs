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
        bool deployed;
        float flashTime;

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

        public void StartOrRestart()
        {
            if (run.Result != HospitalResult.InProgress)
            {
                SceneManager.LoadScene(gameObject.scene.path);
                return;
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
                : "REDEPLOY";

            player.instructions.text = result switch
            {
                HospitalResult.Extracted => "CLEAN ROOM COMPLETE\n\nSample secured. Extracted at the loading dock.",
                HospitalResult.MissingSample => "MISSION FAILED\n\nYou extracted without the sample case.",
                HospitalResult.Killed => "KILLED IN ACTION\n\nThe Clean Room operation ended inside St. Aldric.",
                _ => deploymentInstructions
            };
        }

        public void HearShot(Vector3 source)
        {
            foreach (var guard in guards) guard.HearShot(source);
        }

        public void ReceiveHit(float damage)
        {
            if (damage <= 0) return;
            run.TakeDamage(damage);
            flashTime = player.balance.hospitalDamageFlashSeconds;
            if (run.Result == HospitalResult.Killed) player.SetPaused(true);
        }

        public void Tick(float dt, bool pressed, bool held)
        {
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
                sample.gameObject.SetActive(false);
                nearSample = false;
            }

            run.TickExtraction(dt, held && nearExtraction);
            if (run.Result != HospitalResult.InProgress) player.SetPaused(true);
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

            player.objective.text = text;
            flashTime = Mathf.Max(0, flashTime - dt);
            damageFlash.color = new Color(.66f, .10f, .075f,
                .26f * flashTime / balance.hospitalDamageFlashSeconds);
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
