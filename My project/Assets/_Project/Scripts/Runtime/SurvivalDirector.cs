using System.Collections.Generic;
using System.Linq;
using LowSignal.Core;
using UnityEngine;

namespace LowSignal
{
    // Spawns Survival waves (GDD 12) from inactive copies of the map's own enemies. Spawns use rooms
    // at least 30 m from the player that the player cannot see; at most 8 enemies are active.
    internal sealed class SurvivalDirector
    {
        readonly FpsPrototype player;
        readonly RaidSupplies supplies;
        readonly IRandom random;
        readonly GameObject guardTemplate, officerTemplate, stalkerTemplate, crawlerTemplate;
        readonly Queue<GameObject> queue = new();
        readonly List<RaidEnemy> alive = new();
        float breakLeft;

        public int Wave { get; private set; }
        public int WavesCleared { get; private set; }
        public float BreakLeft => breakLeft;
        public int Remaining => queue.Count + alive.Count(enemy => enemy && !enemy.IsDown);

        public SurvivalDirector(FpsPrototype player, RaidSupplies supplies, IRandom random)
        {
            this.player = player;
            this.supplies = supplies;
            this.random = random;
            var guards = Object.FindObjectsByType<HospitalGuard>(FindObjectsInactive.Include);
            guardTemplate = guards.FirstOrDefault(guard => guard.Archetype == "Guard")?.gameObject;
            officerTemplate = guards.FirstOrDefault(guard => guard.Archetype == "Security Officer")?.gameObject ?? guardTemplate;
            var creatures = Object.FindObjectsByType<Creature>(FindObjectsInactive.Include);
            stalkerTemplate = creatures.FirstOrDefault(creature => creature.Kind == CreatureKind.Stalker)?.gameObject;
            crawlerTemplate = creatures.FirstOrDefault(creature => creature.Kind == CreatureKind.Crawler)?.gameObject;
            // The mission's own enemies stay out of Survival; the copies come from these templates.
            foreach (var guard in guards) guard.gameObject.SetActive(false);
            foreach (var creature in creatures) creature.gameObject.SetActive(false);
            breakLeft = player.balance.survivalFirstWaveSeconds;
        }

        public void Tick(float dt)
        {
            if (breakLeft > 0)
            {
                breakLeft -= dt;
                if (breakLeft <= 0) StartWave();
                return;
            }
            alive.RemoveAll(enemy => !enemy);
            while (queue.Count > 0 && alive.Count(enemy => !enemy.IsDown) < player.balance.survivalMaxActive)
                if (!Spawn(queue.Dequeue())) break;
            if (queue.Count == 0 && alive.All(enemy => enemy.IsDown))
            {
                WavesCleared = Wave;
                RadioService.Say("Radio", $"Wave {Wave} cleared.");
                breakLeft = player.balance.survivalBreakSeconds;
            }
        }

        void StartWave()
        {
            Wave++;
            var mix = SurvivalRules.Composition(Wave);
            for (int i = 0; i < mix.Guards; i++) queue.Enqueue(guardTemplate);
            for (int i = 0; i < mix.Officers; i++) queue.Enqueue(officerTemplate);
            for (int i = 0; i < mix.Stalkers; i++) if (stalkerTemplate) queue.Enqueue(stalkerTemplate);
            for (int i = 0; i < mix.Crawlers; i++) if (crawlerTemplate) queue.Enqueue(crawlerTemplate);
            RadioService.Say("Radio", $"Wave {Wave} incoming. {mix.Total} hostiles.");
        }

        bool Spawn(GameObject template)
        {
            if (!template) return true;
            var room = PickRoom();
            if (!room) return false;
            var point = room.CheckPoints[(int)(random.Value() * room.CheckPoints.Length) % room.CheckPoints.Length].position;
            var copy = Object.Instantiate(template, point, Quaternion.identity, template.transform.parent);
            copy.name = template.name + " (wave " + Wave + ")";
            var enemy = copy.GetComponent<RaidEnemy>();
            if (enemy is HospitalGuard guard) guard.PrepareSpawn(point, player.transform.position);
            copy.SetActive(true);
            if (enemy is Creature creature) creature.Spawn(point);
            enemy.HearNoise(player.transform.position, 1000f);
            alive.Add(enemy);
            supplies.AddBody(enemy);
            return true;
        }

        RoomZone PickRoom()
        {
            float minimum = player.balance.survivalSpawnDistance;
            Vector3 eye = player.eye.position;
            var options = RoomZone.All.Where(room => room.CheckPoints.Length > 0 &&
                (room.Center - player.transform.position).magnitude >= minimum &&
                Physics.Linecast(eye, room.Center, ~(1 << player.gameObject.layer), QueryTriggerInteraction.Ignore)).ToList();
            if (options.Count == 0) return null;
            return options[(int)(random.Value() * options.Count) % options.Count];
        }
    }
}
