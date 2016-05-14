using Albite.Collections;
using Albite.Diagnostics;
using Albite.Storage;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Xml.Linq;

[assembly: InternalsVisibleTo("Albite.Reader.Container.Test")]

namespace Albite.Reader.Container.Epub
{
    /// <summary>
    /// Check http://idpf.org/epub/20/spec/OPF_2.0.1_draft.htm#Section2.4.1
    /// </summary>
    class NavigationControlFile : EpubXmlFile
    {
        public static string XmlNamespace { get { return "{http://www.daisy.org/z3986/2005/ncx/}"; } }

        public NavMap NavigationMap { get; private set; }
        public IEnumerable<NavList> NavigationLists { get; private set; }
        public IEnumerable<GuideReference> GuideReferences { get; private set; }

        /// <summary>
        /// Returns true if there was a problem with parsing the file.
        /// </summary>
        public bool HadErrors { get; private set; }

        private NavigationControlFile(IContainer container, string filename)
            : base(container, filename)
        {
            HadErrors = false;
        }

        public async static Task<NavigationControlFile> CreateAsync(
            IContainer container, string filename)
        {
            NavigationControlFile file = new NavigationControlFile(container, filename);
            await file.initAsync();
            return file;
        }

        public class NavMap : ITree<IContentItem>
        {
            public static readonly string ElementName = XmlNamespace + "navMap";

            // ITree
            public INode<IContentItem> Root { get; private set; }

            public IEnumerator<INode<IContentItem>> GetEnumerator()
            {
                return new DepthFirstTreeEnumerator<IContentItem>(Root);
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }

            public NavMap(NavigationControlFile ncf, XElement element)
            {
                XElement pointElement = element.Element(NavPoint.ElementName);
                if (pointElement != null)
                {
                    Root = new NavPoint(ncf, pointElement, 0);
                }
            }
        }

        public class NavPoint : NavContent, INode<IContentItem>, IContentItem
        {
            public static readonly string ElementName = XmlNamespace + "navPoint";

            // IContentItem
            public string Title { get { return Label; } }
            public string Location { get { return Src; } }

            // INode<IContentItem>
            public INode<IContentItem> FirstChild { get; private set; }
            public INode<IContentItem> NextSibling { get; private set; }
            public IContentItem Value { get { return this; } }

            public NavPoint(NavigationControlFile ncf, XElement element, int depth)
                : base(ncf, element)
            {
                XElement child = element.Element(ElementName);
                if (child != null)
                {
                    FirstChild = new NavPoint(ncf, child, depth + 1);
                }

                IEnumerable<XElement> nextElements = element.ElementsAfterSelf(ElementName);
                if (nextElements.Count() > 0)
                {
                    NextSibling = new NavPoint(ncf, nextElements.First(), depth);
                }
            }
        }

        public class NavList : NavLabel
        {
            public static readonly string ElementName = XmlNamespace + "navList";

            public NavTarget FirstTarget { get; private set; }

            public NavList(NavigationControlFile ncf, XElement element)
                : base(ncf, element)
            {
                XElement targetElement = element.Element(NavTarget.ElementName);
                if (targetElement != null)
                {
                    FirstTarget = new NavTarget(ncf, targetElement);
                }
            }
        }

        public class NavTarget : NavContent
        {
            public static readonly string ElementName = XmlNamespace + "navTarget";

            public NavTarget NextSibling { get; protected set; }

            public NavTarget(NavigationControlFile ncf, XElement element)
                : base(ncf, element)
            {
                IEnumerable<XElement> nextElements = element.ElementsAfterSelf(ElementName);
                if (nextElements.Count() > 0)
                {
                    NextSibling = new NavTarget(ncf, nextElements.First());
                }
            }
        }

        public abstract class NavContent : NavLabel
        {
            private static readonly string ElementName = XmlNamespace + "content";
            private static readonly string AttributeName = "src";

            public string Src { get; private set; }

            public NavContent(NavigationControlFile ncf, XElement element)
                : base(ncf, element)
            {
                XElement contentElement = element.Element(ElementName);
                if (contentElement == null)
                {
                    ncf.reportError("no content element");
                    return;
                }

                XAttribute srcAttribute = contentElement.Attribute(AttributeName);
                if (srcAttribute == null)
                {
                    ncf.reportError("no src attribute");
                    return;
                }

                Src = ncf.getPathFor(srcAttribute.Value);
            }
        }

        public abstract class  NavLabel
        {
            private static readonly string LabelName = XmlNamespace + "navLabel";
            private static readonly string TextName = XmlNamespace + "text";

            public string Label { get; private set; }

