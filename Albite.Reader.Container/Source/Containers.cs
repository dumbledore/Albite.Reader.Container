using Albite.Reader.Container.Epub;
using Albite.Storage;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace Albite.Reader.Container
{
    public static class Containers
    {
        public async static Task<BookContainer> CreateAsync(
            IContainer container, string extension)
        {
            extension = extension.ToLowerInvariant();

            switch (extension)
            {
                case ".epub":
                    return await EpubContainer.CreateAsync(container);
            }

            throw new InvalidOperationException("Unknown container type");
        }

        private static readonly IEnumerable<string> Extensions
            = new ReadOnlyCollection<string>(new string[]
        {
            "epub",
        });

        public static IEnumerable<string> SupportedExtensions
        {
            get { return Extensions; }
        }

        private static readonly IEnumerable<string> Mimetypes
            = new ReadOnlyCollection<string>(new string[]
        {
            "application/epub+zip",
        });

        public static IEnumerable<string> SupportedMimetypes
        {
            get { return Mimetypes; }
        }
    }
}
