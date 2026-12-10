using System;
using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Samples.Models.Telemetry
{

    /// <summary>
    /// One temperature reading, in the shape of a <c>Reading</c> element of <c>artifacts/telemetry/boiler-readings.xml</c>.
    /// </summary>
    [XmlRoot("Reading")]
    public sealed class SensorReading
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the name of the sensor that took the reading.
        /// </summary>
        public string? Sensor { get; set; }

        /// <summary>
        /// Gets or sets when the reading was taken.
        /// </summary>
        public DateTimeOffset Time { get; set; }

        /// <summary>
        /// Gets or sets the temperature, in degrees Celsius.
        /// </summary>
        public double Celsius { get; set; }

        #endregion

    }

}
