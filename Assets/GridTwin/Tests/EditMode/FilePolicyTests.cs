using System.IO;
using GridTwin.Domain.Import;
using GridTwin.Runtime.Core;
using NUnit.Framework;

namespace GridTwin.Tests.EditMode
{
    public sealed class FilePolicyTests
    {
        #region State

        private static string Root => Path.Combine(Path.GetTempPath(), "GridTwinPolicyRoot");

        #endregion

        #region Tests

        [TestCase("../secrets.json")]
        [TestCase("..\\secrets.json")]
        [TestCase("sub/folder.json")]
        [TestCase("sub\\folder.json")]
        [TestCase("C:\\Windows\\win.json")]
        [TestCase("/etc/passwd.json")]
        [TestCase("..")]
        public void PathsOutsideTheDataFolder_AreRejected(string requested)
        {
            Assert.That(SubstationFilePolicy.TryResolve(Root, requested, out var path, out var error), Is.False);
            Assert.That(path, Is.Null);
            Assert.That(error, Is.Not.Empty);
        }

        [TestCase("layout.txt")]
        [TestCase("layout.json.exe")]
        [TestCase("layout")]
        public void WrongExtensions_AreRejected(string requested)
        {
            Assert.That(SubstationFilePolicy.TryResolve(Root, requested, out _, out _), Is.False);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase((string)null)]
        public void EmptyNames_AreRejected(string requested)
        {
            Assert.That(SubstationFilePolicy.TryResolve(Root, requested, out _, out _), Is.False);
        }

        [Test]
        public void PlainJsonName_ResolvesInsideRoot()
        {
            var resolved = SubstationFilePolicy.TryResolve(Root, "demo.JSON", out var path, out var error);

            Assert.That(resolved, Is.True, error);
            Assert.That(path, Does.StartWith(Path.GetFullPath(Root)));
        }

        [Test]
        public void SizeLimits_AreEnforced()
        {
            Assert.That(SubstationFilePolicy.IsSizeAllowed(0), Is.False);
            Assert.That(SubstationFilePolicy.IsSizeAllowed(1), Is.True);
            Assert.That(SubstationFilePolicy.IsSizeAllowed(ImportLimits.MaxFileBytes), Is.True);
            Assert.That(SubstationFilePolicy.IsSizeAllowed(ImportLimits.MaxFileBytes + 1), Is.False);
        }

        [Test]
        public void Loader_ReportsMissingFile()
        {
            var result = SubstationLoader.LoadFromStreamingAssets("does_not_exist.json");

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Report.ToString(), Does.Contain("not found"));
        }

        [Test]
        public void Loader_RejectsOversizedFile()
        {
            var directory = Path.Combine(Path.GetTempPath(), "GridTwinLoaderTest");
            Directory.CreateDirectory(directory);
            var file = Path.Combine(directory, "huge.json");
            try
            {
                using (var stream = File.Create(file))
                    stream.SetLength(ImportLimits.MaxFileBytes + 1);

                var result = SubstationLoader.LoadFromDirectory(directory, "huge.json");

                Assert.That(result.Succeeded, Is.False);
                Assert.That(result.Report.ToString(), Does.Contain("size"));
            }
            finally
            {
                File.Delete(file);
                Directory.Delete(directory);
            }
        }

        #endregion
    }
}
