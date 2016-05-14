using Albite.Collections;
using Albite.Diagnostics;
using Albite.Reader.Container.Epub;
using Albite.Storage;
using Albite.Test;
using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Storage;

namespace Albite.Reader.Container.Test
{
    public class EpubContainerTest
    {
        // These epubs should fail to load with an appropriate
        // exception being thrown

        // An empty zip file
        public void EmptyZip()
        {
            testInvalidAndFailing("Invalid.Fail.01.epub");
        }

        // There is a META-INF/container.xml, but it doesn't have a rootfile element
        public void NoRootFile()
        {
            testInvalidAndFailing("Invalid.Fail.02.epub");
        }

        // There is a META-INF/container.xml, the rootfile element is missing
        // the full-path attribute
        public void NoFullPathAttribute()
        {
            testInvalidAndFailing("Invalid.Fail.03.epub");
        }

        // There is a valid META-INF/container.xml, but nothing else
        public void OnlyContainerXml()
        {
            testInvalidAndFailing("Invalid.Fail.04.epub");
        }

        // No manifest in the OPF
        public void NoManifestInOpf()
        {
            testInvalidAndFailing("Invalid.Fail.05.epub");
        }

        // No spine in the OPF
        public void NoSpineInOpf()
        {
            testInvalidAndFailing("Invalid.Fail.06.epub");
        }

        // Valid zip but with weird entity names
        public void ZipWithBadEntityNames()
        {
            testInvalidAndFailing("Invalid.Fail.07.epub");
        }

        private void testInvalidAndFailing(string resname)
        {
            Assert.ThrowsExceptionFromTask<BookContainerException>(() =>
            {
                // Should fail even with the fallback
                return testAsync(resname, true);
            });
        }

        // These epubs are not valid and should produce error
        // messages, but should pass

        // No metadata. The root element is misspelled
        public void NoMetadataBadRoot()
        {
            testInvalidAndPassing("Invalid.Pass.01.epub");
        }

        // Manifest has items without an id or a href
        // Spine doesn't have a toc attribute, so no ncx would be loaded.
        // Spine has an element without a idref
        public void BadManifestBadSpine()
        {
            testInvalidAndPassing("Invalid.Pass.02.epub");
        }

        // The ncx item is missing even though the spine element has a toc attribute
        // The metadata is empty
        public void NoMetadataNoNcx()
        {
            testInvalidAndPassing("Invalid.Pass.03.epub");
        }

        // The ncx file is missing
        public void NcxFileMissing()
        {
            testInvalidAndPassing("Invalid.Pass.04.epub");
        }

        // No NavMap and NavLists in the ncx
        public void NoNavNcx()
        {
            testInvalidAndPassing("Invalid.Pass.05.epub");
        }

        // A misspelled root element.

        // A NavPoint without a content element.
        // A NavPoint with content but without a src attribute.
        // A NavPoint without a label element.
        // A NavPoint with a label but without a text element.

        // A NavList without a label element
        // A NavList with a label but without a text element.

        // A NavTarget without a content element.
        // A NavTarget with content but without a src attribute.
        // A NavTarget without a label element.
        // A NavTarget with a label but without a text element.
        public void BadNavItems()
        {
            testInvalidAndPassing("Invalid.Pass.06.epub");
        }

        // Has guide references
        // A guide ref with an unknown type
        // A guide ref with an empty string for a type
        // A guide ref without a type
        // A guide ref without a title
        // A guide ref without a href
        // A guide ref without attributes at all
        public void BadGuideReferences()
        {
            testInvalidAndPassing("Invalid.Pass.07.epub");
        }

        // Items with dangerous paths and invalid characters
        public void ItemsWithBadPaths()
        {
            testInvalidAndPassing("Invalid.Pass.08.epub");
        }

        // Should need fallback and have errors
        private void testInvalidAndPassing(string resname)
        {
            test(resname, true);
        }

        // These epubs should not fail and produce no error messages
        public void ValidEpubs()
        {
            // Should be no errors whatsoever
            test("Valid.aliceDynamic.epub", false);

            // Use fallback so that InstallAsync does not throw,
            // but make sure there are no errors while creating
            test("Valid.idpf.epub", true, false);
        }

        private void test(string resname, bool fallback)
        {
            test(resname, fallback, fallback);
        }

        private void test(string resname, bool fallback, bool expectErrors)
        {
            testAsync(resname, fallback, expectErrors).Wait();
        }

