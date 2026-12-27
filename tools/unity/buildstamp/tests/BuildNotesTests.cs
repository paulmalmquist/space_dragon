using System;
using System.IO;
using NUnit.Framework;
using SpaceDragon.BuildStamp;

namespace SpaceDragon.BuildStamp.Tests
{
    public sealed class BuildNotesTests
    {
        static string Shipped() =>
            File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "SpaceDragonBuildNotes.txt"));

        [Test]
        public void ShippedNotesHaveANewCodeWordAndAList()
        {
            var notes = BuildNotes.Parse(Shipped());
            Assert.That(BuildNotes.IsCodeWord(notes.CodeWord));
            CollectionAssert.DoesNotContain(notes.Earlier, notes.CodeWord);
            Assert.That(notes.Changes.Count, Is.InRange(1, BuildNotes.MaxChanges));
            Assert.That(notes.Since, Is.Not.Empty, "Say what the list is measured from.");
        }

        [Test]
        public void ReadsEveryKindOfLine()
        {
            var notes = BuildNotes.Parse("# note\r\ncode word: NOVA\nsince: COMET\nearlier: COMET, ORBIT\n\n- One.\n-  Two. \n");
            Assert.AreEqual("NOVA", notes.CodeWord);
            Assert.AreEqual("COMET", notes.Since);
            CollectionAssert.AreEqual(new[] { "COMET", "ORBIT" }, notes.Earlier);
            CollectionAssert.AreEqual(new[] { "One.", "Two." }, notes.Changes);
        }

        [TestCase("code word: COMET\nearlier: COMET\n- x", "already used")]
        [TestCase("code word: comet\n- x", "capital")]
        [TestCase("code word: TWO WORDS\n- x", "capital")]
        [TestCase("- x", "capital")]
        [TestCase("code word: COMET\n", "at least one")]
        [TestCase("code word: COMET\ncode word: NOVA\n- x", "one code word")]
        [TestCase("code word: COMET\nwhatever\n- x", "Unknown line")]
        [TestCase("code word: COMET\ncolour: blue\n- x", "Unknown line")]
        [TestCase("code word: COMET\n- ", "empty")]
        public void RejectsNotesThatWouldMisleadPaul(string text, string reason)
        {
            var error = Assert.Throws<FormatException>(() => BuildNotes.Parse(text));
            StringAssert.Contains(reason, error.Message);
        }

        [Test]
        public void RejectsAListTooLongForThePanel()
        {
            string many = "code word: COMET\n";
            for (int i = 0; i <= BuildNotes.MaxChanges; i++) many += $"- change {i}\n";
            Assert.Throws<FormatException>(() => BuildNotes.Parse(many));
            Assert.Throws<FormatException>(() => BuildNotes.Parse("code word: COMET\n- " + new string('a', BuildNotes.MaxChangeLength + 1)));
            Assert.Throws<FormatException>(() => BuildNotes.Parse(null));
        }

        [TestCase("62d6ad4b1c2e3f4a5b6c7d8e9f00112233445566\n", "62d6ad4")]
        [TestCase("62d6ad4", "62d6ad4")]
        [TestCase("", "local")]
        [TestCase(null, "local")]
        [TestCase("local", "local")]
        [TestCase("62D6AD4", "local")]
        [TestCase("62d6", "local")]
        public void ShowsOnlyARealCommit(string file, string shown)
        {
            Assert.AreEqual(shown, BuildNotes.CleanCommit(file));
        }

        [Test]
        public void StampNamesTheWordTheCommitAndTheKey()
        {
            Assert.AreEqual("COMET · 62d6ad4 · F2 what's new", BuildNotes.Stamp("COMET", "62d6ad4"));
        }

        [Test]
        public void AnnouncesOncePerCodeWordAndNeverInAScriptedRun()
        {
            Assert.IsTrue(BuildNotes.ShouldAnnounce("", "COMET", false));
            Assert.IsTrue(BuildNotes.ShouldAnnounce("NOVA", "COMET", false));
            Assert.IsFalse(BuildNotes.ShouldAnnounce("COMET", "COMET", false));
            Assert.IsFalse(BuildNotes.ShouldAnnounce("", "COMET", true));
        }

        [TestCase("http://localhost:5194/space-dragon-unity/?sdCapture=1", true)]
        [TestCase("http://127.0.0.1/?mode=play&sdCapture=1&x=0#menu", true)]
        [TestCase("https://example.org/", false)]
        [TestCase("https://example.org/?sdCapture=10", false)]
        [TestCase("https://example.org/?return=sdCapture=1", false)]
        [TestCase("https://example.org/#?sdCapture=1", false)]
        [TestCase(null, false)]
        public void OnlyAnExplicitWebCaptureSuppressesTheAnnouncement(string url, bool scripted)
        {
            Assert.AreEqual(!scripted, BuildNotes.ShouldAnnounce("", "COMET", BuildNotes.IsWebCapture(url)));
        }

        [Test]
        public void TellsAMenuLaunchFromARunner()
        {
            Assert.IsFalse(BuildNotes.IsScripted(null));
            Assert.IsFalse(BuildNotes.IsScripted(new[] { "SpaceDragonDogfight.exe" }));
            Assert.IsFalse(BuildNotes.IsScripted(new[] { "game.exe", "-screen-width", "1366", "-screen-height", "768", "-window-mode", "windowed" }));
            Assert.IsTrue(BuildNotes.IsScripted(new[] { "game.exe", "-phase0Journey" }));
            Assert.IsTrue(BuildNotes.IsScripted(new[] { "game.exe", "-storyPeek" }));
            Assert.IsTrue(BuildNotes.IsScripted(new[] { "game.exe", "-batchmode", "-nographics" }));
            Assert.IsTrue(BuildNotes.Hidden(new[] { "game.exe", "-noBuildStamp" }));
            Assert.IsFalse(BuildNotes.Hidden(new[] { "game.exe" }));
        }
    }
}
