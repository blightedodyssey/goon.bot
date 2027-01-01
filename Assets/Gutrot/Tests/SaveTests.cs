using System.IO;
using NUnit.Framework;

namespace Gutrot.Tests
{
    public class SaveTests
    {
        string _path;
        [SetUp] public void Up() => _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        [TearDown] public void Down() { foreach (string end in new[] { "", ".old", ".new", ".ended" }) File.Delete(_path + end); }

        static SaveFile Some() => new SaveFile
        {
            Evening = 2, Won = 5, Bursts = 1, Dives = 7, Clock = 1234.5f, Base = 1f, Radius = 1.3f, Seed = 77, Litter = new[] { 1, 2, 0, 0 },
            Powers = new[] { new Power(FoodKind.Ribcurl, Tier.Rotten), new Power(FoodKind.OldTooth, Tier.Hallowed) },
            Eaten = new[] { new Morsel(FoodKind.Dewbead, 0.3f), new Morsel(FoodKind.Glowgrub, 0.7f) }
        };

        [Test] public void ALifeComesBackWhole()
        {
            Assert.IsNull(SaveFile.Read(_path));
            Assert.IsTrue(Some().Write(_path));
            SaveFile s = SaveFile.Read(_path);
            Assert.AreEqual((2, 5, 1, 7, 77), (s.Evening, s.Won, s.Bursts, s.Dives, s.Seed));
            Assert.AreEqual(1234.5f, s.Clock);
            Assert.AreEqual(new[] { 1, 2, 0, 0 }, s.Litter);
            Assert.AreEqual(1.3f, s.Radius);
            Assert.AreEqual(Tier.Hallowed, s.Powers[1].Tier);
            Assert.AreEqual(FoodKind.Glowgrub, s.Eaten[1].Kind);
            Assert.AreEqual(0.7f, s.Eaten[1].Size);
        }

        [Test] public void ADamagedSaveFallsBackToTheOneBefore()
        {
            SaveFile s = Some();
            s.Write(_path);
            s.Evening = 3;
            s.Write(_path);
            File.WriteAllText(_path, "{\"Version\":1,\"Evening\":3,\"Wo");
            Assert.AreEqual(2, SaveFile.Read(_path).Evening);
            File.WriteAllText(_path + ".old", "");
            Assert.IsNull(SaveFile.Read(_path));
        }

        [Test] public void NonsenseIsRefused()
        {
            Assert.IsNull(SaveFile.Parse(""));
            Assert.IsNull(SaveFile.Parse("{}"));
            foreach (System.Action<SaveFile> break_ in new System.Action<SaveFile>[]
                     { s => s.Version = 9, s => s.Evening = 44, s => s.Radius = 99f, s => s.Radius = float.NaN, s => s.PowerKinds = new int[1], s => s.Meals[0] = 60, s => s.Sizes[0] = -1f })
            {
                SaveFile s = Some();
                break_(s);
                Assert.IsNull(SaveFile.Parse(UnityEngine.JsonUtility.ToJson(s)));
            }
        }

        [Test] public void ASaveFromBeforeMayDiveAtOnce()
        {
            string json = UnityEngine.JsonUtility.ToJson(Some()).Replace("\"Since\":8,", "");
            StringAssert.DoesNotContain("Since", json);
            Assert.AreEqual(8, SaveFile.Parse(json).Since);
            json = json.Replace("\"Litter\":[1,2,0,0],", "");
            StringAssert.DoesNotContain("Litter", json);
            Assert.AreEqual(new int[4], SaveFile.Parse(json).Litter);
        }

        [Test] public void AnEndedLifeDoesNotComeBack()
        {
            Some().Write(_path);
            Some().Write(_path);
            SaveFile.End(_path);
            Assert.IsNull(SaveFile.Read(_path));
        }

        [Test] public void TheBellyRegrowsAsManyRooms()
        {
            var map = new BellyMap(5);
            for (int i = 0; i < 20; i++) map.Add(new Morsel((FoodKind)(i % 6), 0.4f), out _);
            var again = new BellyMap(5);
            foreach (Morsel m in map.Eaten) again.Add(m, out _);
            Assert.AreEqual(map.Rooms.Count, again.Rooms.Count);
            for (int i = 0; i < map.Rooms.Count; i++) Assert.AreEqual(map.Rooms[i].Cell, again.Rooms[i].Cell);
        }
    }
}
