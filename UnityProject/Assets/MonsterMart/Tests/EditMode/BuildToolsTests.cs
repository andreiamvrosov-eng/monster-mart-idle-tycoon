using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using MonsterMart.EditorTools;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>Сторож сборки: версия для игроков без инструментов разработчика и лишних разрешений.</summary>
    public sealed class BuildToolsTests
    {
        private string _file;

        [SetUp]
        public void SetUp() { _file = Path.Combine(Path.GetTempPath(), "mm-" + System.Guid.NewGuid().ToString("N") + ".apk"); }

        [TearDown]
        public void TearDown() { if (File.Exists(_file)) File.Delete(_file); }

        private void Pack(params KeyValuePair<string, byte[]>[] entries)
        {
            using (ZipArchive zip = ZipFile.Open(_file, ZipArchiveMode.Create))
                foreach (KeyValuePair<string, byte[]> e in entries)
                    using (Stream s = zip.CreateEntry(e.Key).Open())
                        s.Write(e.Value, 0, e.Value.Length);
        }

        private static KeyValuePair<string, byte[]> Entry(string name, string text, Encoding encoding)
        {
            var bytes = new List<byte> { 3, 0, 8, 0, 77, 0 };
            bytes.AddRange(encoding.GetBytes(text));
            bytes.AddRange(new byte[] { 0, 0, 9, 200, 77 });
            return new KeyValuePair<string, byte[]>(name, bytes.ToArray());
        }

        [Test]
        public void CleanReleaseHasNoFindings()
        {
            Pack(Entry("assets/bin/Data/Managed/Metadata/global-metadata.dat", "MonsterMart.Game MonsterMart.Core GameManager release", Encoding.UTF8),
                Entry("AndroidManifest.xml", "com.novagames.monstermart", Encoding.Unicode));
            Assert.That(ReleaseInspector.Inspect(_file), Is.Empty);
        }

        [Test]
        public void DeveloperCodeIsFoundInAnyEncoding()
        {
            Pack(Entry("assets/bin/Data/Managed/Metadata/global-metadata.dat", "MonsterMart.Core MonsterMart.Developer.Panel", Encoding.UTF8),
                Entry("AndroidManifest.xml", "com.novagames.monstermart.dev", Encoding.Unicode), Entry("lib/arm64-v8a/libil2cpp.so", "MMMonsterMart.Developer", Encoding.UTF8));
            List<string> found = ReleaseInspector.Inspect(_file);
            Assert.That(found, Has.Count.EqualTo(3), string.Join("; ", found.ToArray()));
            Assert.That(found[0], Does.Contain("MonsterMart.Developer").And.Contain("global-metadata.dat"));
            Assert.That(found[1], Does.Contain("monstermart.dev"));
        }

        [Test]
        public void PermissionsAreReadFromApkAndAab()
        {
            Pack(Entry("AndroidManifest.xml", "x android.permission.INTERNET\0android.permission.VIBRATE", Encoding.Unicode));
            Assert.That(ReleaseInspector.Permissions(_file), Is.EqualTo(new[] { "android.permission.INTERNET", "android.permission.VIBRATE" }));
            File.Delete(_file);
            Pack(Entry("base/manifest/AndroidManifest.xml", "\u0012 android.permission.INTERNET\u001a", Encoding.UTF8), Entry("classes.dex", "android.permission.CAMERA", Encoding.UTF8));
            Assert.That(ReleaseInspector.Permissions(_file), Is.EqualTo(new[] { "android.permission.INTERNET" }));
        }

        [Test]
        public void UnneededPermissionsAreRemovedAndForbidden()
        {
            const string source = "<?xml version=\"1.0\" encoding=\"utf-8\"?><manifest xmlns:android=\"http://schemas.android.com/apk/res/android\">" +
                                  "<uses-permission android:name=\"android.permission.INTERNET\" /><uses-permission android:name=\"android.permission.VIBRATE\" />" +
                                  "<application android:label=\"x\"><activity android:name=\"a\" /></application></manifest>";
            var xml = new XmlDocument();
            xml.LoadXml(source);
            string[] unneeded = { "android.permission.INTERNET", "android.permission.CAMERA" };
            ManifestRules.Remove(xml, unneeded);
            Assert.That(xml.OuterXml, Does.Not.Contain("INTERNET").And.Contain("VIBRATE").And.Contain("activity"));
            ManifestRules.Forbid(xml, unneeded);

            var again = new XmlDocument();
            again.LoadXml(xml.OuterXml);
            var ns = new XmlNamespaceManager(again.NameTable);
            ns.AddNamespace("android", "http://schemas.android.com/apk/res/android");
            ns.AddNamespace("tools", "http://schemas.android.com/tools");
            foreach (string name in unneeded)
                Assert.That(again.SelectNodes("/manifest/uses-permission[@android:name='" + name + "' and @tools:node='remove']", ns).Count, Is.EqualTo(1), name);
            Assert.That(again.SelectNodes("/manifest/uses-permission", ns).Count, Is.EqualTo(3));
        }
    }
}
