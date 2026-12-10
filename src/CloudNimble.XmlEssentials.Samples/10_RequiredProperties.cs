using System.IO;
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.XmlEssentials.Samples.Models.Serialization;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 10: rejects posted documents that lack a required member or hold one the type doesn't map.
    /// </summary>
    public static class RequiredProperties
    {

        #region Public Methods

        /// <summary>
        /// Reads a posted <see cref="Registration"/>, whose <c>Email</c> and <c>Plan</c> are required, and rejects one that leaves either out.
        /// </summary>
        /// <param name="path">The path of a posted registration, such as <c>artifacts/registrations/complete.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void Run(string path, TextWriter output)
        {
            try
            {
                using FileStream file = File.OpenRead(path);
                Registration registration = XmlSerializer.Deserialize<Registration>(file)
                    ?? throw new XmlException("The registration is nil.");

                output.WriteLine($"'{registration.Email}' chose {registration.Plan ?? "no plan"}");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Reads a <see cref="Coupon"/>, a positional record whose <c>Code</c> parameter has no default value.
        /// </summary>
        /// <param name="path">The path of a coupon, such as <c>artifacts/coupons/spring.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void ConstructorParameters(string path, TextWriter output)
        {
            try
            {
                using FileStream file = File.OpenRead(path);
                Coupon coupon = XmlSerializer.Deserialize<Coupon>(file)
                    ?? throw new XmlException("The coupon is nil.");

                output.WriteLine($"{coupon.Code}: {coupon.PercentOff}% off");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        /// <summary>
        /// Reads a <see cref="Coupon"/> with required constructor parameters turned off, so a missing parameter receives the default value of its type.
        /// </summary>
        /// <param name="path">The path of a coupon, such as <c>artifacts/coupons/missing-code.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="InvalidDataException">The file holds a nil coupon.</exception>
        public static void MissingParametersAllowed(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { RespectRequiredConstructorParameters = false };

            using FileStream file = File.OpenRead(path);
            Coupon coupon = XmlSerializer.Deserialize<Coupon>(file, options)
                ?? throw new InvalidDataException("The file holds a nil coupon.");

            output.WriteLine($"Code is null: {coupon.Code is null}, {coupon.PercentOff}% off");
        }

        /// <summary>
        /// Reads a posted <see cref="Registration"/> and rejects one that holds an element or attribute the type doesn't map.
        /// </summary>
        /// <param name="path">The path of a posted registration, such as <c>artifacts/registrations/with-coupon.xml</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        public static void UnmappedMembers(string path, TextWriter output)
        {
            var options = new XmlSerializerOptions { UnmappedMemberHandling = XmlUnmappedMemberHandling.Disallow };

            try
            {
                using FileStream file = File.OpenRead(path);
                XmlSerializer.Deserialize<Registration>(file, options);
                output.WriteLine($"Accepted {Path.GetFileName(path)}");
            }
            catch (XmlException ex)
            {
                output.WriteLine($"Rejected {Path.GetFileName(path)}: {ex.Message}");
            }
        }

        #endregion

    }

}