            public NavLabel(NavigationControlFile ncf, XElement element)
            {
                XElement labelElement = element.Element(LabelName);
                if (labelElement == null)
                {
                    ncf.reportError("no label element");
                    return;
                }

                XElement textElement = labelElement.Element(TextName);
                if (textElement == null)
                {
                    ncf.reportError("No text element");
                    return;
                }

                Label = textElement.Value;
            }
        }

        public enum GuideType
        {
            Cover,          // the book cover(s), jacket information, etc.
            TitlePage,      // page with possibly title, author, publisher, and other metadata
            Toc,            // Table of Contents
            Index,          // back-of-book style index
            Glossary,
            Acknowledgements,
            Bibliography,
            Colophon,
            CopyrightPage,
            Dedication,
            Epigraph,
            Foreword,
            Loi,            // List of Illustrations
            Lot,            // List of Tables
            Notes,
            Preface,
            Text,           // First "real" page of content (e.g. "Chapter 1")
            Unknown,
        }

        public class GuideReference
        {
            public static readonly string ElementName = XmlNamespace + "reference";

            public GuideType GuideType { get; private set; }
            public string Title { get; private set; }
            public string Href { get; private set; }

            public GuideReference(NavigationControlFile ncf, XElement element)
            {
                GuideType = GuideType.Unknown;

                XAttribute typeAttribute = element.Attribute("type");
                if (typeAttribute == null)
                {
                    ncf.reportError("no type attribute");
                }
                else
                {
                    string guideType = typeAttribute.Value;
                    try
                    {
                        // Need to handle those two cases rather ugly
                        if (guideType.Equals("title-page", StringComparison.OrdinalIgnoreCase))
                        {
                            GuideType = GuideType.TitlePage;
                        }
                        else if (guideType.Equals("copyright-page", StringComparison.OrdinalIgnoreCase))
                        {
                            GuideType = GuideType.CopyrightPage;
                        }
                        else
                        {
                            GuideType = (GuideType)Enum.Parse(typeof(GuideType), guideType, true);
                        }
                    }
                    catch (Exception)
                    {
                        ncf.reportError("unknown guide type " + guideType);
                    }
                }

                XAttribute titleAttribute = element.Attribute("title");
                if (titleAttribute == null)
                {
                    ncf.reportError("no title attribute for guide ref");
                }
                else
                {
                    Title = titleAttribute.Value;
                }

                XAttribute hrefAttribute = element.Attribute("href");
                if (hrefAttribute == null)
                {
                    ncf.reportError("no href attribute for guide ref");
                }
                else
                {
                    Href = ncf.getPathFor(hrefAttribute.Value);
                }
            }
        }

        private async Task initAsync()
        {
            XDocument doc = await GetDocumentAsync();

            // Get the root and check if the root has the correct name
            XElement rootElement = doc.Root;
            if (rootElement.Name != XmlNamespace + "ncx")
            {
                reportError("Root element for ncx has an incorrect name: " + rootElement.Name);
            }

            // Parse the nav map
            XElement navMapElement = rootElement.Element(NavMap.ElementName);
            processNavMap(navMapElement);

            // All nav lists
            processNavLists(rootElement);

            XElement guideElement = rootElement.Element(XmlNamespace + "guide");
            processGuide(guideElement);
        }

        private void processNavMap(XElement navMapElement)
        {
            if (navMapElement == null)
            {
                reportError("no NavMap");
                return;
            }

            NavigationMap = new NavMap(this, navMapElement);
        }

        private void processNavLists(XElement rootElement)
        {
            IEnumerable<XElement> elements = rootElement.Elements(NavList.ElementName);

            if (elements.Count() < 1)
            {
                // No point creatin the list
                return;
            }

            List<NavList> navigationLists = new List<NavList>();

            foreach (XElement element in elements)
            {
                navigationLists.Add(new NavList(this, element));
            }

            NavigationLists = navigationLists;
        }

        private void processGuide(XElement guideElement)
        {
            if (guideElement == null)
            {
                return;
            }

            IEnumerable<XElement> elements = guideElement.Elements(GuideReference.ElementName);
            if (elements.Count() < 1)
            {
                return;
            }

            List<GuideReference> guideReferences = new List<GuideReference>();

            foreach (XElement element in elements)
            {
                guideReferences.Add(new GuideReference(this, element));
            }

            GuideReferences = guideReferences;
        }

        private string getPathFor(string path)
        {
            string res = UriResolver.ResolveToString(path);

            if (!IsValidFileName(res))
            {
                reportError("Not a valid path for content: " + res);
                return null;
            }

            return res;
        }

        private void reportError(string msg)
        {
            Logger.LogMessage(msg);
            HadErrors = true;
        }
    }
}
