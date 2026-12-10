using CloudNimble.Text.Xml.Serialization;

namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type created through a constructor with a parameter of the name of a required member that is always ignored.
    /// </summary>
    /// <remarks>
    /// The parameter of a member that is always ignored is given the default of its type, so it does not satisfy the
    /// requirement. XMLESS2100 reports the type when it is compiled, and is suppressed here so that the tests can show
    /// what the serializer does with it at run time.
    /// </remarks>
#pragma warning disable XMLESS2100 // The type is the subject of the test.
    public sealed class IgnoredRequiredConstructor
#pragma warning restore XMLESS2100
    {

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="IgnoredRequiredConstructor"/> class.
        /// </summary>
        /// <param name="name">The value of <see cref="Name"/>.</param>
        public IgnoredRequiredConstructor(string name)
        {
            Name = name;
        }

        #endregion

        #region Public Properties

        /// <summary>
        /// Gets a value that is required and never read or written.
        /// </summary>
        [XmlRequired]
        [XmlIgnore]
        public string Name { get; }

        #endregion

    }

}
