using System.Collections.Generic;
using System.IO;
using System.Linq;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Feeds;
using CloudNimble.XmlEssentials.Samples.Models.Serialization;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 12: reads and writes lists, arrays, and dictionaries, wrapped and unwrapped.
    /// </summary>
    public static class SerializeCollections
    {

        #region Public Methods

        /// <summary>
        /// Reads an RSS feed, whose items are repeated elements with no wrapper, into a list.
        /// </summary>
        /// <param name="path">The path of an RSS feed, such as <c>artifacts/feeds/release-notes.rss</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil feed.</exception>
        public static void Run(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { PropertyNamingPolicy = XmlNamingPolicy.CamelCase };

            using FileStream file = File.OpenRead(path);
            RssFeed feed = XmlSerializer.Deserialize<RssFeed>(file, options)
                ?? throw new InvalidDataException("The file holds a nil feed.");

            output.WriteLine($"{feed.Channel.Title}: {feed.Channel.Items.Count} releases, {feed.Channel.Items.Count(item => item.Category == "Fixes")} of them fixes");
            foreach (RssItem item in feed.Channel.Items.Take(3))
            {
                output.WriteLine($"  {item.Title}");
            }
        }

        /// <summary>
        /// Serializes an <see cref="Album"/>, whose list is written inside a wrapper element with named items.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Wrapped(TextWriter output)
        {
            var album = new Album { Title = "Kind of Blue", Tracks = ["So What", "Freddie Freeloader"] };
            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n", OmitXmlDeclaration = true };

            string xml = XmlSerializer.Serialize(album, options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Serializes a <see cref="NewsFeed"/>, whose repeated elements have a name that differs from the property name.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ItemNames(TextWriter output)
        {
            var feed = new NewsFeed { Title = "Releases", Entries = ["1.0.0 is out", "1.0.1 fixes a typo"] };
            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n", OmitXmlDeclaration = true };

            string xml = XmlSerializer.Serialize(feed, options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Serializes a <see cref="Scoreboard"/>, whose wrapped array uses the default item name.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void DefaultItemName(TextWriter output)
        {
            var board = new Scoreboard { Player = "Ada", Scores = [90, 85] };
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };

            output.WriteLine(XmlSerializer.Serialize(board, options));
        }

        /// <summary>
        /// Shows what is written for an empty and a null collection, wrapped and unwrapped.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void EmptyAndNull(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };

            output.WriteLine(XmlSerializer.Serialize(new Playlist { Name = "Empty", Tracks = [] }, options));
            output.WriteLine(XmlSerializer.Serialize(new Album { Title = "Empty", Tracks = [] }, options));
            output.WriteLine(XmlSerializer.Serialize(new Album { Title = "Null", Tracks = null }, options));
        }

        /// <summary>
        /// Reads an application's settings file, whose dictionary keys are element names, changes one setting, and saves the file.
        /// </summary>
        /// <param name="path">The path of a settings file to change, such as a copy of <c>artifacts/config/appsettings.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds nil settings.</exception>
        public static void Dictionaries(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" };

            AppSettings settings;
            using (FileStream file = File.OpenRead(path))
            {
                settings = XmlSerializer.Deserialize<AppSettings>(file, options)
                    ?? throw new InvalidDataException("The file holds nil settings.");
            }

            foreach ((string key, string value) in settings.Values)
            {
                output.WriteLine($"{key} = {value}");
            }

            settings.Values["Theme"] = "light";
            using (FileStream file = File.Create(path))
            {
                XmlSerializer.Serialize(file, settings, options);
            }
        }

        /// <summary>
        /// Serializes an <see cref="AppSettings"/> with a naming policy for its dictionary keys.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void DictionaryKeyPolicy(TextWriter output)
        {
            var settings = new AppSettings
            {
                Application = "Storefront",
                Values = new Dictionary<string, string> { ["PageSize"] = "20" },
            };

            var options = new XmlSerializerOptions
            {
                OmitXmlDeclaration = true,
                DictionaryKeyPolicy = XmlNamingPolicy.CamelCase,
            };

            string xml = XmlSerializer.Serialize(settings, options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Serializes a list, an array, and a dictionary as the document element.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void RootCollections(TextWriter output)
        {
            var options = new XmlSerializerOptions { OmitXmlDeclaration = true };

            var lines = new List<InvoiceLine>
            {
                new() { Sku = "KB-101", Quantity = 2 },
                new() { Sku = "MS-220", Quantity = 1 },
            };

            output.WriteLine(XmlSerializer.Serialize(lines, options));
            output.WriteLine(XmlSerializer.Serialize(new[] { 1, 2, 3 }, options));
            output.WriteLine(XmlSerializer.Serialize(new Dictionary<string, int> { ["Width"] = 4, ["Height"] = 3 }, options));
        }

        #endregion

    }

}
