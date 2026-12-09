using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs.RootInheritance
{

    /// <summary>
    /// An interface that inherits a namespace, which the serializer refuses: an interface has no base class. It declares
    /// a derived type so that the serializer binds it as an object.
    /// </summary>
#pragma warning disable XMLESS3101 // No base class: the serializer refuses it, which is what is tested.
    [XmlRoot(InheritNamespace = true)]
    [XmlDerivedType<InheritingRssShape>("shape")]
    public interface IInheritingRssShape
#pragma warning restore XMLESS3101
    {
    }

}
