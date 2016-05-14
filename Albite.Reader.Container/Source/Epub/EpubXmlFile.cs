using Albite.Storage;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

[assembly: InternalsVisibleTo("Albite.Reader.Container.Test")]

namespace Albite.Reader.Container.Epub
{
    abstract class EpubXmlFile
    {
        protected IContainer Container { get; private set; }
        protected string Filename { get; private set; }

        protected RelativeUriResolver UriResolver { get; private set; }

        public EpubXmlFile(IContainer container, string filename)
        {
            Container = container;
            Filename = filename;

            UriResolver = new RelativeUriResolver(filename);
        }

        protected async Task<XDocument> GetDocumentAsync()
        {
            IContainerEntry entry = await Container.GetEntryAsync(Filename);
            using (Stream stream = await entry.OpenAsync())
            {
                // Setup the reader so that XDocument won't waste time on
                // comments and whitespace.
                XmlReaderSettings settings = new XmlReaderSettings();

                // Dtd Processing needs to be disabled.
                // Parsing apparently is no longer supported.
                settings.DtdProcessing = DtdProcessing.Ignore;
                settings.IgnoreComments = true;
                settings.IgnoreWhitespace = true;

                using (XmlReader reader = XmlReader.Create(stream, settings))
                {
                    return XDocument.Load(reader);
                }
            }
        }

        protected void Assert(object o, string message)
        {
            Assert(o != null, message);
        }

        protected void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new BookContainerException(message);
            }
        }

        protected bool IsValidFileName(string path)
        {
            if (path == null || path.Length < 1)
            {
                return false;
            }

            char[] chars = path.ToCharArray();

            // Check path ending
            switch (chars[chars.Length - 1])
            {
                case '.':
                case '/':
                case '\\':
                    return false;
            }

            foreach (char c in chars)
            {
                // bad chars
                switch (c)
                {
                    case '"':
                    case '*':
                    case ':':
                    case '<':
                    case '>':
                    case '?':
                    case '\u007F':
                        return false;
                }

                // bad ranges
                if (
                    ('\u0000' <= c && c <= '\u001F') || // C0 range
                    ('\u0080' <= c && c <= '\u009F') || // C1 range
                    ('\uE000' <= c && c <= '\uF8FF') || // Private Use Area
                    ('\uFDD0' <= c && c <= '\uFDEF') || // Non characters in Arabic Presentation Forms-A
                    ('\uFFF0' <= c && c <= '\uFFFF')    // Specials
                    )
                {
                    return false;
                }
            }

            return true;
        }
    }
}