        private Task testAsync(string resname, bool fallback)
        {
            return testAsync(resname, fallback, fallback);
        }

        private async Task testAsync(string resname, bool fallback, bool expectErrors)
        {
            // Create a temp folder as an output
            StorageFolder temp = await ApplicationData.Current.TemporaryFolder.CreateFolderAsync(
                "container", CreationCollisionOption.GenerateUniqueName);

            try
            {
                // Add namespace
                resname = "Albite.Reader.Container.Test.Resources." + resname;

                // Get the resource
                using (Stream inputStream = this.GetResource(resname))
                {
                    // TODO
                    Logger.LogMessage("Opening ePub {0}", resname);

                    using (ZipContainer zip = new ZipContainer(inputStream))
                    {
                        // Create the ePub
                        EpubContainer epub = await EpubContainer.CreateAsync(zip, fallback);

                        // Dump it
                        dumpEpub(resname, epub);

                        // Unpack it
                        await epub.InstallAsync(temp.Path);

                        // Make sure we did get errors if we wanted fallback
                        // and NO errors if we did not.
                        Assert.AreEqual(expectErrors, epub.HadErrors);
                    }
                }
            }
            finally
            {
                // Cannot await in a finally clause
                temp.DeleteAsync().AsTask().Wait();
            }
        }

        private void dumpEpub(string resname, EpubContainer epub)
        {
            dumpOcf(epub.Ocf);
            dumpOpf(epub.Opf);
            dumpNcx(epub.Ncx);

            Logger.LogMessage("Errors opening {0}: {1}", resname,
                epub.HadErrors ? "y" : "n");
        }

        private void dumpOcf(OpenContainerFile ocf)
        {
            Logger.LogMessage("Opf Path: {0}", ocf.OpfPath);
        }

        private void dumpOpf(OpenPackageFile opf)
        {
            // Metadata
            Logger.LogMessage("Author: {0}", opf.Author);
            Logger.LogMessage("Title: {0}", opf.Title);
            Logger.LogMessage("Language: {0}", opf.Language);
            Logger.LogMessage("Publisher: {0}", opf.Publisher);
            Logger.LogMessage("Publication Date: {0}", opf.PublicationDate);
            Logger.LogMessage("Rights: {0}", opf.Rights);

            // Manifest
            foreach (string id in opf.ItemIds)
            {
                Logger.LogMessage("Item {0} => {1}", id, opf.Item(id));
            }

            // Spine
            foreach (string id in opf.Spine)
            {
                // Note that the spine contains not the item IDs (e.g. chapter01),
                // but the HREFs themselves (e.g. chapter01.xml)
                Logger.LogMessage("Spine {0}", id);
            }

            // Ncx location
            Logger.LogMessage("Ncx Path: {0}", opf.NcxPath);
        }

        private void dumpNcx(NavigationControlFile ncx)
        {
            if (ncx == null)
            {
                Logger.LogMessage("No NCX available");
                return;
            }

            // Dump the navigation map
            if (ncx.NavigationMap != null)
            {
                foreach (INode<IContentItem> node in ncx.NavigationMap)
                {
                    Logger.LogMessage("NavPoint. Label: {0}, Content: {1}",
                        node.Value.Title, node.Value.Location);
                }
            }

            // Dump the navigation lists
            if (ncx.NavigationLists != null)
            {
                foreach (NavigationControlFile.NavList navList in ncx.NavigationLists)
                {
                    dumpNavList(navList);
                }
            }

            // Dump the guide refs
            if (ncx.GuideReferences != null)
            {
                foreach (NavigationControlFile.GuideReference guideRef in ncx.GuideReferences)
                {
                    dumpGuideReference(guideRef);
                }
            }
        }

        private void dumpNavList(NavigationControlFile.NavList navList)
        {
            Logger.LogMessage("NavList {0}", navList.Label);

            NavigationControlFile.NavTarget navTarget = navList.FirstTarget;

            while (navTarget != null)
            {
                Logger.LogMessage("NavTarget. Label: {0}, Content: {1}",
                    navTarget.Label, navTarget.Src);

                navTarget = navTarget.NextSibling;
            }
        }

        private void dumpGuideReference(NavigationControlFile.GuideReference guideReference)
        {
            Logger.LogMessage("Guide Reference. Type: {0} Title: {1} Href: {2}",
                guideReference.GuideType, guideReference.Title, guideReference.Href);
        }
    }
}
