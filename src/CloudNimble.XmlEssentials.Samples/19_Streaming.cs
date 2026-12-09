using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipelines;
using System.Threading;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Telemetry;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 19: reads and writes XML files and request bodies one value at a time, without loading the whole document.
    /// </summary>
    public static class Streaming
    {

        #region Public Methods

        /// <summary>
        /// Streams a telemetry export one reading at a time and reports the readings above 85 °C.
        /// </summary>
        /// <param name="path">The path of a telemetry export, such as <c>artifacts/telemetry/boiler-readings.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <param name="cancellationToken">The token that stops the read.</param>
        /// <returns>A task that completes when the export has been read.</returns>
        public static async Task Run(string path, TextWriter output, CancellationToken cancellationToken = default)
        {
            int count = 0;

            await using FileStream file = File.OpenRead(path);
            try
            {
                await foreach (SensorReading? reading in XmlSerializer.DeserializeAsyncEnumerable<SensorReading>(file, cancellationToken: cancellationToken))
                {
                    if (reading is null)
                    {
                        output.WriteLine("A reading is missing");
                        continue;
                    }

                    count++;
                    if (reading.Celsius > 85)
                    {
                        output.WriteLine($"{reading.Time:HH:mm} {reading.Sensor} is at {reading.Celsius} C");
                    }
                }
            }
            catch (XmlException ex)
            {
                output.WriteLine($"The export breaks off after {count} readings: {ex.Message}");
                return;
            }

            output.WriteLine($"{count} readings");
        }

        /// <summary>
        /// Writes readings to a file as they arrive from a sensor.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        /// <returns>A task that completes when the sensor has no more readings and the file is written.</returns>
        public static async Task WriteSequence(string path)
        {
            await using FileStream file = File.Create(path);
            await XmlSerializer.SerializeAsyncEnumerable(file, ReadSensorAsync());
        }

        /// <summary>
        /// Appends readings to a log of separate documents, then reads the whole log back.
        /// </summary>
        /// <param name="path">The path of the log, such as a copy of <c>artifacts/telemetry/boiler-log.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <returns>A task that completes when the log has been written and read.</returns>
        public static async Task AppendToLog(string path, TextWriter output)
        {
            await using (FileStream log = new(path, FileMode.Append))
            {
                await XmlSerializer.SerializeAsyncEnumerable(log, ReadSensorAsync(), topLevelValues: true);
            }

            int count = 0;
            await using FileStream file = File.OpenRead(path);
            await foreach (SensorReading? reading in XmlSerializer.DeserializeAsyncEnumerable<SensorReading>(file, topLevelValues: true))
            {
                count++;
            }

            output.WriteLine($"The log holds {count} readings");
        }

        /// <summary>
        /// Reads the readings in an HTTP request body from its <see cref="PipeReader"/>, the way an ASP.NET Core endpoint receives it.
        /// </summary>
        /// <param name="body">The request body.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <returns>A task that completes when the body has been read.</returns>
        public static async Task ReadRequestBody(PipeReader body, TextWriter output)
        {
            int count = 0;
            await foreach (SensorReading? reading in XmlSerializer.DeserializeAsyncEnumerable<SensorReading>(body, topLevelValues: false))
            {
                count++;
            }

            output.WriteLine($"Received {count} readings");
        }

        /// <summary>
        /// Loads the reading a previous run saved, then saves the newest one in its place.
        /// </summary>
        /// <param name="path">The path of the checkpoint file, such as a copy of <c>artifacts/telemetry/checkpoint.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <returns>A task that completes when the checkpoint has been saved.</returns>
        public static async Task Checkpoint(string path, TextWriter output)
        {
            SensorReading? last;
            await using (FileStream file = File.OpenRead(path))
            {
                last = await XmlSerializer.DeserializeAsync<SensorReading>(file);
            }

            output.WriteLine(last is null ? "First run" : $"Resuming after {last.Time:yyyy-MM-dd HH:mm}");

            var newest = new SensorReading { Sensor = "boiler-1", Time = new DateTimeOffset(2026, 3, 15, 2, 0, 0, TimeSpan.Zero), Celsius = 69.25 };
            await using (FileStream file = File.Create(path))
            {
                await XmlSerializer.SerializeAsync(file, newest);
            }
        }

        #endregion

        #region Private Methods

        private static async IAsyncEnumerable<SensorReading> ReadSensorAsync()
        {
            double[] values = [69.25, 69, 68.75];
            var time = new DateTimeOffset(2026, 3, 15, 2, 0, 0, TimeSpan.Zero);

            foreach (double value in values)
            {
                await Task.Yield();
                yield return new SensorReading { Sensor = "boiler-1", Time = time, Celsius = value };
                time = time.AddMinutes(30);
            }
        }

        #endregion

    }

}
