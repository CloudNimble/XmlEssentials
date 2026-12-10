using System;
using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.XmlEssentials.Samples.Models.Reference;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 37: reads a document that another system wrote in the forms it prefers, and writes the same values in the one
    /// form <see cref="XmlSerializer"/> writes.
    /// </summary>
    public static class SupportedTypes
    {

        #region Public Methods

        /// <summary>
        /// Reads a carrier's manifest whose GUID, Boolean, number, enumeration, and base64 values are written in other legal
        /// forms than the ones the serializer writes.
        /// </summary>
        /// <param name="path">The path of a manifest, such as <c>artifacts/shipping/manifest-legacy.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil manifest.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            Manifest manifest = XmlSerializer.Deserialize<Manifest>(file)
                ?? throw new InvalidDataException("The file holds a nil manifest.");

            output.WriteLine($"Manifest {manifest.Id}");
            output.WriteLine($"  Shipped {manifest.Shipped:u} ({manifest.Shipped.Kind}), {manifest.TransitTime} in transit");
            output.WriteLine($"  {manifest.Parcels} parcels, {manifest.WeightKg} kg, declared {manifest.DeclaredValue}, insured: {manifest.Insured}");
            output.WriteLine($"  Status {manifest.Status}, options {manifest.Options}");
            output.WriteLine($"  Signature {Convert.ToHexString(manifest.Signature)}");
            output.WriteLine($"  Tracking {manifest.TrackingUrl}");
        }

        /// <summary>
        /// Writes a manifest, to show the form the serializer writes each value in.
        /// </summary>
        /// <param name="path">The path of the manifest file to write.</param>
        public static void WriteManifest(string path)
        {
            var manifest = new Manifest
            {
                Id = new Guid("0f8fad5b-d9cb-469f-a165-70867728950e"),
                Shipped = new DateTime(2026, 3, 14, 9, 30, 0, DateTimeKind.Utc),
                TransitTime = TimeSpan.FromMinutes(90),
                Insured = true,
                Parcels = 3,
                WeightKg = 12.5,
                DeclaredValue = 1465.28m,
                Status = OrderStatus.Delivered,
                Options = DeliveryOptions.Express | DeliveryOptions.Insured,
                Signature = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10],
                TrackingUrl = new Uri("https://track.contoso.example/CF-88412-7Q?lang=en&view=full"),
            };

            using FileStream file = File.Create(path);
            XmlSerializer.Serialize(file, manifest, new XmlSerializerOptions { WriteIndented = true, NewLine = "\n" });
        }

        #endregion

    }

}
