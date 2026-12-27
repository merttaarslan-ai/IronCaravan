using System.Collections;
using System.IO;
using IronCaravan.Runtime;
using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace IronCaravan.Tests.PlayMode
{
    public sealed class WorldSceneTests
    {
        private GameDirector _director;
        private TrainFollowView _train;
        private bool _turkish;

        [UnitySetUp]
        public IEnumerator LoadWorld()
        {
            SaveFile.Folder = Path.Combine(Application.temporaryCachePath, "SaveTests");
            _turkish = Language.IsTurkish;
            PlayerPrefs.SetInt("Turkish", 0); // the tests look for English words
            Directory.CreateDirectory(SaveFile.Folder);
            SaveFile.Delete();
            yield return Load();
        }

        /// <summary>Leaves the scene first: the director must not write to the player's own save.</summary>
        [UnityTearDown]
        public IEnumerator LeaveWorld()
        {
            SceneManager.CreateScene("Empty " + Time.frameCount);
            yield return SceneManager.UnloadSceneAsync("World");
            SaveFile.Delete();
            SaveFile.Folder = null;
            PlayerPrefs.SetInt("Turkish", _turkish ? 1 : 0);
        }

        private IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("World");
            yield return null;
            _director = Object.FindFirstObjectByType<GameDirector>();
            _train = Object.FindFirstObjectByType<TrainFollowView>();
            Assert.That(_director.IsPaused, Is.True, "the start menu is open");
            Object.FindFirstObjectByType<GameUI>().Resume();
        }

        [UnityTest]
        public IEnumerator LoadingTheSceneAgain_ContinuesAtTheLastStation()
        {
            Assert.That(_director.IsRestored, Is.False);
            _director.Depart(_director.Session.NextLineTo(1));
            _director.Session.Train.PlaceHead(_director.Session.Journey.Line.Length - 1f);
            _director.Session.Journey.Motor.Speed = 2f;
            for (float t = 0; t < 5f && _director.Session.Journey != null; t += Time.deltaTime) yield return null;
            int gold = _director.Session.Gold;

            yield return Load();
            Assert.That(_director.IsRestored, Is.True);
            Assert.That(_director.Session.Station, Is.EqualTo(1));
            Assert.That(_director.Session.Gold, Is.EqualTo(gold));
            _director.CurrentLine.Path.Sample(0f, _director.IsReversed, out Vector3 platform, out _);
            Assert.That(Vector3.Distance(_train.Locomotive.position, platform), Is.LessThan(0.5f));
        }

        /// <summary>One more part per level, on every kind of vehicle.</summary>
        [UnityTest]
        public IEnumerator AnUpgrade_ShowsItsPart([Values] WagonKind kind)
        {
            GameSession session = _director.Session;
            typeof(GameSession).GetProperty("Gold").SetValue(session, 5000);
            Wagon wagon = kind == WagonKind.Locomotive ? session.Train.Head.Value : null;
            if (wagon == null)
            {
                Assert.That(session.TryBuyWagon(kind, session.Train.Head), Is.True);
                wagon = session.Train.Head.Next.Value;
                _director.NotifyChanged();
            }
            yield return null;
            WagonUpgradeView view = null;
            foreach (WagonUpgradeView candidate in Object.FindObjectsByType<WagonUpgradeView>(FindObjectsSortMode.None))
                if (candidate.Wagon == wagon) view = candidate;
            Assert.That(view, Is.Not.Null);

            string before = Parts(view);
            for (int level = 2; level <= 3; level++)
            {
                Assert.That(session.TryUpgrade(wagon), Is.True);
                yield return null;
                string after = Parts(view);
                Assert.That(after, Is.Not.EqualTo(before), "level " + level);
                before = after;
            }
        }

        private static string Parts(Component view)
        {
            string names = "";
            foreach (MeshFilter part in view.GetComponentsInChildren<MeshFilter>()) names += part.sharedMesh.name + " ";
            return names;
        }

        [UnityTest]
        public IEnumerator Saving_WaitsForAFileThatIsHeldForAMoment()
        {
            SavedGame game = _director.Session.Save();
            SaveFile.Write(game);
            game.Gold += 7;
            FileStream held = File.Open(Path.Combine(SaveFile.Folder, "save.json"), FileMode.Open, FileAccess.Read, FileShare.None);
            var release = new System.Threading.Timer(_ => held.Dispose(), null, 40, System.Threading.Timeout.Infinite);
            SaveFile.Write(game); // an error in the log would fail the test
            release.Dispose();
            held.Dispose();
            Assert.That(SaveFile.Read().Gold, Is.EqualTo(game.Gold));
            yield return null;
        }

        /// <summary>One whole trip with the rules only. Shoots every rider.</summary>
        private static void Ride(GameSession s, int city)
        {
            while (s.Station != city) // a storm can make a way round faster
            {
                s.Depart(s.NextLineTo(city));
                for (int i = 0; i < 30000 && !s.Journey.HasArrived; i++)
                {
                    s.Step(0.02f, new DriveInput { Throttle = 1f });
                    for (int b = 0; b < BanditRaid.MaxBandits; b++) s.Journey.Raid.Hit(b);
                }
                Assert.That(s.Journey.HasArrived, Is.True, "stuck on the way to " + s.StationName(city));
                s.Arrive();
            }
        }

        [UnityTest]
        public IEnumerator TheWholeGame_CanBeWon_WithTheCitiesTheMapSuggests()
        {
            GameSession s = _director.Session;
            for (int trips = 0; !s.IsWon; trips++)
            {
                Assert.That(trips, Is.LessThan(12));
                int next = s.NextCity();
                if (next >= 0)
                {
                    Ride(s, next);
                    continue;
                }
                Assert.That(s.OnlyCanyonLeft, Is.True);
                LayShortestTrack(s.Canyon);
                Assert.That(s.TryOpenCanyon(), Is.True);
            }
            Assert.That(s.ConnectedCities, Is.EqualTo(6));
            Assert.That(s.Defeat, Is.EqualTo(Defeat.None));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Turkish_CoversTheAssets_AndCanBeSwitchedInTheMenu()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            VisualElement root = Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            ui.Open(ui.Settings);
            ui.SwitchLanguage();
            yield return null;
            yield return null;
            Assert.That(Phrases.T("Salt"), Is.EqualTo("Tuz"));
            Assert.That(ui.Settings.Root.style.display.value, Is.EqualTo(DisplayStyle.Flex), "the page is still open");
            GameDefinition game = _director.Definition;
            var words = new System.Collections.Generic.List<string>();
            foreach (StationDefinition city in game.Stations) words.Add(city.KeeperLine);
            foreach (GoodDefinition good in game.Goods) words.Add(good.EnglishName);
            foreach (string sentence in words)
                if (!string.IsNullOrEmpty(sentence)) Assert.That(Phrases.Has(sentence), Is.True, sentence);
            // The font of the big titles does not have these letters
            foreach (TextElement text in root.Query<TextElement>().ToList())
                if (text.ClassListContains("title") || text.ClassListContains("depart") || (text.parent != null && text.parent.ClassListContains("play") && text.ClassListContains("arrow-text")))
                    Assert.That(text.text.IndexOfAny("\u011f\u011e\u015f\u015e\u0130".ToCharArray()), Is.LessThan(0), text.text);
            ui.SwitchLanguage();
            yield return null;
            yield return null;
            Assert.That(Phrases.T("Coal"), Is.EqualTo("Coal"));
        }

        [UnityTest]
        public IEnumerator Wheels_RollForwardAndBack_AndStandStill()
        {
            GameSession s = _director.Session;
            Quaternion Wheel() => Object.FindFirstObjectByType<TrainFollowView>().Locomotive.Find("Axle_Drive").localRotation;
            _director.Depart(s.NextLineTo(1));
            yield return null;
            yield return null;
            Quaternion still = Wheel();
            yield return null;
            Assert.That(Quaternion.Angle(still, Wheel()), Is.LessThan(0.1f), "a standing train");
            s.Journey.Motor.Speed = 5f;
            yield return null;
            yield return null;
            yield return null;
            float turned = (Quaternion.Inverse(still) * Wheel()).eulerAngles.x;
            Assert.That(Quaternion.Angle(still, Wheel()), Is.GreaterThan(1f));
            Assert.That(turned, Is.LessThan(180f), "the top of the wheel goes forward");
        }

        /// <summary>Breadth first from S to G over free cells.</summary>
        private static void LayShortestTrack(CanyonPuzzle canyon)
        {
            TrackGrid grid = canyon.Grid;
            var from = new int[grid.CellCount];
            var open = new IronCaravan.Collections.RingQueue<int>();
            int goal = -1;
            for (int i = 0; i < from.Length; i++)
            {
                from[i] = -1;
                if (grid[i] == TrackCell.Goal) goal = i;
                if (grid[i] != TrackCell.Start) continue;
                from[i] = i;
                open.Enqueue(i);
            }
            while (from[goal] < 0 && open.TryDequeue(out int at))
                for (int d = 0; d < 4; d++)
                {
                    int x = at % grid.Width + (d == 0 ? 1 : d == 1 ? -1 : 0), y = at / grid.Width + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    int next = y * grid.Width + x;
                    if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height || grid[next] == TrackCell.Rock || from[next] >= 0) continue;
                    from[next] = at;
                    open.Enqueue(next);
                }
            for (int i = from[goal]; from[i] != i; i = from[i]) if (grid[i] != TrackCell.Track) canyon.Toggle(i);
        }

        [UnityTest]
        public IEnumerator Pause_StopsTheWorld()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            ui.Pause();
            float clock = _director.Session.Clock;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(_director.Session.Clock, Is.EqualTo(clock));
            ui.Back();
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(_director.Session.Clock, Is.GreaterThan(clock));
        }

        [UnityTest]
        public IEnumerator LocomotiveRunsOnTheTrack_AndWagonsKeepTheirSpacing()
        {
            GameSession s = _director.Session;
            _director.Depart(s.NextLineTo(1));
            Vector3 start = _train.Locomotive.position;
            s.Journey.Motor.Speed = 15f;
            yield return new WaitForSeconds(1f);
            yield return new WaitForEndOfFrame();

            Assert.That(Vector3.Distance(start, _train.Locomotive.position), Is.GreaterThan(8f));
            for (int i = 1; i < _train.transform.childCount; i++)
            {
                float gap = Vector3.Distance(_train.transform.GetChild(i - 1).position, _train.transform.GetChild(i).position);
                Assert.That(gap, Is.EqualTo(s.Train.Spacing).Within(0.1f));
            }
        }

        [UnityTest]
        public IEnumerator Rewind_PutsTheDetachedWagonModelBackInPlace()
        {
            GameSession s = _director.Session;
            _director.Depart(s.NextLineTo(1));
            s.Journey.Motor.Speed = 15f;
            yield return new WaitForSeconds(0.5f);
            float length = (s.Train.Wagons.Count - 1) * s.Train.Spacing;
            s.Train.CutBefore(s.Train.Wagons.Tail, 0f);
            yield return new WaitForSeconds(0.5f);
            Transform locomotive = _train.transform.GetChild(0);
            Transform last = _train.transform.GetChild(_train.transform.childCount - 1);
            Assert.That(Vector3.Distance(locomotive.position, last.position), Is.GreaterThan(length + 3f));

            for (int i = 0; i < 25; i++) s.Journey.Step(0.02f, new DriveInput { Rewind = true });
            yield return null;
            yield return new WaitForEndOfFrame();
            Assert.That(s.Train.IsBroken, Is.False);
            Assert.That(Vector3.Distance(locomotive.position, last.position), Is.EqualTo(length).Within(0.2f));
        }

        [UnityTest]
        public IEnumerator Arrival_OpensTheNextStation()
        {
            GameSession s = _director.Session;
            _director.Depart(s.NextLineTo(1));
            s.Train.PlaceHead(s.Journey.Line.Length - 1f);
            s.Journey.Motor.Speed = 2f;
            for (float t = 0; t < 5f && s.Journey != null; t += Time.deltaTime) yield return null;
            Assert.That(s.Station, Is.EqualTo(1));
            Assert.That(s.ConnectedCities, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator Ticket_IsPunchedAtTheStop_AndRewindingFillsTheHole()
        {
            GameSession s = _director.Session;
            _director.Depart(s.Graph.Line(s.FreightStops[0].Line));
            yield return null;
            VisualElement hole = Object.FindFirstObjectByType<UIDocument>().rootVisualElement.Q(className: "stop").parent;
            Assert.That(hole.ClassListContains("punched"), Is.False);
            s.Train.PlaceHead(s.Dock.Distance + 3f);
            yield return null;
            yield return null;
            Assert.That(hole.ClassListContains("punched"), Is.True);
            s.Train.PlaceHead(s.Dock.Distance - 3f);
            yield return null;
            yield return null;
            Assert.That(hole.ClassListContains("punched"), Is.False);
        }

        [UnityTest]
        public IEnumerator TracksAreClear_AndNoCurveIsTooTight()
        {
            Transform scenery = GameObject.Find("Scenery").transform;
            MeshRenderer[] things = scenery.GetComponentsInChildren<MeshRenderer>();
            Assert.That(things.Length, Is.GreaterThan(500));
            foreach (LineView line in _director.Lines)
                for (float d = 0f; d < line.Path.Length - 4f; d += 4f)
                {
                    line.Path.Sample(d, false, out Vector3 p, out Vector3 before);
                    line.Path.Sample(d + 4f, false, out _, out Vector3 after);
                    Assert.That(Vector3.Angle(before, after), Is.LessThan(12f), line.name + " bends too fast at " + d);
                    foreach (MeshRenderer thing in things)
                    {
                        if (thing.bounds.max.y < 0.04f) continue; // water and salt lie flat under the track
                        Vector3 nearest = thing.bounds.ClosestPoint(p + Vector3.up);
                        Assert.That(Vector3.Distance(nearest, p + Vector3.up), Is.GreaterThan(2.5f), thing.name + " blocks " + line.name);
                    }
                }
            yield return null;
        }

        [UnityTest]
        public IEnumerator LoadingAtAStop_ShowsCratesOnTheWagon()
        {
            GameSession s = _director.Session;
            foreach (FreightStopView view in _director.FreightStops)
            {
                view.Line.Path.Sample(view.Line.Path.Length * view.At, false, out Vector3 p, out _);
                Assert.That(Vector3.Distance(p, view.transform.position), Is.LessThan(5f), view.name + " stands beside its line");
            }

            _director.Depart(s.Graph.Line(_director.Session.FreightStops[0].Line));
            s.Train.PlaceHead(s.Dock.Distance + 5f);
            for (int i = 0; i < 60; i++) s.Step(0.02f, new DriveInput { LoadProduct = 1 });
            yield return null;
            yield return null;
            int visible = 0;
            foreach (MeshRenderer crate in _train.GetComponentsInChildren<MeshRenderer>())
                if (crate.name == "Crate" && crate.enabled) visible++;
            Assert.That(visible, Is.GreaterThan(0));
        }
    }
}
