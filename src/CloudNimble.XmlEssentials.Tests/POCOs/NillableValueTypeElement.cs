using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A member that asks to be nillable, whose type cannot hold null.
    /// </summary>
    public sealed class NillableValueTypeElement
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a member of a value type that is marked nillable.
        /// </summary>
#pragma warning disable XMLESS2200 // The type of the member cannot hold null: the binder refuses it, which is what is tested.
        [XmlElement(IsNullable = true)]
        public int Count { get; set; }
#pragma warning restore XMLESS2200

        #endregion

    }

}
