using Albite.Collections;
using Albite.Diagnostics;
using Albite.Reader.Container.Epub;
using Albite.Storage;
using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Storage;

namespace Albite.Reader.Container.Test
{
    public class EpubContainerTest
    {
        private async Task testAsync(string resname)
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
                        EpubContainer epub = await EpubContainer.CreateAsync(zip);

                        // Dump it
                        dumpEpub(resname, epub);

                        // Unpack it
                        await epub.InstallAsync(temp.Path);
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
