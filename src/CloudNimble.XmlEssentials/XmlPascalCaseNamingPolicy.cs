namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// Pascal-cases a name as <c>System.Text.Json.JsonNamingPolicy.PascalCase</c> does: the words are joined with no
    /// separator, each with its first letter uppercase and the others lowercase.
    /// </summary>
    internal sealed class XmlPascalCaseNamingPolicy : XmlNamingPolicy
    {

        #region Public Methods

        /// <inheritdoc />
        public override string ConvertName(string name)
        {
            return ToSeparated(name, null, XmlWordCasing.Pascal);
        }

        #endregion

    }

}
