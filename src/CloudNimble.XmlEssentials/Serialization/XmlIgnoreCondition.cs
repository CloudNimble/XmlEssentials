namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Specifies when a property or field is ignored on serialization and deserialization.
    /// </summary>
    /// <remarks>
    /// The values and their meaning are those of <c>System.Text.Json.Serialization.JsonIgnoreCondition</c>.
    /// </remarks>
    public enum XmlIgnoreCondition
    {

        /// <summary>
        /// A member that is always serialized and deserialized.
        /// </summary>
        Never = 0,

        /// <summary>
        /// A member that is always ignored, on both serialization and deserialization. A constructor parameter of the
        /// same name is given the default of its type. On a required member it is refused when the type is first used.
        /// </summary>
        Always = 1,

        /// <summary>
        /// A member that is not written when its value is <see langword="null"/> or equals the default value for its type.
        /// </summary>
        WhenWritingDefault = 2,

        /// <summary>
        /// A member that is not written when its value is <see langword="null"/>. A member that is required and whose element
        /// is never nil (<c>IsNullable = false</c>) refuses a null instead, because a document may neither leave it out nor
        /// mark it nil.
        /// </summary>
        WhenWritingNull = 3,

        /// <summary>
        /// A member that is never written and is still read.
        /// </summary>
        WhenWriting = 4,

        /// <summary>
        /// A member that is never read and is still written. A document that gives it is accepted, and what it gives is
        /// skipped. A constructor parameter of the same name is still filled. On a required member that no constructor
        /// parameter fills it is refused when the type is first used.
        /// </summary>
        WhenReading = 5,

        /// <summary>
        /// A member that is not written when its value is a <see langword="null"/> reference. A nullable value
        /// type with no value, such as an <see cref="int"/>? that is <see langword="null"/>, is still written,
        /// as an element marked <c>xsi:nil</c>. This is what <c>System.Xml.Serialization.XmlSerializer</c> does.
        /// </summary>
        WhenWritingNullReference = 6,

    }

}
