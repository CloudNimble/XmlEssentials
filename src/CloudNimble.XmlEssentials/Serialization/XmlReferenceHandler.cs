namespace CloudNimble.Text.Xml.Serialization
{

    /// <summary>
    /// Defines how <see cref="XmlSerializer"/> deals with references on serialization and deserialization, and provides a base
    /// for handlers that create an <see cref="XmlReferenceResolver"/> for each operation.
    /// </summary>
    public abstract class XmlReferenceHandler
    {

        #region Public Properties

        /// <summary>
        /// Gets a handler that ignores an object when it is reached again from inside itself during serialization.
        /// </summary>
        /// <value>
        /// A handler that writes an object that is still being written, which is the object that closes a cycle, as a
        /// <see langword="null"/> in the same place.
        /// </value>
        /// <remarks>
        /// <para>
        /// Only a cycle is replaced. An object that is held in two places without a cycle, such as two members or two items
        /// of a list, is written in full each time, as it is by <c>ReferenceHandler.IgnoreCycles</c> in <c>System.Text.Json</c>.
        /// </para>
        /// <para>
        /// The object is written as a <see langword="null"/> would be, so the rules for a null decide what appears: a member
        /// is an empty element marked <c>xsi:nil="true"</c>, is left out when its ignore condition leaves a null out or when
        /// its element is never nil (<see cref="XmlElementAttribute.IsNullable"/> or <see cref="XmlArrayAttribute.IsNullable"/>
        /// is <see langword="false"/>), and is refused with <see cref="XmlException"/> when the member is required and never
        /// nil, or when <see cref="XmlSerializerOptions.RespectNullableAnnotations"/> refuses a null there. An item of a
        /// collection and a value of a dictionary are an element marked <c>xsi:nil="true"</c>.
        /// </para>
        /// <para>
        /// A member or item written by a custom <see cref="XmlConverter{T}"/> is handed the object, as System.Text.Json
        /// hands it to a converter, and the converter decides what to write. An object the converter passes on to the
        /// built-in converter of its type is written as an element marked <c>xsi:nil="true"</c>.
        /// </para>
        /// </remarks>
        public static XmlReferenceHandler IgnoreCycles { get; } = new XmlIgnoreCyclesReferenceHandler();

        /// <summary>
        /// Gets a handler that preserves references by writing identifier attributes on serialization and honoring them on deserialization.
        /// </summary>
        /// <value>
        /// A handler that writes an <c>id</c> attribute on each object and a <c>ref</c> attribute in place of an object that
        /// was already written. Both attributes are in the <c>urn:CloudNimble.Text.Xml:refs</c> namespace.
        /// </value>
        /// <remarks>
        /// A repeated object is replaced wherever it appears: as the document element, as the value of a member, and as an
        /// item of a collection. Value types and collections have no identifier.
        /// </remarks>
        public static XmlReferenceHandler Preserve { get; } = new XmlPreserveReferenceHandler();

        #endregion

        #region Public Methods

        /// <summary>
        /// When overridden in a derived class, returns the <see cref="XmlReferenceResolver"/> used for one serialization or deserialization call.
        /// </summary>
        /// <returns>
        /// The resolver to use for the operation.
        /// </returns>
        public abstract XmlReferenceResolver CreateResolver();

        #endregion

    }

}
