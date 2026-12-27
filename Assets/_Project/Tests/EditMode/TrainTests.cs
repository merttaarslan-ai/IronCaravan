using System;
using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine.Profiling;

namespace IronCaravan.Tests.EditMode
{
    public sealed class TrainTests
    {
        private const float Dt = 0.02f;

        private static TrainChain MakeTrain(params float[] masses)
        {
            var chain = new TrainChain(new Wagon(0, WagonKind.Locomotive, 20f, 0), 5f);
            for (int i = 0; i < masses.Length; i++)
                chain.Insert(chain.Wagons.Tail, new Wagon(i + 1, WagonKind.Cargo, masses[i], 20));
            return chain;
        }

        private static string Order(TrainChain chain)
        {
            string s = "";
            for (var n = chain.Head; n != null; n = n.Next) s += n.Value.Id;
            s += "|";
            for (var n = chain.Detached.Head; n != null; n = n.Next) s += n.Value.Id;
            return s;
        }

        private static Journey MakeJourney(TrainChain chain, float length = 1000f, BanditRaid raid = null) =>
            new Journey(new RailLine(0, 0, 1, length), 1, chain, new WeatherMap(1),
                raid ?? new BanditRaid(new Random(1)));

        [Test]
        public void Insert_MidTrain_MovesTheRestBack()
        {
            var t = MakeTrain(10, 10);
            t.Insert(t.Head.Next, new Wagon(9, WagonKind.Armored, 30f, 0));
            t.PlaceHead(100f);
            Assert.That(Order(t), Is.EqualTo("0192|"));
            Assert.That(t.Wagons.Tail.Value.Distance, Is.EqualTo(85f).Within(0.001f));
        }

        [Test]
        public void TurnAroundAndAutoArrange_KeepTheLocomotiveInFront()
        {
            var t = MakeTrain(5, 30, 10);
            float before = t.Balance();
            t.TurnAround();
            Assert.That(Order(t), Is.EqualTo("0321|"));
            t.AutoArrange();
            Assert.That(Order(t), Is.EqualTo("0231|"));
            Assert.That(t.Balance(), Is.EqualTo(1f).And.GreaterThan(before));
        }

        [Test]
        public void LonelyLocomotive_SurvivesShunting()
        {
            var t = MakeTrain();
            t.TurnAround(); t.AutoArrange();
            Assert.That(Order(t), Is.EqualTo("0|"));
            Assert.That(t.CutBefore(t.Head, 1f), Is.False);
        }

        [Test]
        public void CutWagons_FallBehind_AndBackingUpRecouples()
        {
            var t = MakeTrain(10, 10, 10);
            var j = MakeJourney(t);
            for (int i = 0; i < 300; i++) j.Step(Dt, new DriveInput { Throttle = 1f });
            Assert.That(t.CutBefore(t.Head.Next.Next, j.Motor.Speed), Is.True);
            for (int i = 0; i < 100; i++) j.Step(Dt, new DriveInput { Throttle = 1f });
            Assert.That(Order(t), Is.EqualTo("01|23"));
            for (int i = 0; i < 3000 && t.IsBroken; i++) j.Step(Dt, new DriveInput { Throttle = -1f });
            Assert.That(Order(t), Is.EqualTo("0123|"));
        }

        [Test]
        public void Rewind_PutsADetachedWagonBack_AndRestoresPositions()
        {
            var t = MakeTrain(10, 10, 10);
            var j = MakeJourney(t);
            for (int i = 0; i < 300; i++) j.Step(Dt, new DriveInput { Throttle = 1f });
            float head = t.Head.Value.Distance, speed = j.Motor.Speed;
            t.CutBefore(t.Head.Next, speed);
            for (int i = 0; i < 99; i++) j.Step(Dt, new DriveInput { Throttle = 1f });
            for (int i = 0; i < 50; i++) j.Step(Dt, new DriveInput { Rewind = true });
            Assert.That(Order(t), Is.EqualTo("0123|"));
            Assert.That(t.Head.Value.Distance, Is.EqualTo(head).Within(0.001f));
            Assert.That(t.Wagons.Tail.Value.Distance, Is.EqualTo(head - 15f).Within(0.01f));
            Assert.That(j.Motor.Speed, Is.EqualTo(speed).Within(0.001f));
        }

