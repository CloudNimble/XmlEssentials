namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The scalar types the write fast path writes with a call of its own on the writer.
    /// </summary>
    /// <remarks>
    /// A type with no kind is written through its type info. The kind is found once, from the type symbol or from
    /// the CLR name a schema type maps to (<see cref="ScalarKinds"/>), and the emitters decide by it.
    /// </remarks>
    internal enum ScalarKind
    {

        /// <summary>
        /// Not a scalar the fast path writes itself.
        /// </summary>
        None,

        /// <summary>
        /// <see cref="string"/>.
        /// </summary>
        String,

        /// <summary>
        /// <see cref="bool"/>.
        /// </summary>
        Boolean,

        /// <summary>
        /// <see cref="byte"/>.
        /// </summary>
        Byte,

        /// <summary>
        /// <see cref="sbyte"/>.
        /// </summary>
        SByte,

        /// <summary>
        /// <see cref="short"/>.
        /// </summary>
        Int16,

        /// <summary>
        /// <see cref="ushort"/>.
        /// </summary>
        UInt16,

        /// <summary>
        /// <see cref="int"/>.
        /// </summary>
        Int32,

        /// <summary>
        /// <see cref="uint"/>.
        /// </summary>
        UInt32,

        /// <summary>
        /// <see cref="long"/>.
        /// </summary>
        Int64,

        /// <summary>
        /// <see cref="ulong"/>.
        /// </summary>
        UInt64,

        /// <summary>
        /// <see cref="float"/>.
        /// </summary>
        Single,

        /// <summary>
        /// <see cref="double"/>.
        /// </summary>
        Double,

        /// <summary>
        /// <see cref="decimal"/>.
        /// </summary>
        Decimal,

        /// <summary>
        /// <see cref="System.DateTime"/>.
        /// </summary>
        DateTime,

        /// <summary>
        /// <see cref="System.DateTimeOffset"/>.
        /// </summary>
        DateTimeOffset,

        /// <summary>
        /// <c>System.DateOnly</c>.
        /// </summary>
        DateOnly,

        /// <summary>
        /// <c>System.TimeOnly</c>.
        /// </summary>
        TimeOnly,

        /// <summary>
        /// <see cref="System.TimeSpan"/>.
        /// </summary>
        TimeSpan,

        /// <summary>
        /// <see cref="System.Guid"/>.
        /// </summary>
        Guid,

    }

}
