using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A choice of elements whose alternatives disagree about whether the member may be nil.
    /// </summary>
    public sealed class ConflictingNillableChoice
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a member that holds a number or a text, and says both that it may and may not be nil.
        /// </summary>
#pragma warning disable XMLESS2203 // The alternatives disagree: the binder refuses it, which is what is tested.
        [XmlElement<int>("Number", IsNullable = true)]
        [XmlElement<string>("Text", IsNullable = false)]
        public object? Value { get; set; }
#pragma warning restore XMLESS2203

        #endregion

    }

}