        [Test]
        public void Compass_KeepsOnlyTenSeconds_AndWorksAfterWrapping()
        {
            var t = MakeTrain(10);
            var motor = new TrainMotor();
            var compass = new TimeCompass();
            var raid = new BanditRaid(new Random(1));
            for (int i = 0; i < 1300; i++) { t.PlaceHead(i); compass.Record(t, motor, raid); }
            for (int i = 1299; i >= 800; i--)
            {
                Assert.That(compass.TryRewind(t, motor, raid), Is.True);
                Assert.That(t.Head.Value.Distance, Is.EqualTo(i));
            }
            Assert.That(compass.TryRewind(t, motor, raid), Is.False);
        }

        [Test]
        public void Journey_Arrives_WithoutCrashingThroughTheStation()
        {
            var j = MakeJourney(MakeTrain(10, 10), 200f);
            int steps = 0;
            while (!j.HasArrived && steps++ < 10000) j.Step(Dt, new DriveInput { Throttle = 1f });
            Assert.That(j.HasArrived, Is.True);
            Assert.That(j.Motor.Speed, Is.LessThan(4f));
        }

        [Test]
        public void Bandits_CutTheTrain_UnlessTheyAreHit()
        {
            foreach (bool defend in new[] { false, true })
            {
                var raid = new BanditRaid(new Random(2));
                raid.AddWave(new BanditWave(20f, 3));
                var t = MakeTrain(10, 10, 10);
                var j = MakeJourney(t, 2000f, raid);
                int hits = 0;
                for (int i = 0; i < 2000 && !t.IsBroken; i++)
                {
                    j.Step(Dt, new DriveInput { Throttle = 1f });
                    for (int b = 0; defend && b < BanditRaid.MaxBandits; b++) if (raid.Hit(b)) hits++;
                }
                Assert.That(t.IsBroken, Is.EqualTo(!defend));
                Assert.That(hits, Is.EqualTo(defend ? 3 : 0));
            }
        }

