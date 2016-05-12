using Albite.Collections;
using Albite.Security.Cryptography;
using Albite.Storage;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Windows.Security.Cryptography.Core;

namespace Albite.Reader.Container
{
    public abstract class BookContainer : IContainer, IHashable
    {
        public bool HadErrors { get; protected set; }
        public bool Fallback { get; private set; }

        public BookContainer()
        {
            HadErrors = false;
        }

        protected BookContainer(bool fallback)
        {
            this.Fallback = fallback;
        }

        public Task<bool> InstallAsync(string path)
        {
            return InstallAsync(path, CancellationToken.None, null);
        }

        public abstract IEnumerable<string> Items { get; }
        public abstract string Title { get; }
        public abstract string Author { get; }
        public abstract string Cover { get; }
        public abstract IEnumerable<String> Spine { get; }
        public abstract ITree<IContentItem> Contents { get; }

        public abstract Task<bool> InstallAsync(
            string path, CancellationToken cancelToken, IProgress<double> progress);

        public abstract Task<IContainerEntry> GetEntryAsync(string entryName);
        public abstract byte[] ComputeHash(HashAlgorithmProvider provider);
        public abstract void Dispose();
    }
}
