namespace CloudNimble.XmlEssentials.Tests.POCOs
{

    /// <summary>
    /// A type whose override of an ignored required member is neither ignored nor required, so it takes the place of the
    /// member it overrides.
    /// </summary>
    public sealed class IgnoredRequiredOverride : IgnoredRequiredBase
    {

        #region Public Properties

        /// <summary>
        /// Gets or sets a value that is written and read.
        /// </summary>
        public override string Name { get; set; } = "d";

        #endregion

    }

}
