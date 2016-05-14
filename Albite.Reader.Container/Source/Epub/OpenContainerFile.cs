using Albite.Storage;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Xml.Linq;

[assembly: InternalsVisibleTo("Albite.Reader.Container.Test")]

namespace Albite.Reader.Container.Epub
{
    /// <summary>
    /// Check http://idpf.org/epub/30/spec/epub30-ocf.html#sec-container-metainf
    /// </summary>
    class OpenContainerFile : EpubXmlFile
    {
        public static string Path { get { return "META-INF/container.xml"; } }
        public static string XmlNamespace { get { return "{urn:oasis:names:tc:opendocument:xmlns:container}"; } }

        public string OpfPath { get; private set; }

        private OpenContainerFile(IContainer container)
            : base(container, Path)
        {
        }

        public static async Task<OpenContainerFile> CreateAsync(IContainer container)
        {
            OpenContainerFile file = new OpenContainerFile(container);
            await file.initAsync();
            return file;
        }

        private async Task initAsync()
        {
            XDocument doc = await GetDocumentAsync();

            IEnumerable<XElement> elements = doc.Descendants(XmlNamespace + "rootfile");
            Assert(elements.Count() > 0, "No rootfile element");

            XAttribute attribute = elements.First().Attribute("full-path");
            Assert(attribute, "No full-path attribute");

            OpfPath = attribute.Value;
        }
    }
}
