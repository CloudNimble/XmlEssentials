using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// A structure that inherits a namespace, which the serializer refuses: a structure has no base class.
    /// </summary>
#pragma warning disable XMLESS3101 // No base class: the serializer refuses it, which is what is tested.
    [XmlRoot(InheritNamespace = true)]
    public struct InheritingRssPoint
#pragma warning restore XMLESS3101
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets the value.
        /// </summary>
        public int X { get; set; }

        #endregion

    }

}
