using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A generic base type that <see cref="XmlRootAttribute"/> names <c>gen</c> in the namespace <c>urn:gen</c>.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    [XmlRoot("gen", Namespace = "urn:gen")]
    public class GenericNamespacedRssBase<T>
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        public T? Value { get; set; }

        #endregion

    }

}
