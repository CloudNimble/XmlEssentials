namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The fully qualified names of the types the generator knows by name, as <see cref="SymbolHelpers.FullName"/>
    /// writes them and as generated source names them.
    /// </summary>
    /// <remarks>
    /// A type with a <see cref="Microsoft.CodeAnalysis.SpecialType"/> is known by that instead. These are the others.
    /// </remarks>
    internal static class WellKnownTypeNames
    {

        #region Fields

        /// <summary>
        /// <see cref="System.Numerics.BigInteger"/>.
        /// </summary>
        internal const string BigInteger = "global::System.Numerics.BigInteger";

        /// <summary>
        /// An array of <see cref="byte"/>.
        /// </summary>
        internal const string ByteArray = "global::System.Byte[]";

        /// <summary>
        /// An array of <see cref="byte"/>, as the XSD generator writes it.
        /// </summary>
        internal const string ByteArrayKeyword = "byte[]";

        /// <summary>
        /// <c>System.DateOnly</c>.
        /// </summary>
        internal const string DateOnly = "global::System.DateOnly";

        /// <summary>
        /// <see cref="System.DateTime"/>.
        /// </summary>
        internal const string DateTime = "global::System.DateTime";

        /// <summary>
        /// <see cref="System.DateTimeOffset"/>.
        /// </summary>
        internal const string DateTimeOffset = "global::System.DateTimeOffset";

        /// <summary>
        /// <see cref="System.Guid"/>.
        /// </summary>
        internal const string Guid = "global::System.Guid";

        /// <summary>
        /// <c>System.Half</c>.
        /// </summary>
        internal const string Half = "global::System.Half";

        /// <summary>
        /// <c>System.Int128</c>.
        /// </summary>
        internal const string Int128 = "global::System.Int128";

        /// <summary>
        /// <see cref="System.Memory{T}"/> of <see cref="byte"/>.
        /// </summary>
        internal const string MemoryOfByte = "global::System.Memory<byte>";

        /// <summary>
        /// <see cref="System.ReadOnlyMemory{T}"/> of <see cref="byte"/>.
        /// </summary>
        internal const string ReadOnlyMemoryOfByte = "global::System.ReadOnlyMemory<byte>";

        /// <summary>
        /// <c>System.TimeOnly</c>.
        /// </summary>
        internal const string TimeOnly = "global::System.TimeOnly";

        /// <summary>
        /// <see cref="System.TimeSpan"/>.
        /// </summary>
        internal const string TimeSpan = "global::System.TimeSpan";

        /// <summary>
        /// <c>System.UInt128</c>.
        /// </summary>
        internal const string UInt128 = "global::System.UInt128";

        /// <summary>
        /// <see cref="System.Uri"/>.
        /// </summary>
        internal const string Uri = "global::System.Uri";

        /// <summary>
        /// <see cref="System.Version"/>.
        /// </summary>
        internal const string Version = "global::System.Version";

        #endregion

    }

}
