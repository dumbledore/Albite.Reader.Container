using Albite.Test;
using Microsoft.VisualStudio.TestPlatform.UnitTestFramework;

namespace Albite.Reader.Container.Test.WindowsPhone
{
    [TestClass]
    public class EpubContainerTest : UnitTest
    {
        private readonly Test.EpubContainerTest _test = new Test.EpubContainerTest();

        [TestMethod]
        public void EmptyZip()
        {
            _test.EmptyZip();
        }

        [TestMethod]
        public void NoRootFile()
        {
            _test.NoRootFile();
        }

        [TestMethod]
        public void NoFullPathAttribute()
        {
            _test.NoFullPathAttribute();
        }

        [TestMethod]
        public void OnlyContainerXml()
        {
            _test.OnlyContainerXml();
        }

        [TestMethod]
        public void NoManifestInOpf()
        {
            _test.NoManifestInOpf();
        }

        [TestMethod]
        public void NoSpineInOpf()
        {
            _test.NoSpineInOpf();
        }

        [TestMethod]
        public void ZipWithBadEntityNames()
        {
            _test.ZipWithBadEntityNames();
        }

        [TestMethod]
        public void NoMetadataBadRoot()
        {
            _test.NoMetadataBadRoot();
        }

        [TestMethod]
        public void BadManifestBadSpine()
        {
            _test.BadManifestBadSpine();
        }

        [TestMethod]
        public void NoMetadataNoNcx()
        {
            _test.NoMetadataNoNcx();
        }

        [TestMethod]
        public void NcxFileMissing()
        {
            _test.NcxFileMissing();
        }

        [TestMethod]
        public void NoNavNcx()
        {
            _test.NoNavNcx();
        }

        [TestMethod]
        public void BadNavItems()
        {
            _test.BadNavItems();
        }

        [TestMethod]
        public void BadGuideReferences()
        {
            _test.BadGuideReferences();
        }

        [TestMethod]
        public void ItemsWithBadPaths()
        {
            _test.ItemsWithBadPaths();
        }

        [TestMethod]
        public void ValidEpubs()
        {
            _test.ValidEpubs();
        }
    }
}
