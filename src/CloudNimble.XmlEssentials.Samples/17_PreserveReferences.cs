using System;
using System.Collections.Generic;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Shapes;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 17: serializes object graphs that hold the same object more than once.
    /// </summary>
    public static class PreserveReferences
    {

        #region Public Methods

        /// <summary>
        /// Reads a team whose members point back to their manager, with <see cref="XmlReferenceHandler.Preserve"/>, so
        /// every <c>Manager</c> is the one object at the root.
        /// </summary>
        /// <param name="path">The path of the team, such as <c>artifacts/org/team.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil employee.</exception>
        public static void Run(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { ReferenceHandler = XmlReferenceHandler.Preserve };

            using FileStream file = File.OpenRead(path);
            Employee lead = XmlSerializer.Deserialize<Employee>(file, options)
                ?? throw new InvalidDataException("The file holds a nil employee.");

            foreach (Employee report in lead.DirectReports)
            {
                output.WriteLine($"{report.Name} reports to {lead.Name}: {ReferenceEquals(report.Manager, lead)}");
            }
        }

        /// <summary>
        /// Serializes a graph with a cycle using <see cref="XmlReferenceHandler.IgnoreCycles"/>, which writes a repeated
        /// object as nil.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void IgnoreCycles(TextWriter output)
        {
            var tyler = new Employee { Name = "Tyler Stein" };
            var adrian = new Employee { Name = "Adrian King", Manager = tyler };
            tyler.DirectReports.Add(adrian);

            var options = new XmlSerializerOptions
            {
                ReferenceHandler = XmlReferenceHandler.IgnoreCycles,
                WriteIndented = true,
                NewLine = "\n",
            };

            string xml = XmlSerializer.Serialize(tyler, options);
            output.WriteLine(xml);
        }

        /// <summary>
        /// Serializes an object held by two members with <see cref="XmlReferenceHandler.Preserve"/>, which writes it
        /// once, and without it, which writes it twice.
        /// </summary>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ShareOneObject(TextWriter output)
        {
            var dana = new Employee { Name = "Dana Birkby" };
            var project = new Project { Name = "Atlas", Owner = dana, Reviewer = dana };

            var preserve = new XmlSerializerOptions
            {
                ReferenceHandler = XmlReferenceHandler.Preserve,
                OmitXmlDeclaration = true,
                DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull,
            };

            output.WriteLine(XmlSerializer.Serialize(project, preserve));

            var plain = new XmlSerializerOptions { OmitXmlDeclaration = true, DefaultIgnoreCondition = XmlIgnoreCondition.WhenWritingNull };
            output.WriteLine(XmlSerializer.Serialize(project, plain));
        }

        /// <summary>
        /// Reads a project whose identifiers are resolved by a custom <see cref="XmlReferenceResolver"/>, so the
        /// application can look the objects up afterward, and writes it with identifiers the resolver makes.
        /// </summary>
        /// <param name="path">The path of a project, such as <c>artifacts/org/project-atlas.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void UseCustomResolver(string path, TextWriter output)
        {
            var handler = new DirectoryReferenceHandler();
            var options = new XmlSerializerOptions { ReferenceHandler = handler };

            try
            {
                using FileStream file = File.OpenRead(path);
                Project project = XmlSerializer.Deserialize<Project>(file, options)
                    ?? throw new XmlException("The project is nil.");

                output.WriteLine($"{project.Name}: owner and reviewer are one object: {ReferenceEquals(project.Owner, project.Reviewer)}");
                output.WriteLine($"Directory: {string.Join(", ", handler.Directory.Keys)}");

                var writeOptions = new XmlSerializerOptions { ReferenceHandler = new DirectoryReferenceHandler(), OmitXmlDeclaration = true };
                output.WriteLine(XmlSerializer.Serialize(project, writeOptions));
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Serializes a graph with a cycle without a reference handler, which follows the cycle until the depth limit stops it.
        /// </summary>
        /// <exception cref="XmlException">Always: the cycle exceeds <see cref="XmlSerializerOptions.MaxDepth"/>.</exception>
        public static void WriteCycleWithoutHandler()
        {
            var tyler = new Employee { Name = "Tyler Stein" };
            var adrian = new Employee { Name = "Adrian King", Manager = tyler };
            tyler.DirectReports.Add(adrian);

            XmlSerializer.Serialize(tyler);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// A reference handler that keeps every identified object in a dictionary the caller can read after the
        /// document has been deserialized.
        /// </summary>
        private sealed class DirectoryReferenceHandler : XmlReferenceHandler
        {

            #region Public Properties

            /// <summary>
            /// Gets the objects that were read, keyed by the identifier the document gave them.
            /// </summary>
            public Dictionary<string, object> Directory { get; } = new(StringComparer.Ordinal);

            #endregion

            #region Public Methods

            /// <inheritdoc />
            public override XmlReferenceResolver CreateResolver()
            {
                return new DirectoryReferenceResolver(Directory);
            }

            #endregion

        }

        /// <summary>
        /// A resolver that stores and finds objects in a dictionary owned by its handler.
        /// </summary>
        /// <param name="directory">The dictionary that maps identifiers to objects.</param>
        private sealed class DirectoryReferenceResolver(Dictionary<string, object> directory) : XmlReferenceResolver
        {

            #region Public Methods

            /// <inheritdoc />
            public override void AddReference(string referenceId, object value)
            {
                directory[referenceId] = value;
            }

            /// <inheritdoc />
            public override string GetReference(object value, out bool alreadyExists)
            {
                foreach (KeyValuePair<string, object> pair in directory)
                {
                    if (ReferenceEquals(pair.Value, value))
                    {
                        alreadyExists = true;
                        return pair.Key;
                    }
                }

                alreadyExists = false;
                string id = $"object-{directory.Count + 1}";
                directory[id] = value;
                return id;
            }

            /// <inheritdoc />
            public override object? ResolveReference(string referenceId)
            {
                return directory.TryGetValue(referenceId, out object? value) ? value : null;
            }

            #endregion

        }

        #endregion

    }

}
