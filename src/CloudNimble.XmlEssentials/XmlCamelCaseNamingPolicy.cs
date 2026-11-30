namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// Camel-cases a name as <c>System.Text.Json.JsonNamingPolicy.CamelCase</c> does.
    /// </summary>
    internal sealed class XmlCamelCaseNamingPolicy : XmlNamingPolicy
    {

        #region Public Methods

        /// <inheritdoc />
        public override string ConvertName(string name)
        {
            return ToCamel(name);
        }

        #endregion

    }

}
