namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The code that creates the type info of an object type from metadata, built where the type is known as a symbol.
    /// </summary>
    /// <param name="Body">
    /// The statements of the method that creates the type info, one line each, starting at the column of the method's
    /// body. They end in <c>return XmlMetadataServices.CreateObjectInfo(options, objectInfo);</c>.
    /// </param>
    /// <param name="HandlerSlot">
    /// The index in <paramref name="Body"/> of the line the write fast path is given before, inside the initializer of
    /// <c>XmlObjectInfoValues&lt;T&gt;</c>, when the type has one.
    /// </param>
    /// <param name="Accessors">
    /// The declarations of the accessors <paramref name="Body"/> calls, one line each, starting at the column of the
    /// members of the context; empty when it calls none.
    /// </param>
    /// <param name="UsesPropertyHelper">
    /// Whether <paramref name="Body"/> calls the <c>__Property</c> helper, which the context then declares. Metadata
    /// written from a schema, before its classes exist as symbols, infers each property type through it.
    /// </param>
    /// <remarks>
    /// The metadata reads symbols, which cannot flow through the generator pipeline, so it is built in the transform.
    /// It is kept as lines and a slot, which compare by value for caching, and the emitter writes each line once at the
    /// indent it belongs at, with the handler in its slot. Nothing is split, searched or replaced.
    /// </remarks>
    internal readonly record struct ObjectMetadata(EquatableArray<string> Body, int HandlerSlot, EquatableArray<string> Accessors, bool UsesPropertyHelper);

}