        [Test]
        public void Riders_NeverStandInsideEachOther_AndANewWaveReplacesNobody()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var raid = new BanditRaid(new Random(seed));
                raid.AddWave(new BanditWave(5f, 3));
                raid.AddWave(new BanditWave(20f, 3));
                var j = MakeJourney(MakeTrain(10, 10), 2000f, raid);
                int most = 0;
                while (!j.Chain.IsBroken)
                {
                    j.Step(Dt, new DriveInput { Throttle = 1f });
                    int riders = 0;
                    for (int i = 0; i < BanditRaid.MaxBandits; i++)
                    {
                        if (raid[i].State == BanditState.Inactive) continue;
                        riders++;
                        for (int k = 0; k < i; k++)
                            if (raid[k].State != BanditState.Inactive)
                                Assert.That(Math.Abs(raid[k].SideOffset - raid[i].SideOffset) > 1.5f ||
                                            Math.Abs(raid[k].Distance - raid[i].Distance) > 1.5f, Is.True, "same place, seed " + seed);
                    }
                    most = Math.Max(most, riders);
                }
                Assert.That(most, Is.EqualTo(6), "seed " + seed);
            }
        }

        [Test]
        public void Rider_KnowsHisSpeed_SoTheViewCanCarryHimOn()
        {
            var raid = new BanditRaid(new Random(2));
            raid.AddWave(new BanditWave(20f, 1));
            var j = MakeJourney(MakeTrain(10, 10), 2000f, raid);
            while (raid.WavesLeft > 0) j.Step(Dt, new DriveInput { Throttle = 1f });
            for (int i = 0; i < 100; i++)
            {
                Bandit before = raid[0];
                j.Step(Dt, new DriveInput { Throttle = 1f });
                Assert.That(raid[0].Distance, Is.EqualTo(before.Distance + raid[0].Speed * Dt).Within(0.001f));
                Assert.That(raid[0].SideOffset, Is.EqualTo(before.SideOffset + raid[0].SideSpeed * Dt).Within(0.001f));
            }
        }

        [Test]
        public void Rewind_TakesTheRidersBack_AndASentWaveRidesAgain()
        {
            var raid = new BanditRaid(new Random(2));
            raid.AddWave(new BanditWave(20f, 3));
            var j = MakeJourney(MakeTrain(10, 10, 10), 2000f, raid);
            while (raid.WavesLeft > 0) j.Step(Dt, new DriveInput { Throttle = 1f });
            for (int i = 0; i < 50; i++) j.Step(Dt, new DriveInput { Throttle = 1f });
            Bandit before = raid[0];
            for (int i = 0; i < 39; i++) j.Step(Dt, new DriveInput { Throttle = 1f });
            Assert.That(raid.Hit(1), Is.True);

            for (int i = 0; i < 20; i++) j.Step(Dt, new DriveInput { Rewind = true }); // two frames a step
            Assert.That(raid[0].State, Is.EqualTo(before.State));
            Assert.That(raid[0].Distance, Is.EqualTo(before.Distance).Within(0.001f));
            Assert.That(raid[0].SideOffset, Is.EqualTo(before.SideOffset).Within(0.001f));
            Assert.That(raid[1].State, Is.Not.EqualTo(BanditState.Inactive), "the shot is undone as well");

            for (int i = 0; i < 40; i++) j.Step(Dt, new DriveInput { Rewind = true });
            Assert.That(raid.WavesLeft, Is.EqualTo(1), "before the wave it waits again");
            Assert.That(raid[0].State, Is.EqualTo(BanditState.Inactive));
            for (int i = 0; i < 60 && raid.WavesLeft > 0; i++) j.Step(Dt, new DriveInput { Throttle = 1f });
            Assert.That(raid[0].State, Is.EqualTo(BanditState.Chasing));
        }

        [Test]
        public void Wagons_MoveOnePlace_ButNeverPastTheLocomotive()
        {
            var t = MakeTrain(10, 10, 10);
            Assert.That(t.MoveForward(t.Wagons.Tail), Is.True);
            Assert.That(Order(t), Is.EqualTo("0132|"));
            Assert.That(t.MoveBack(t.Head.Next), Is.True);
            Assert.That(Order(t), Is.EqualTo("0312|"));
            Assert.That(t.MoveForward(t.Head.Next), Is.False);
            Assert.That(t.MoveBack(t.Wagons.Tail), Is.False);
            Assert.That(t.MoveForward(t.Head), Is.False);
            Assert.That(t.MoveBack(t.Head), Is.False);
            Assert.That(t.Wagons.Tail.Value.Distance, Is.EqualTo(t.Head.Value.Distance - 15f).Within(0.001f));
        }

        [Test]
        public void JourneyStep_AllocatesNothing()
        {
            var raid = new BanditRaid(new Random(2));
            raid.AddWave(new BanditWave(20f, 3));
            var j = MakeJourney(MakeTrain(10, 10, 10), 100000f, raid);
            var drive = new DriveInput { Throttle = 1f };
            for (int i = 0; i < 1500; i++) j.Step(Dt, drive); // warm-up: wave, cut, full compass
            for (int i = 0; i < 20; i++) j.Step(Dt, new DriveInput { Rewind = true });

            // Unity itself allocates once in a while, even around an empty loop. Garbage of ours would be in every trip.
            int least = int.MaxValue;
            for (int trip = 0; trip < 5 && least > 0; trip++)
            {
                Recorder garbage = Recorder.Get("GC.Alloc");
                garbage.enabled = false;
                garbage.FilterToCurrentThread();
                garbage.enabled = true;
                for (int i = 0; i < 200; i++) j.Step(Dt, drive);
                for (int i = 0; i < 20; i++) j.Step(Dt, new DriveInput { Rewind = true });
                garbage.enabled = false;
                garbage.CollectFromAllThreads();
                least = Math.Min(least, garbage.sampleBlockCount);
            }
            Assert.That(least, Is.Zero, "allocations in the cleanest of five trips");
        }
    }
}
