using System.Collections;
using System.Linq;
using LowSignal.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LowSignal.Tests.PlayMode
{
    // TECH 9 smoke tests. Any error logged while a scene runs fails the test (LogAssert default).
    public sealed class SceneSmokeTests
    {
        [SetUp] public void KeepRunning() => FpsPrototype.KeepRunningUnfocused = true;
        [TearDown] public void Restore() => FpsPrototype.KeepRunningUnfocused = false;

        static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator MenuLoadsWithAudioAndItems()
        {
            yield return Load("MainMenu");
            Assert.That(Object.FindAnyObjectByType<OperationsMenu>(), Is.Not.Null);
            Assert.That(Resources.Load<AudioBank>(AudioBank.ResourcePath).entries.Length, Is.GreaterThan(10));
            Assert.That(ItemDatabase.Instance.All<ItemDef>().Count(), Is.GreaterThan(50));
            for (int i = 0; i < 30; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator HospitalRoomsAndExtractionAreReachable()
        {
            yield return Load("Hospital");
            var player = Object.FindAnyObjectByType<FpsPrototype>();
            Assert.That(player, Is.Not.Null);
            var extraction = Object.FindObjectsByType<Transform>()
                .FirstOrDefault(node => node.name == "Extraction" && node.parent && node.parent.name == "Route markers");
            Assert.That(extraction, Is.Not.Null, "Extraction marker");
            Assert.That(NavMesh.CalculateTriangulation().vertices.Length, Is.GreaterThan(0), "NavMesh");
            Assert.That(NavMesh.SamplePosition(player.transform.position, out var start, 3f, NavMesh.AllAreas), "Spawn on NavMesh");
            Assert.That(RoomZone.All.Count, Is.EqualTo(23));
            // The lab and the extraction sit behind the keycard shutter, which carves the mesh until it opens.
            foreach (var shutter in Object.FindObjectsByType<NavMeshObstacle>()) shutter.enabled = false;
            yield return null;
            yield return null;
            var path = new NavMeshPath();
            foreach (var target in RoomZone.All.Select(room => room.CheckPoints[0].position)
                         .Append(extraction.position))
            {
                Assert.That(NavMesh.SamplePosition(target, out var end, 3f, NavMesh.AllAreas), $"{target} on NavMesh");
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path);
                Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), $"Path to {target}");
            }
        }

        [UnityTest]
        public IEnumerator HospitalRunsAndEnemiesCanBeDowned()
        {
            yield return Load("Hospital");
            Object.FindAnyObjectByType<HospitalEncounter>().StartOrRestart();
            yield return null;
            float start = Time.time;
            for (int i = 0; i < 90; i++) yield return null;
            Assert.That(Time.time, Is.GreaterThan(start), "Game time advances");
            var enemies = RaidEnemy.All.ToArray();
            Assert.That(enemies.OfType<HospitalGuard>().Count(), Is.EqualTo(5));
            Assert.That(enemies.OfType<Creature>().Count(), Is.EqualTo(3));
            foreach (var enemy in enemies)
            {
                for (int i = 0; i < 30 && !enemy.IsDown; i++)
                    enemy.ReceiveHit(40, enemy.AimPoint, enemy.transform.forward, 60);
                Assert.That(enemy.IsDown, enemy.name);
            }
            Assert.That(Teammate.Active.Count, Is.EqualTo(2));
            for (int i = 0; i < 30; i++) yield return null;
        }
    }
}
