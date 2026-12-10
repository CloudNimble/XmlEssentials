namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// The parts of a program that a test compiles with the generator and runs, to compare what a generated context
    /// writes and reads with what the reflection resolver writes and reads.
    /// </summary>
    /// <remarks>
    /// <see cref="Harness"/> writes a value three ways: through the generated context, through a context generated
    /// with <c>GenerationMode = Serialization</c>, and through the reflection resolver. A serialization-only context
    /// has no metadata, so it writes through the write fast path or throws when the type has none; what it gives
    /// shows which path the generated context wrote with. The document the context wrote is then read back through
    /// the context and through the reflection resolver.
    /// </remarks>
    internal static class GeneratedProgram
    {

        #region Fields

        /// <summary>
        /// The <c>Both</c> class of the program: <c>Both.Write</c> and <c>Both.Read</c>.
        /// </summary>
        /// <remarks>
        /// <c>Both.Write</c> returns five lines: the document the context wrote; <c>fast path: same</c> or what the
        /// serialization-only context gave instead; <c>reflection: same</c> or what the reflection resolver wrote
        /// instead; the value the context read back; the value the reflection resolver read back.
        /// <c>Both.Read</c> returns what both read from a document, or both results when they differ. A failure is
        /// reported as the name of the exception and its message.
        /// </remarks>
        internal const string Harness = """

            public static class Both
            {
                public static string Try(Func<string> work)
                {
                    try
                    {
                        return work();
                    }
                    catch (Exception ex)
                    {
                        return ex.GetType().Name + ": " + ex.Message;
                    }
                }

                public static string Write<T>(T value, XmlTypeInfo<T> context, XmlTypeInfo<T> fastPath, XmlSerializerOptions reflection, Func<T, string> show)
                {
                    var generated = XmlSerializer.Serialize(value, context);
                    var fast = Try(() => XmlSerializer.Serialize(value, fastPath));
                    var reflected = XmlSerializer.Serialize(value, typeof(T), reflection);
                    return generated
                        + "\nfast path: " + (fast == generated ? "same" : fast)
                        + "\nreflection: " + (reflected == generated ? "same" : reflected)
                        + "\n" + Try(() => show(XmlSerializer.Deserialize(generated, context)!))
                        + "\n" + Try(() => show((T)XmlSerializer.Deserialize(generated, typeof(T), reflection)!));
                }

                public static string Read<T>(string document, XmlTypeInfo<T> context, XmlSerializerOptions reflection, Func<T, string> show)
                {
                    var byContext = Try(() => show(XmlSerializer.Deserialize(document, context)!));
                    var byReflection = Try(() => show((T)XmlSerializer.Deserialize(document, typeof(T), reflection)!));
                    return byContext == byReflection ? byContext : byContext + " | reflection: " + byReflection;
                }
            }
            """;

        /// <summary>
        /// The <c>xsi</c> declaration and the <c>xsi:nil</c> attribute of an element that holds null.
        /// </summary>
        internal const string Nil = " xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xsi:nil=\"true\"";

        /// <summary>
        /// The using directives of the program.
        /// </summary>
        internal const string Usings = """
            using System;
            using System.Collections.Generic;
            using System.Collections.Immutable;
            using System.Globalization;
            using System.Linq;
            using CloudNimble.Text.Xml;
            using CloudNimble.Text.Xml.Serialization;

            """;

        #endregion

    }

}
