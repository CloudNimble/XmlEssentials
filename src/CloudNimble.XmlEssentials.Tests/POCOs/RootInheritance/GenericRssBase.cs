using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A generic base type that <see cref="XmlRootAttribute"/> names <c>gen</c>.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    [XmlRoot("gen")]
    public class GenericRssBase<T>
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        public T? Value { get; set; }

        #endregion

    }

}
