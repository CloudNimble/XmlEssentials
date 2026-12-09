using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Serialization;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 11: reads XML files into records, classes with constructors, init-only properties, and structs.
    /// </summary>
    public static class ImmutableTypes
    {

        #region Public Methods

        /// <summary>
        /// Reads a <see cref="Temperature"/>, a positional record, from a file.
        /// </summary>
        /// <param name="path">The path of the file, such as <c>artifacts/config/setpoint.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Temperature? setpoint = XmlSerializer.Deserialize<Temperature>(file);

            output.WriteLine(setpoint);
        }

        /// <summary>
        /// Reads a <see cref="Measurement"/>, whose read-only properties are set by its constructor.
        /// </summary>
        /// <param name="path">The path of the file, such as <c>artifacts/telemetry/voltage.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil measurement.</exception>
        public static void ParameterizedConstructor(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Measurement measurement = XmlSerializer.Deserialize<Measurement>(file)
                ?? throw new InvalidDataException("The file holds a nil measurement.");

            output.WriteLine($"{measurement.Name} = {measurement.Value}");
        }

        /// <summary>
        /// Reads a <see cref="DateRange"/> through the constructor marked with <c>[XmlConstructor]</c>.
        /// </summary>
        /// <param name="path">The path of the file, such as <c>artifacts/maintenance/window.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil date range.</exception>
        public static void ChosenConstructor(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            DateRange window = XmlSerializer.Deserialize<DateRange>(file)
                ?? throw new InvalidDataException("The file holds a nil date range.");

            output.WriteLine($"Closed from {window.Start:yyyy-MM-dd} to {window.End:yyyy-MM-dd}");
        }

        /// <summary>
        /// Reads <see cref="ConnectionSettings"/>, whose properties have <c>init</c> accessors and one has an initializer.
        /// </summary>
        /// <param name="path">The path of the file, such as <c>artifacts/config/connection.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds nil settings.</exception>
        public static void InitOnlyProperties(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            ConnectionSettings settings = XmlSerializer.Deserialize<ConnectionSettings>(file)
                ?? throw new InvalidDataException("The file holds nil settings.");

            output.WriteLine($"{settings.Host}:{settings.Port}");
        }

        /// <summary>
        /// Reads a <see cref="GeoPoint"/>, a read-only record struct.
        /// </summary>
        /// <param name="path">The path of the file, such as <c>artifacts/config/office-location.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Structs(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            GeoPoint office = XmlSerializer.Deserialize<GeoPoint>(file);

            output.WriteLine(office);
        }

        #endregion

    }

}
