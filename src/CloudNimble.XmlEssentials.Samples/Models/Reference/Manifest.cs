using System;

namespace CloudNimble.XmlEssentials.Samples.Models.Reference
{

    /// <summary>
    /// A carrier's shipping manifest, in the shape of <c>artifacts/shipping/manifest-legacy.xml</c>: one member of each kind of
    /// built-in type a real document carries.
    /// </summary>
    /// <remarks>
    /// The properties are declared in the order their elements appear in the file, because that is the order the serializer writes them.
    /// </remarks>
    public sealed class Manifest
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the identifier the carrier gave the shipment.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets when the shipment left.
        /// </summary>
        public DateTime Shipped { get; set; }

        /// <summary>
        /// Gets or sets how long the shipment was in transit.
        /// </summary>
        public TimeSpan TransitTime { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the shipment is insured.
        /// </summary>
        public bool Insured { get; set; }

        /// <summary>
        /// Gets or sets the number of parcels.
        /// </summary>
        public int Parcels { get; set; }

        /// <summary>
        /// Gets or sets the weight of the shipment, in kilograms.
        /// </summary>
        public double WeightKg { get; set; }

        /// <summary>
        /// Gets or sets the value declared for customs and insurance.
        /// </summary>
        public decimal DeclaredValue { get; set; }

        /// <summary>
        /// Gets or sets how far the shipment has come.
        /// </summary>
        public OrderStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the delivery options the shipment was booked with.
        /// </summary>
        public DeliveryOptions Options { get; set; }

        /// <summary>
        /// Gets or sets the signature captured at delivery.
        /// </summary>
        public byte[] Signature { get; set; } = [];

        /// <summary>
        /// Gets or sets the page where the shipment can be tracked.
        /// </summary>
        public Uri? TrackingUrl { get; set; }

        #endregion

    }

}
