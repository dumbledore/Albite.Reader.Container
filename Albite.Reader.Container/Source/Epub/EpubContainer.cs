using Albite.Collections;
using Albite.Diagnostics;
using Albite.Security.Cryptography;
using Albite.Storage;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Windows.Security.Cryptography.Core;
using Windows.Storage;

namespace Albite.Reader.Container.Epub
{
    public class EpubContainer : BookContainer
    {
        private IContainer _container;

        internal OpenContainerFile Ocf { get; private set; }
        internal OpenPackageFile Opf { get; private set; }
        internal NavigationControlFile Ncx { get; private set; }

        /// <summary>
        /// Creates a instance of EpubContainer
        /// </summary>
        /// <param name="container">The source IContainer</param>
        /// <param name="fallback">
        ///     If true, non-fatal errors when using this container won't cause
        ///     an exception. Use HadErrors to check if there were any.
        /// </param>
        private EpubContainer(IContainer container, bool fallback)
            : base(fallback)
        {
            this._container = container;
        }

        public static async Task<EpubContainer> CreateAsync(
            IContainer container, bool fallback = true)
        {
            EpubContainer file = new EpubContainer(container, fallback);
            await file.initAsync();
            return file;
        }

        private ReadOnlyCollection<string> _items;
        private ReadOnlyCollection<string> getItems()
        {
            if (_items == null)
            {
                // Copy the items from the manifest
                HashSet<string> itemsRes = new HashSet<string>(Opf.Items);

                // Don't forget to add the OCF, OPF and NCX
                // in case they are missing
                itemsRes.Add(OpenContainerFile.Path);
                itemsRes.Add(Ocf.OpfPath);
                if (Opf.NcxPath != null)
                {
                    itemsRes.Add(Opf.NcxPath);
                }

                string[] itemsArray = new string[itemsRes.Count];
                itemsRes.CopyTo(itemsArray);
                _items = new ReadOnlyCollection<string>(itemsArray);
            }

            return _items;
        }

        public override IEnumerable<string> Items
        {
            get { return getItems(); }
        }

        public override IEnumerable<String> Spine
        {
            get { return Opf.Spine; }
        }

        public override string Title
        {
            get { return Opf.Title; }
        }

        public override string Author
        {
            get { return Opf.Author; }
        }

        public override string Cover
        {
            get { return Opf.Cover; }
        }

        public override ITree<IContentItem> Contents
        {
            get { return Ncx != null ? Ncx.NavigationMap : null; }
        }

        public async override Task<bool> InstallAsync(
            string path, CancellationToken cancelToken, IProgress<double> progress)
        {
            bool hadErrors = false;
            ReadOnlyCollection<string> items = getItems();

            int i = 0;
            double itemCount = items.Count;

            StorageFolder folder = await StorageFolder.GetFolderFromPathAsync(path);

            foreach (string item in items)
            {
                cancelToken.ThrowIfCancellationRequested();

                try
                {
                    // file API expects paths to use forward slash only
                    StorageFile file = await folder.CreateFileAsync(item.Replace('/', '\\'));
                    using (var output = await file.OpenAsync(FileAccessMode.ReadWrite))
                    {
                        IContainerEntry entry = await GetEntryAsync(item);
                        using (Stream input = await entry.OpenAsync())
                        {
                            // CopyToAsync fails on Windows Phone
                            input.CopyTo(output.AsStream());
                        }
                    }
                }
                catch (Exception e)
                {
                    Logger.LogMessage("Failed unpacking {0}: {1}", item, e.Message);
                    hadErrors = true;

                    if (!Fallback)
                    {
                        throw e;
                    }
                }

                if (progress != null)
                {
                    // if we are in a task, report the
                    // current normalized progress
                    progress.Report(++i / itemCount);
                }
            }

            return hadErrors;
        }

        public async override Task<IContainerEntry> GetEntryAsync(string entryName)
        {
            // First check that this stream is there and/or is allowed to
            // be used at all.
            if (Opf.ContainsItem(entryName)
                || entryName == OpenContainerFile.Path
                || entryName == Ocf.OpfPath
                || entryName == Opf.NcxPath)
            {
                return await _container.GetEntryAsync(entryName);
            }

            throw new BookContainerException("Entity not found in book");
        }

        public override byte[] ComputeHash(HashAlgorithmProvider provider)
        {
            IHashable h = (IHashable)_container;
            return h.ComputeHash(provider);
        }

        public override void Dispose()
        {
            _container.Dispose();
        }

        private async Task initAsync()
        {
            try
            {
                // Read the container and extract the location to the OPF
                Ocf = await OpenContainerFile.CreateAsync(_container);

                // Read the manifest, spine & (optionally) metadata, .
                Opf = await OpenPackageFile.CreateAsync(_container, Ocf.OpfPath);

                // Read the table of contents. Don't crash on error.
                try
                {
                    if (Opf.NcxPath != null)
                    {
                        Ncx = await NavigationControlFile.CreateAsync(_container, Opf.NcxPath);
                    }
                    else
                    {
                        Logger.LogMessage("NCX not available");
                    }
                }
                catch (Exception e)
                {
                    Logger.LogMessage("Could not parse the ncx: {0}", e.Message);
                }
            }
            catch (Exception e)
            {
                Logger.LogMessage("Could not create the ePub container: {0}", e.Message);
                throw new BookContainerException("Processing the ePub container failed", e);
            }

            // Summarize the problems
            HadErrors |= Opf.HadErrors || Ncx == null || Ncx.HadErrors;
        }
    }
}
