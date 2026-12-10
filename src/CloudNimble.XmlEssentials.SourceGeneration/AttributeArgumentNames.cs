namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The names of the attribute arguments the generator reads: the properties of the runtime library's attributes.
    /// </summary>
    /// <remarks>
    /// The generator cannot reference the runtime library, so it cannot use <see langword="nameof"/> on them. Each
    /// name is written here once and must match the property it names.
    /// </remarks>
    internal static class AttributeArgumentNames
    {

        #region Fields

        /// <summary>
        /// <c>XmlAttributeAttribute.AttributeName</c>.
        /// </summary>
        internal const string AttributeName = "AttributeName";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.AttributeNamingPolicy</c>.
        /// </summary>
        internal const string AttributeNamingPolicy = "AttributeNamingPolicy";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.CharHandling</c>.
        /// </summary>
        internal const string CharHandling = "CharHandling";

        /// <summary>
        /// <c>XmlIgnoreAttribute.Condition</c>.
        /// </summary>
        internal const string Condition = "Condition";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.DefaultCollectionMapping</c>.
        /// </summary>
        internal const string DefaultCollectionMapping = "DefaultCollectionMapping";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.DefaultIgnoreCondition</c>.
        /// </summary>
        internal const string DefaultIgnoreCondition = "DefaultIgnoreCondition";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.DefaultNamespace</c>.
        /// </summary>
        internal const string DefaultNamespace = "DefaultNamespace";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.DefaultPropertyMapping</c>.
        /// </summary>
        internal const string DefaultPropertyMapping = "DefaultPropertyMapping";

        /// <summary>
        /// <c>ElementName</c> of <c>XmlElementAttribute</c>, <c>XmlArrayAttribute</c>, <c>XmlArrayItemAttribute</c>
        /// and <c>XmlRootAttribute</c>.
        /// </summary>
        internal const string ElementName = "ElementName";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.ElementNamingPolicy</c>.
        /// </summary>
        internal const string ElementNamingPolicy = "ElementNamingPolicy";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.EmitByteOrderMark</c>.
        /// </summary>
        internal const string EmitByteOrderMark = "EmitByteOrderMark";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.EnumHandling</c>.
        /// </summary>
        internal const string EnumHandling = "EnumHandling";

        /// <summary>
        /// <c>GenerationMode</c> of <c>XmlSourceGenerationOptionsAttribute</c> and <c>XmlSerializableAttribute&lt;T&gt;</c>.
        /// </summary>
        internal const string GenerationMode = "GenerationMode";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.IgnoreReadOnlyFields</c>.
        /// </summary>
        internal const string IgnoreReadOnlyFields = "IgnoreReadOnlyFields";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.IgnoreReadOnlyProperties</c>.
        /// </summary>
        internal const string IgnoreReadOnlyProperties = "IgnoreReadOnlyProperties";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.IncludeFields</c>.
        /// </summary>
        internal const string IncludeFields = "IncludeFields";

        /// <summary>
        /// <c>XmlPolymorphicAttribute.InferClosedTypePolymorphism</c>.
        /// </summary>
        internal const string InferClosedTypePolymorphism = "InferClosedTypePolymorphism";

        /// <summary>
        /// <c>XmlRootAttribute.InheritNamespace</c>.
        /// </summary>
        internal const string InheritNamespace = "InheritNamespace";

        /// <summary>
        /// <c>XmlElementAttribute.IsNullable</c>.
        /// </summary>
        internal const string IsNullable = "IsNullable";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.MaxDepth</c>.
        /// </summary>
        internal const string MaxDepth = "MaxDepth";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.MemberOrder</c>.
        /// </summary>
        internal const string MemberOrder = "MemberOrder";

        /// <summary>
        /// <c>Namespace</c> of <c>XmlAttributeAttribute</c>, <c>XmlElementAttribute</c>, <c>XmlArrayAttribute</c>,
        /// <c>XmlArrayItemAttribute</c> and <c>XmlRootAttribute</c>.
        /// </summary>
        internal const string Namespace = "Namespace";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.OmitXmlDeclaration</c>.
        /// </summary>
        internal const string OmitXmlDeclaration = "OmitXmlDeclaration";

        /// <summary>
        /// <c>Order</c> of <c>XmlElementAttribute</c> and <c>XmlArrayAttribute</c>.
        /// </summary>
        internal const string Order = "Order";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.PreferredObjectCreationHandling</c>.
        /// </summary>
        internal const string PreferredObjectCreationHandling = "PreferredObjectCreationHandling";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.PropertyNameCaseInsensitive</c>.
        /// </summary>
        internal const string PropertyNameCaseInsensitive = "PropertyNameCaseInsensitive";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.PropertyNamingPolicy</c>.
        /// </summary>
        internal const string PropertyNamingPolicy = "PropertyNamingPolicy";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.RespectNullableAnnotations</c>.
        /// </summary>
        internal const string RespectNullableAnnotations = "RespectNullableAnnotations";

        /// <summary>
        /// <c>XmlSerializableAttribute&lt;T&gt;.TypeInfoPropertyName</c>.
        /// </summary>
        internal const string TypeInfoPropertyName = "TypeInfoPropertyName";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.UnknownTypeHandling</c>.
        /// </summary>
        internal const string UnknownTypeHandling = "UnknownTypeHandling";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.UtcOffsetHandling</c>.
        /// </summary>
        internal const string UtcOffsetHandling = "UtcOffsetHandling";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.WriteIndented</c>.
        /// </summary>
        internal const string WriteIndented = "WriteIndented";

        /// <summary>
        /// <c>XmlSourceGenerationOptionsAttribute.XmlVersion</c>.
        /// </summary>
        internal const string XmlVersion = "XmlVersion";

        #endregion

    }

}
