using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A class that derives directly from <see cref="object"/> and inherits a namespace, which the serializer refuses.
    /// </summary>
#pragma warning disable XMLESS3101 // No base class: the serializer refuses it, which is what is tested.
    [XmlRoot(InheritNamespace = true)]
    public class BaselessInheritingFeed
#pragma warning restore XMLESS3101
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string? Title { get; set; }

        #endregion

    }

}
