using System;
using System.Buffers;
using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Unicode;
using System.Threading;
using System.Threading.Tasks;

namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// Provides a forward-only, non-cached writer for UTF-8 encoded XML text. This class cannot be inherited.
    /// </summary>
    /// <example>
    /// <code>
    /// var buffer = new ArrayBufferWriter&lt;byte&gt;();
    /// using (var writer = new Utf8XmlWriter(buffer, new XmlWriterOptions { OmitXmlDeclaration = true }))
    /// {
    ///     writer.WriteStartElement("root");
    ///     writer.WriteAttributeString("id", "1");
    ///     writer.WriteElementNumber("n", 42);
    ///     writer.WriteEndElement();
    /// }
    /// </code>
    /// </example>
    /// <remarks>
    /// The API follows the shape of <c>Utf8JsonWriter</c>. The writer writes to an <see cref="IBufferWriter{T}"/>
    /// or to a <see cref="Stream"/>, and the output is always UTF-8. Names and values can be passed as strings,
    /// as spans of characters, or as spans of UTF-8 bytes.
    /// <para>
    /// A limit on <see cref="XmlWriterOptions"/> that is 0 uses its default: 64 for <see cref="XmlWriterOptions.MaxDepth"/>,
    /// 1000 for <see cref="XmlWriterOptions.MaxAttributeCount"/>, and 1024 for <see cref="XmlWriterOptions.MaxNameByteCount"/>.
    /// </para>
    /// <para>
    /// <see cref="Dispose"/> and <see cref="DisposeAsync"/> flush the output. If elements are still open and
    /// <see cref="XmlWriterOptions.SkipValidation"/> is <see langword="false"/>, they then throw an
    /// <see cref="XmlException"/>, so the output written so far is not lost with the error.
    /// </para>
    /// </remarks>
    public sealed class Utf8XmlWriter : IDisposable, IAsyncDisposable
    {

        #region Fields

        /// <summary>
        /// The number of attributes on a start tag past which a new attribute is checked for a duplicate in a hash
        /// table of the attributes, instead of against each one.
        /// </summary>
        internal const int AttributeIndexThreshold = 16;

        /// <summary>
        /// The <see cref="XmlWriterName.Start"/> of an attribute's namespace that is a namespace binding: the binding index
        /// is the start less this. Smaller starts are <see cref="NoNamespace"/>, <see cref="XmlNamespace"/>,
        /// <see cref="XmlnsNamespace"/> and <see cref="XsiNamespace"/>.
        /// </summary>
        /// <remarks>
        /// An attribute names its namespace with a binding instead of a copy of the URI, so recording and comparing it
        /// costs the same however long the URI is (<see cref="AttributeNamespacesEqual"/>).
        /// </remarks>
        internal const int FirstBindingNamespace = 4;

        /// <summary>
        /// The number of distinct namespace prefixes and URIs a writer keeps for reuse.
        /// </summary>
        internal const int MaxInternedNamespaceValues = 64;

        /// <summary>
        /// The number of namespace bindings in scope at which the writer starts to find bindings through a
        /// <see cref="XmlWriterNamespaceIndex"/> instead of by searching them.
        /// </summary>
        internal const int NamespaceIndexThreshold = 64;

        /// <summary>
        /// The <see cref="XmlWriterName.Start"/> of the namespace of an attribute in no namespace.
        /// </summary>
        internal const int NoNamespace = 0;

        /// <summary>
        /// The <see cref="XmlWriterName.Start"/> of the namespace of an attribute in the <c>xml</c> namespace, which no binding declares.
        /// </summary>
        internal const int XmlNamespace = 1;

        /// <summary>
        /// The <see cref="XmlWriterName.Start"/> of the namespace of a namespace declaration.
        /// </summary>
        internal const int XmlnsNamespace = 2;

        /// <summary>
        /// The <see cref="XmlWriterName.Start"/> of the namespace of <c>xsi:nil</c>.
        /// </summary>
        internal const int XsiNamespace = 3;

        /// <summary>
        /// The <see cref="XmlNameHash"/> of each namespace no binding declares, by its <see cref="XmlWriterName.Start"/>
        /// (<see cref="NoNamespace"/> to <see cref="XsiNamespace"/>).
        /// </summary>
        private static readonly int[] s_fixedNamespaceHashes = [XmlNameHash.Empty, XmlNameHash.Xml, XmlNameHash.Xmlns, XmlNameHash.Xsi];

        /// <summary>
        /// The URI of each namespace no binding declares, by its <see cref="XmlWriterName.Start"/>
        /// (<see cref="NoNamespace"/> to <see cref="XsiNamespace"/>).
        /// </summary>
        private static readonly byte[][] s_fixedNamespaces = [[], XmlUtf8.Xml, XmlUtf8.Xmlns, XmlUtf8.Xsi];

        private int _attributeCount;

        /// <summary>
        /// The number of attributes of the open start tag that are in <see cref="_attributeTable"/>. -1 when a tag opens, until it
        /// has <see cref="AttributeIndexThreshold"/> attributes, so the first lookup of each tag fills the table.
        /// </summary>
        private int _attributeIndexed;

        /// <summary>
        /// The hash table of the attributes of the open start tag, by local name and namespace URI: an attribute index
        /// plus one, or zero for an empty place. The length is a power of two.
        /// </summary>
        private int[] _attributeTable = [];

        /// <summary>
        /// The names of the attributes on the open start tag, two entries for each: the local name, then
        /// the namespace URI.
        /// </summary>
        private XmlWriterName[] _attributes = new XmlWriterName[16];

        private int _attributesPerLine;

        private int _autoNs;

        private long _bracketEnd;

        private int _bracketRun;

        private byte[] _buffer;

        private int _buffered;

        private IBufferWriter<byte>? _bufferWriter;

        private long _committed;

        /// <summary>
        /// Where the value of a namespace declaration written as an attribute goes while the attribute is open
        /// (<see cref="BeginDeclarationAttribute"/>). Kept by the writer, so a second declaration allocates nothing.
        /// </summary>
        private Serialization.XmlPooledBufferWriter? _declarationBuffer;

        /// <summary>
        /// The prefix that the open attribute declares, empty for the default namespace; <see langword="null"/> when the
        /// open attribute, if any, is not a namespace declaration.
        /// </summary>
        private byte[]? _declarationPrefix;

        private int _depth;

        private bool _disposed;

        private bool _emittedBom;

        private XmlWriterFrame[] _frames = new XmlWriterFrame[8];

        private bool _hasContent;

        private bool _hasText;

        /// <summary>
        /// The destination, set aside while the value of a namespace declaration written as an attribute is collected.
        /// </summary>
        private IBufferWriter<byte>? _heldBufferWriter;

        private int _heldBuffered;

        private long _heldCommitted;

        private int _heldLineScanned;

        private Memory<byte> _heldMemory;

        private Stream? _heldStream;

        private bool _inAttribute;

        private int _indentSize;

        private bool _leafParentHadText;

        private byte[] _lineIndent = [];

        private int _lineIndentLength;

        private bool _lineOpen = true;

        private int _lineScanned;

        private int _maxAttributes;

        private int _maxDepth;

        private int _maxNameBytes;

        private Memory<byte> _memory;

        private byte[] _names;

        private int _namesLength;

        private bool _newLineIsCrLf;

        private Int8Buffer _nsCacheIndexes;

        private int _nsCacheMask;

        private int _nsCount;

        private XmlWriterNsBinding[]? _nsHeap;

        private XmlWriterNamespaceIndex? _nsIndex;

        private byte[][]? _nsInterned;

        private int _nsInternedCount;

        /// <summary>
        /// For each binding in <see cref="_nsHeap"/>, the <see cref="_tagSerial"/> of the last start tag that wrote a name with
        /// it while it was inherited. A declaration on that tag must not change what such a name means.
        /// </summary>
        private int[] _nsUsedBy = [];

        private XmlWriterOptions _options;

        private Serialization.XmlPooledBufferWriter? _rawDocument;

        private bool _seenRoot;

        private XmlWriterSegment _segment;

        private int _segmentCarry;

        private int _segmentCarryLength;

        private Stream? _stream;

        private byte[] _tagIndent = [];

        private int _tagIndentLength;

        /// <summary>
        /// Whether the open start tag's element was written in no namespace, as the caller asked, with no default namespace in
        /// scope. A declaration of a default namespace on the tag would move it.
        /// </summary>
        private bool _tagInNoNamespace;

        private bool _tagOpen;

        /// <summary>
        /// A number for the open start tag, one more than the last tag's (<see cref="_nsUsedBy"/>).
        /// </summary>
        private int _tagSerial;

        private XmlVersion _version;

        private bool _wroteDeclaration;

        #endregion

        #region Public Properties

        /// <summary>
        /// Gets the total number of bytes committed to the output by the current instance so far.
        /// </summary>
        /// <value>
        /// The number of bytes committed to the output. <see cref="Reset()"/> sets the value back to 0.
        /// </value>
        public long BytesCommitted => _declarationPrefix is null ? _committed : _heldCommitted;

        /// <summary>
        /// Gets the number of bytes written by the <see cref="Utf8XmlWriter"/> so far that have not yet been
        /// flushed to the output and committed.
        /// </summary>
        /// <value>
        /// The number of bytes written so far that have not yet been flushed to the output and committed.
        /// </value>
        public int BytesPending => _declarationPrefix is null ? _buffered : _heldBuffered;

        /// <summary>
        /// Gets the depth of the current element.
        /// </summary>
        /// <value>
        /// The number of elements that are open. The value is 0 at the document level, and 1 from the start tag
        /// of the root element to its end tag.
        /// </value>
        public int CurrentDepth => _depth;

        /// <summary>
        /// Gets the custom behavior when writing XML using this instance, which indicates whether to format the
        /// output while writing, whether to skip validation, and which limits apply.
        /// </summary>
        /// <value>
        /// The options that were passed to the constructor of this instance.
        /// </value>
        public XmlWriterOptions Options => _options;

        /// <summary>
        /// Gets the number of bytes of names the writer is holding: the names of the open elements and of
        /// the attributes on their start tags.
        /// </summary>
        internal int NameBytes => _namesLength;

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="Utf8XmlWriter"/> class using the specified
        /// <see cref="IBufferWriter{T}"/> to write the output to and customization options.
        /// </summary>
        /// <param name="bufferWriter">The destination for writing XML text.</param>
        /// <param name="options">
        /// The options that define the customized behavior of the writer. The default value writes XML that is
        /// not indented, with an XML declaration, and with validation.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="bufferWriter"/> is <see langword="null"/>.
        /// </exception>
        public Utf8XmlWriter(IBufferWriter<byte> bufferWriter, XmlWriterOptions options = default)
        {
            ArgumentNullException.ThrowIfNull(bufferWriter);
            _bufferWriter = bufferWriter;
            _buffer = [];
            _names = [];
            Configure(in options);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Utf8XmlWriter"/> class using the specified stream to
        /// write the output to and customization options.
        /// </summary>
        /// <param name="utf8Xml">The destination for writing XML text.</param>
        /// <param name="options">
        /// The options that define the customized behavior of the writer. The default value writes XML that is
        /// not indented, with an XML declaration, and with validation.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="utf8Xml"/> is <see langword="null"/>.
        /// </exception>
        public Utf8XmlWriter(Stream utf8Xml, XmlWriterOptions options = default)
        {
            ArgumentNullException.ThrowIfNull(utf8Xml);
            _stream = utf8Xml;
            _buffer = ArrayPool<byte>.Shared.Rent(XmlLimits.DefaultBufferSize);
            _memory = _buffer;
            _names = [];
            Configure(in options);
        }

        #endregion

        #region Public Methods

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                // A declaration that is still open was never written: what is collected for it is dropped.
                ReleaseDeclarationAttribute();

                // What has been written goes out first, so the caller has both the error and the output so far.
                Flush();
                if (!_options.SkipValidation && _depth > 0)
                {
                    throw XmlException.Create("The document has unclosed elements.");
                }
            }
            finally
            {
                ReturnBuffer();
                _disposed = true;
            }
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                ReleaseDeclarationAttribute();
                await FlushAsync().ConfigureAwait(false);
                if (!_options.SkipValidation && _depth > 0)
                {
                    throw XmlException.Create("The document has unclosed elements.");
                }
            }
            finally
            {
                ReturnBuffer();
                _disposed = true;
            }
        }

        /// <summary>
        /// Commits the XML text written so far, which makes it visible to the output destination.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// In the case of <see cref="IBufferWriter{T}"/>, this advances the underlying <see cref="IBufferWriter{T}"/>
        /// based on what has been written so far. In the case of <see cref="Stream"/>, this writes the data to the
        /// stream and flushes it.
        /// </remarks>
        public void Flush()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            // A declaration written as an attribute is not written until it ends. What is before it goes out now.
            var held = _declarationPrefix is not null;
            if (held)
            {
                SwapHeldOutput();
            }

            try
            {
                FlushBuffer();
                _stream?.Flush();
            }
            finally
            {
                if (held)
                {
                    SwapHeldOutput();
                }
            }
        }

        /// <summary>
        /// Asynchronously commits the XML text written so far, which makes it visible to the output destination.
        /// </summary>
        /// <param name="cancellationToken">The token to monitor for cancellation requests. The default value is <see cref="CancellationToken.None"/>.</param>
        /// <returns>
        /// A task representing the asynchronous flush operation.
        /// </returns>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed. This exception is stored into the returned task.
        /// </exception>
        /// <remarks>
        /// In the case of <see cref="IBufferWriter{T}"/>, this advances the underlying <see cref="IBufferWriter{T}"/>
        /// based on what has been written so far. In the case of <see cref="Stream"/>, this writes the data to the
        /// stream and flushes it asynchronously, while monitoring cancellation requests.
        /// </remarks>
        public async Task FlushAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            // As Flush does: a declaration written as an attribute is not written until it ends.
            var held = _declarationPrefix is not null;
            if (held)
            {
                SwapHeldOutput();
            }

            try
            {
                await FlushPendingAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                if (held)
                {
                    SwapHeldOutput();
                }
            }
        }

        /// <summary>
        /// Resets the internal state of this instance so that it can be reused to write a new document.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The writer continues to use the original writer options and the original output
        /// (either <see cref="IBufferWriter{T}"/> or <see cref="Stream"/>). Bytes that are still pending are
        /// discarded, as <c>Utf8JsonWriter.Reset</c> discards them, and <see cref="BytesCommitted"/> is set to 0.
        /// Call <see cref="Flush"/> first to keep what has been written.
        /// </remarks>
        public void Reset()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ReleaseDeclarationAttribute();

            // What is pending belongs to a document that is being abandoned, so it does not reach the output.
            _buffered = 0;
            _autoNs = 0;
            _bracketRun = 0;
            _segment = XmlWriterSegment.None;
            _segmentCarry = 0;
            _segmentCarryLength = 0;
            _committed = 0;
            _depth = 0;
            _emittedBom = false;
            _hasContent = false;
            _hasText = false;
            _inAttribute = false;
            _tagInNoNamespace = false;
            _tagOpen = false;
            _nsCacheMask = 0;
            _nsCount = 0;
            _nsIndex?.Clear();
            _lineIndentLength = 0;
            _lineOpen = true;
            _lineScanned = 0;
            _seenRoot = false;
            _wroteDeclaration = false;
            _namesLength = 0;
            _memory = _stream is not null ? _buffer : default;
        }

        /// <summary>
        /// Resets the internal state of this instance so that it can be reused with a new instance of
        /// <see cref="IBufferWriter{T}"/>.
        /// </summary>
        /// <param name="bufferWriter">The destination for writing XML text.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="bufferWriter"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The writer continues to use the original writer options but now writes to <paramref name="bufferWriter"/>
        /// as the new output. Bytes that are still pending are discarded; call <see cref="Flush"/> first to commit
        /// them to the previous output.
        /// </remarks>
        public void Reset(IBufferWriter<byte> bufferWriter)
        {
            ArgumentNullException.ThrowIfNull(bufferWriter);
            Reset();
            _bufferWriter = bufferWriter;
            _stream = null;
            _memory = default;
        }

        /// <summary>
        /// Resets the internal state of this instance so that it can be reused with a new instance of
        /// <see cref="Stream"/>.
        /// </summary>
        /// <param name="utf8Xml">The destination for writing XML text.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="utf8Xml"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The writer continues to use the original writer options but now writes to <paramref name="utf8Xml"/>
        /// as the new output. Bytes that are still pending are discarded; call <see cref="Flush"/> first to commit
        /// them to the previous output.
        /// </remarks>
        public void Reset(Stream utf8Xml)
        {
            ArgumentNullException.ThrowIfNull(utf8Xml);
            Reset();
            _stream = utf8Xml;
            _bufferWriter = null;
            if (_buffer.Length == 0)
            {
                _buffer = ArrayPool<byte>.Shared.Rent(XmlLimits.DefaultBufferSize);
            }

            _memory = _buffer;
        }

        /// <summary>
        /// Writes an attribute with the name specified as a string and an <see cref="int"/> value.
        /// </summary>
        /// <param name="name">The name of the attribute, without a prefix.</param>
        /// <param name="value">The number to write as the value of the attribute.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="name"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="name"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// </exception>
        public void WriteAttributeNumber(string name, int value)
        {
            ArgumentNullException.ThrowIfNull(name);
            WriteAttributeNumberLiteral(name, value);
        }

        /// <summary>
        /// Writes an attribute with the name specified as a string and a <see cref="long"/> value.
        /// </summary>
        /// <param name="name">The name of the attribute, without a prefix.</param>
        /// <param name="value">The number to write as the value of the attribute.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="name"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="name"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// </exception>
        public void WriteAttributeNumber(string name, long value)
        {
            ArgumentNullException.ThrowIfNull(name);
            WriteStartAttribute(name);
            WriteNumberValue(value);
            WriteEndAttribute();
        }

        /// <summary>
        /// Writes an attribute with the name specified as a string and a <see cref="double"/> value.
        /// </summary>
        /// <param name="name">The name of the attribute, without a prefix.</param>
        /// <param name="value">The number to write as the value of the attribute.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="name"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="name"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteAttributeNumber(string name, double value)
        {
            ArgumentNullException.ThrowIfNull(name);
            WriteStartAttribute(name);
            WriteNumberValue(value);
            WriteEndAttribute();
        }

        /// <summary>
        /// Writes an attribute with the name and the value specified as strings.
        /// </summary>
        /// <param name="name">The name of the attribute, without a prefix.</param>
        /// <param name="value">The value of the attribute, escaped as needed, or <see langword="null"/> to write an empty value.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="name"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="name"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// </exception>
        public void WriteAttributeString(string name, string? value)
        {
            WriteStartAttribute(name);
            if (value is not null)
            {
                WriteStringValue(value);
            }

            WriteEndAttribute();
        }

        /// <summary>
        /// Writes an attribute with the local name, the namespace URI, and the value specified as strings.
        /// </summary>
        /// <param name="localName">The local name of the attribute.</param>
        /// <param name="namespaceUri">The namespace URI of the attribute, or <see langword="null"/> or an empty string for none.</param>
        /// <param name="value">The value of the attribute, escaped as needed, or <see langword="null"/> to write an empty value.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same local name and namespace URI, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartAttribute(string, string, string)"/>.
        /// </remarks>
        public void WriteAttributeString(string localName, string? namespaceUri, string? value)
        {
            WriteStartAttribute(null, localName, namespaceUri);
            if (value is not null)
            {
                WriteStringValue(value);
            }

            WriteEndAttribute();
        }

        /// <summary>
        /// Writes an attribute with the prefix, the local name, the namespace URI, and the value specified as strings.
        /// </summary>
        /// <param name="prefix">The prefix of the attribute, or <see langword="null"/> or an empty string for none.</param>
        /// <param name="localName">The local name of the attribute.</param>
        /// <param name="namespaceUri">The namespace URI of the attribute, or <see langword="null"/> or an empty string for none.</param>
        /// <param name="value">The value of the attribute, escaped as needed, or <see langword="null"/> to write an empty value.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="localName"/> or <paramref name="prefix"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="prefix"/> is a prefix other than <c>xml</c> and <c>xmlns</c>, and <paramref name="namespaceUri"/> is <see langword="null"/> or empty.
        /// -or-
        /// The element already has an attribute with the same local name and namespace URI, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartAttribute(string, string, string)"/>.
        /// </remarks>
        public void WriteAttributeString(string? prefix, string localName, string? namespaceUri, string? value)
        {
            WriteStartAttribute(prefix, localName, namespaceUri);
            if (value is not null)
            {
                WriteStringValue(value);
            }

            WriteEndAttribute();
        }

        /// <summary>
        /// Writes an attribute with the name and the value specified as read-only spans of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8Name">The UTF-8 encoded name of the attribute, without a prefix.</param>
        /// <param name="utf8Value">The UTF-8 encoded value of the attribute, escaped as needed.</param>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="utf8Name"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// <paramref name="utf8Value"/> is not valid UTF-8, or contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteAttributeString(ReadOnlySpan<byte> utf8Name, ReadOnlySpan<byte> utf8Value)
        {
            WriteStartAttributeUtf8(utf8Name, [], []);
            WriteStringValue(utf8Value);
            WriteEndAttribute();
        }

        /// <summary>
        /// Writes an attribute with the name and the value specified as read-only spans of characters.
        /// </summary>
        /// <param name="name">The name of the attribute, without a prefix.</param>
        /// <param name="value">The value of the attribute, escaped as needed.</param>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="name"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteAttributeString(ReadOnlySpan<char> name, ReadOnlySpan<char> value)
        {
            WriteStartAttribute(name);
            WriteStringValue(value);
            WriteEndAttribute();
        }

        /// <summary>
        /// Writes a segment of binary data as base64 encoded text to the content of the current element or to the
        /// value of the current attribute.
        /// </summary>
        /// <param name="value">The segment of the binary data to write as base64 encoded text.</param>
        /// <param name="isFinalSegment"><see langword="true"/> to indicate that this is the final segment of the binary data; otherwise, <see langword="false"/>.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// -or-
        /// A value of another kind is being written in segments.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <example>
        /// <code>
        /// writer.WriteStartElement("data");
        /// writer.WriteBase64StringSegment([1], isFinalSegment: false);
        /// writer.WriteBase64StringSegment([2], isFinalSegment: true);
        /// writer.WriteEndElement();
        /// // &lt;data&gt;AQI=&lt;/data&gt;
        /// </code>
        /// </example>
        /// <remarks>
        /// The segments together are written as <see cref="WriteBase64StringValue(ReadOnlySpan{byte})"/> writes the
        /// whole data: one base64 value, padded only at its end. A segment can be any length. The writer keeps the
        /// one or two bytes that do not fill a group of three and encodes them with the next segment. After a
        /// segment that is not final, the next call on the writer must be the next segment, apart from
        /// <see cref="Flush"/> and <see cref="FlushAsync(CancellationToken)"/>; any other call throws an
        /// <see cref="XmlException"/>.
        /// </remarks>
        public void WriteBase64StringSegment(ReadOnlySpan<byte> value, bool isFinalSegment)
        {
            var carry = BeginSegment(XmlWriterSegment.Base64, out var carryLength);
            if (carryLength > 0)
            {
                Span<byte> group = stackalloc byte[3];
                for (var i = 0; i < carryLength; i++)
                {
                    group[i] = (byte)(carry >> (8 * i));
                }

                var take = Math.Min(group.Length - carryLength, value.Length);
                value[..take].CopyTo(group[carryLength..]);
                group = group[..(carryLength + take)];
                value = value[take..];
                if (group.Length < 3 && !isFinalSegment)
                {
                    EndSegment(XmlWriterSegment.Base64, PackCarry(group), group.Length);
                    return;
                }

                // A whole group encodes with no padding. A short one is the end of the data, and nothing follows it.
                WriteBase64StringValue(group);
            }

            var tail = isFinalSegment ? 0 : value.Length % 3;
            WriteBase64StringValue(value[..^tail]);
            if (isFinalSegment)
            {
                return;
            }

            EndSegment(XmlWriterSegment.Base64, PackCarry(value[^tail..]), tail);
        }

        /// <summary>
        /// Writes binary data as base64 encoded text to the content of the current element or to the value of the
        /// current attribute.
        /// </summary>
        /// <param name="bytes">The binary data to write as base64 encoded text.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteBase64StringValue(ReadOnlySpan<byte> bytes)
        {
            ThrowIfDisposed();
            if (!_inAttribute)
            {
                if (_depth == 0)
                {
                    throw XmlException.Create("Text is not allowed at the document level.");
                }

                CloseStartTag();
                MarkText();
            }

            var max = Base64.GetMaxEncodedToUtf8Length(bytes.Length);
            Ensure(max);
            Base64.EncodeToUtf8(bytes, _memory.Span[_buffered..], out _, out var written);
            _buffered += written;
        }

        /// <summary>
        /// Writes a <see cref="bool"/> value (as the XML literal <c>true</c> or <c>false</c>) to the content of the
        /// current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value"><see langword="true"/> to write <c>true</c>; <see langword="false"/> to write <c>false</c>.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteBooleanValue(bool value)
        {
            var text = value ? "true"u8 : "false"u8;
            text.CopyTo(BeginPlainValue(text.Length));
            _buffered += text.Length;
        }

        /// <summary>
        /// Writes a CDATA section (<c>&lt;![CDATA[...]]&gt;</c>) with the text specified as a string.
        /// </summary>
        /// <param name="text">The text of the CDATA section. It is written as it is, without escaping.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="text"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// The writer is not inside an element, or an attribute is open.
        /// -or-
        /// <paramref name="text"/> contains <c>]]&gt;</c>.
        /// -or-
        /// <paramref name="text"/> contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteCData(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            WriteCData(text.AsSpan());
        }

        /// <summary>
        /// Writes a CDATA section (<c>&lt;![CDATA[...]]&gt;</c>) with the text specified as a read-only span of characters.
        /// </summary>
        /// <param name="text">The text of the CDATA section. It is written as it is, without escaping.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element, or an attribute is open.
        /// -or-
        /// <paramref name="text"/> contains <c>]]&gt;</c>.
        /// -or-
        /// <paramref name="text"/> contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteCData(ReadOnlySpan<char> text)
        {
            WriteCData(EncodeUtf8(text, stackalloc byte[256], out _));
        }

        /// <summary>
        /// Writes a CDATA section (<c>&lt;![CDATA[...]]&gt;</c>) with the text specified as a read-only span of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8Value">The UTF-8 encoded text of the CDATA section. It is written as it is, without escaping.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element, or an attribute is open.
        /// -or-
        /// <paramref name="utf8Value"/> contains <c>]]&gt;</c>.
        /// -or-
        /// <paramref name="utf8Value"/> is not valid UTF-8, or contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteCData(ReadOnlySpan<byte> utf8Value)
        {
            ThrowIfDisposed();
            if (_depth == 0)
            {
                throw XmlException.Create("CDATA is not allowed at the document level.");
            }

            if (_inAttribute)
            {
                throw XmlException.Create("CDATA is not allowed in an attribute value.");
            }

            if (utf8Value.IndexOf("]]>"u8) >= 0)
            {
                throw XmlException.Create("CDATA must not contain ']]>'.");
            }

            ValidateContentChars(utf8Value);

            CloseStartTag();
            MarkText();
            WriteRaw("<![CDATA["u8);
            WriteRawLines(utf8Value);
            WriteRaw("]]>"u8);
        }

        /// <summary>
        /// Writes a comment (<c>&lt;!--...--&gt;</c>) with the text specified as a string.
        /// </summary>
        /// <param name="value">The text of the comment. It is written as it is, without escaping.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="value"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// An attribute is open.
        /// -or-
        /// <paramref name="value"/> contains <c>--</c> or ends with <c>-</c>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// A comment can be written inside an element, and before or after the root element.
        /// </remarks>
        public void WriteComment(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            WriteComment(value.AsSpan());
        }

        /// <summary>
        /// Writes a comment (<c>&lt;!--...--&gt;</c>) with the text specified as a read-only span of characters.
        /// </summary>
        /// <param name="value">The text of the comment. It is written as it is, without escaping.</param>
        /// <exception cref="XmlException">
        /// An attribute is open.
        /// -or-
        /// <paramref name="value"/> contains <c>--</c> or ends with <c>-</c>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// A comment can be written inside an element, and before or after the root element.
        /// </remarks>
        public void WriteComment(ReadOnlySpan<char> value)
        {
            WriteComment(EncodeUtf8(value, stackalloc byte[256], out _));
        }

        /// <summary>
        /// Writes a comment (<c>&lt;!--...--&gt;</c>) with the text specified as a read-only span of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8Value">The UTF-8 encoded text of the comment. It is written as it is, without escaping.</param>
        /// <exception cref="XmlException">
        /// An attribute is open.
        /// -or-
        /// <paramref name="utf8Value"/> contains <c>--</c> or ends with <c>-</c>.
        /// -or-
        /// <paramref name="utf8Value"/> is not valid UTF-8, or contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// A comment can be written inside an element, and before or after the root element.
        /// </remarks>
        public void WriteComment(ReadOnlySpan<byte> utf8Value)
        {
            ThrowIfDisposed();
            if (_inAttribute)
            {
                throw XmlException.Create("A comment is not allowed in an attribute value.");
            }

            if (utf8Value.IndexOf("--"u8) >= 0 || (utf8Value.Length > 0 && utf8Value[^1] is (byte)'-'))
            {
                throw XmlException.Create("Comments must not contain '--' or end with '-'.");
            }

            ValidateContentChars(utf8Value);

            if (_depth > 0)
            {
                CloseStartTag();
                MarkContent();
            }
            else
            {
                EnsureDeclaration();
            }

            // A comment between elements gets a line of its own, as an element does.
            WriteElementIndent(_depth);
            WriteRaw("<!--"u8);
            WriteRawLines(utf8Value);
            WriteRaw("-->"u8);
        }

        /// <summary>
        /// Writes a default namespace declaration (<c>xmlns="namespaceUri"</c>) on the start tag of the current
        /// element, with the namespace URI specified as a string.
        /// </summary>
        /// <param name="namespaceUri">The namespace URI to declare as the default namespace. An empty string removes the default namespace.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="namespaceUri"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or an attribute is still open.
        /// -or-
        /// <paramref name="namespaceUri"/> is the <c>xml</c> or the <c>xmlns</c> namespace.
        /// -or-
        /// The element already declares a default namespace, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// The element was written in a stated namespace, as the default namespace in scope or as no namespace, and the
        /// declaration would change it.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The binding is in scope for the element and its descendants. A declaration counts as an attribute
        /// toward <see cref="XmlWriterOptions.MaxAttributeCount"/>. An attribute named <c>xmlns</c> or <c>xmlns:prefix</c>, or
        /// in the <c>xmlns</c> namespace, is the same declaration, checked the same way. A declaration applies to the whole
        /// start tag, so it cannot change the namespace of a name the tag has already written with a binding it
        /// inherited. An element written with no namespace stated takes the default namespace declared on its own tag.
        /// </remarks>
        public void WriteDefaultNamespace(string namespaceUri)
        {
            ArgumentNullException.ThrowIfNull(namespaceUri);
            WriteDefaultNamespace(EncodeUtf8(namespaceUri, stackalloc byte[256], out _));
        }

        /// <summary>
        /// Writes a default namespace declaration (<c>xmlns="namespaceUri"</c>) on the start tag of the current
        /// element, with the namespace URI specified as a read-only span of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8NamespaceUri">The UTF-8 encoded namespace URI to declare as the default namespace. An empty span removes the default namespace.</param>
        /// <exception cref="XmlException">
        /// No start tag is open, or an attribute is still open.
        /// -or-
        /// <paramref name="utf8NamespaceUri"/> is the <c>xml</c> or the <c>xmlns</c> namespace.
        /// -or-
        /// The element already declares a default namespace, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// The element was written in a stated namespace, as the default namespace in scope or as no namespace, and the
        /// declaration would change it.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The binding is in scope for the element and its descendants. A declaration counts as an attribute
        /// toward <see cref="XmlWriterOptions.MaxAttributeCount"/>. An attribute named <c>xmlns</c> or <c>xmlns:prefix</c>, or
        /// in the <c>xmlns</c> namespace, is the same declaration, checked the same way. A declaration applies to the whole
        /// start tag, so it cannot change the namespace of a name the tag has already written with a binding it
        /// inherited. An element written with no namespace stated takes the default namespace declared on its own tag.
        /// </remarks>
        public void WriteDefaultNamespace(ReadOnlySpan<byte> utf8NamespaceUri)
        {
            RegisterNamespace([], utf8NamespaceUri);
            WriteRegisteredNamespace([], utf8NamespaceUri);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and binary data, encoded as base64 text, as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="bytes">The binary data to write as base64 encoded text.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementBase64String(string localName, ReadOnlySpan<byte> bytes)
        {
            WriteStartElement(localName);
            WriteBase64StringValue(bytes);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and binary data,
        /// encoded as base64 text, as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="bytes">The binary data to write as base64 encoded text.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementBase64String(ReadOnlySpan<char> localName, ReadOnlySpan<byte> bytes)
        {
            WriteStartElement(localName);
            WriteBase64StringValue(bytes);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and binary data,
        /// encoded as base64 text, as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="bytes">The binary data to write as base64 encoded text.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementBase64String(ReadOnlySpan<byte> utf8LocalName, ReadOnlySpan<byte> bytes)
        {
            WriteStartElement(utf8LocalName);
            WriteBase64StringValue(bytes);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and binary data, encoded as base64 text, as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="bytes">The binary data to write as base64 encoded text.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementBase64String(XmlEncodedText localName, ReadOnlySpan<byte> bytes)
        {
            WriteStartElement(localName);
            WriteBase64StringValue(bytes);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="bool"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value"><see langword="true"/> to write <c>true</c> as the content of the element; <see langword="false"/> to write <c>false</c>.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementBoolean(string localName, bool value)
        {
            WriteStartElement(localName);
            WriteBooleanValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="bool"/>
        /// value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value"><see langword="true"/> to write <c>true</c> as the content of the element; <see langword="false"/> to write <c>false</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementBoolean(ReadOnlySpan<char> localName, bool value)
        {
            WriteStartElement(localName);
            WriteBooleanValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="bool"/>
        /// value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value"><see langword="true"/> to write <c>true</c> as the content of the element; <see langword="false"/> to write <c>false</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementBoolean(ReadOnlySpan<byte> utf8LocalName, bool value)
        {
            WriteStartElement(utf8LocalName);
            WriteBooleanValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="bool"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value"><see langword="true"/> to write <c>true</c> as the content of the element; <see langword="false"/> to write <c>false</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementBoolean(XmlEncodedText localName, bool value)
        {
            WriteStartElement(localName);
            WriteBooleanValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and an <see cref="int"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(string localName, int value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteElementNumber(localName.AsSpan(), value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="long"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(string localName, long value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteElementNumber(localName.AsSpan(), value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="double"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteElementNumber(string localName, double value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteElementNumber(localName.AsSpan(), value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="float"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteElementNumber(string localName, float value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteElementNumber(localName.AsSpan(), value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="decimal"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(string localName, decimal value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteElementNumber(localName.AsSpan(), value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="uint"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteElementNumber(string localName, uint value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteElementNumber(localName.AsSpan(), value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="ulong"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteElementNumber(string localName, ulong value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteElementNumber(localName.AsSpan(), value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and an <see cref="int"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(ReadOnlySpan<char> localName, int value)
        {
            WriteElementFormatted(localName, value, 11);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="long"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(ReadOnlySpan<char> localName, long value)
        {
            WriteElementFormatted(localName, value, 20);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="double"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteElementNumber(ReadOnlySpan<char> localName, double value)
        {
            if (double.IsFinite(value))
            {
                WriteElementFormatted(localName, value, 32);
                return;
            }

            WriteStartElement(localName);
            WriteNumberValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="float"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteElementNumber(ReadOnlySpan<char> localName, float value)
        {
            if (float.IsFinite(value))
            {
                WriteElementFormatted(localName, value, 24);
                return;
            }

            WriteStartElement(localName);
            WriteNumberValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="decimal"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(ReadOnlySpan<char> localName, decimal value)
        {
            WriteElementFormatted(localName, value, 32);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="uint"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteElementNumber(ReadOnlySpan<char> localName, uint value)
        {
            WriteElementFormatted(localName, value, 10);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="ulong"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteElementNumber(ReadOnlySpan<char> localName, ulong value)
        {
            WriteElementFormatted(localName, value, 20);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and an <see cref="int"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(ReadOnlySpan<byte> utf8LocalName, int value)
        {
            WriteElementFormatted(utf8LocalName, value, 11);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="long"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(ReadOnlySpan<byte> utf8LocalName, long value)
        {
            WriteElementFormatted(utf8LocalName, value, 20);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="double"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteElementNumber(ReadOnlySpan<byte> utf8LocalName, double value)
        {
            if (double.IsFinite(value))
            {
                WriteElementFormatted(utf8LocalName, value, 32);
                return;
            }

            WriteStartElement(utf8LocalName);
            WriteNumberValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="float"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteElementNumber(ReadOnlySpan<byte> utf8LocalName, float value)
        {
            if (float.IsFinite(value))
            {
                WriteElementFormatted(utf8LocalName, value, 24);
                return;
            }

            WriteStartElement(utf8LocalName);
            WriteNumberValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="decimal"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(ReadOnlySpan<byte> utf8LocalName, decimal value)
        {
            WriteElementFormatted(utf8LocalName, value, 32);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="uint"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteElementNumber(ReadOnlySpan<byte> utf8LocalName, uint value)
        {
            WriteElementFormatted(utf8LocalName, value, 10);
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="ulong"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteElementNumber(ReadOnlySpan<byte> utf8LocalName, ulong value)
        {
            WriteElementFormatted(utf8LocalName, value, 20);
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and an <see cref="int"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(XmlEncodedText localName, int value)
        {
            WriteElementNumber(localName.EncodedUtf8Bytes, value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="long"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(XmlEncodedText localName, long value)
        {
            WriteElementNumber(localName.EncodedUtf8Bytes, value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="double"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteElementNumber(XmlEncodedText localName, double value)
        {
            WriteElementNumber(localName.EncodedUtf8Bytes, value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="float"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteElementNumber(XmlEncodedText localName, float value)
        {
            WriteElementNumber(localName.EncodedUtf8Bytes, value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="decimal"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementNumber(XmlEncodedText localName, decimal value)
        {
            WriteElementNumber(localName.EncodedUtf8Bytes, value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="uint"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteElementNumber(XmlEncodedText localName, uint value)
        {
            WriteElementNumber(localName.EncodedUtf8Bytes, value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="ulong"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The number to write as the content of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteElementNumber(XmlEncodedText localName, ulong value)
        {
            WriteElementNumber(localName.EncodedUtf8Bytes, value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a string value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed, or <see langword="null"/> to write an empty element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(string localName, string? value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            if (value is null || !TryWriteElementText(localName, value))
            {
                WriteCompleteElement(localName, value, valueIsNull: value is null);
            }
        }

        /// <summary>
        /// Writes an element with the local name and the namespace URI specified as strings and a string value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element. An empty string means no namespace. <see langword="null"/> leaves the namespace unstated, so the element is written as named and inherits the default namespace in scope. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed, or <see langword="null"/> to write an empty element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string)"/>.
        /// </remarks>
        public void WriteElementString(string localName, string? namespaceUri, string? value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            if (namespaceUri is null || (namespaceUri.Length == 0 && LookupUri([]) is not { Length: > 0 }))
            {
                // No namespace was given, or none was asked for and no default namespace is in scope to leave.
                WriteCompleteElement(localName, value, valueIsNull: value is null);
                return;
            }

            WriteStartElement(localName, namespaceUri);
            if (value is not null)
            {
                WriteStringValue(value);
            }

            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="DateTime"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The value to write as an XML Schema <c>dateTime</c>.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The value is formatted as it is by <see cref="WriteStringValue(DateTime)"/>.
        /// </remarks>
        public void WriteElementString(string localName, DateTime value)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="DateTimeOffset"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The value to write as an XML Schema <c>dateTime</c> with its offset.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(string localName, DateTimeOffset value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and a <see cref="Guid"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The value to write in the form <c>xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx</c>.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(string localName, Guid value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name and the text content specified as read-only spans of characters.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<char> localName, ReadOnlySpan<char> value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name and the text content specified as read-only spans of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="utf8Value">The UTF-8 encoded text to write as the content of the element, escaped as needed.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="utf8Value"/> is not valid UTF-8, or contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<byte> utf8LocalName, ReadOnlySpan<byte> utf8Value)
        {
            WriteCompleteElementUtf8(utf8LocalName, [], LookupUri([]), utf8Value);
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and text specified as a read-only span of characters as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(string localName, ReadOnlySpan<char> value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a string and text specified as a read-only span of UTF-8 bytes as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="utf8Value">The UTF-8 encoded text to write as the content of the element, escaped as needed.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="utf8Value"/> is not valid UTF-8, or contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(string localName, ReadOnlySpan<byte> utf8Value)
        {
            WriteStartElement(localName);
            WriteStringValue(utf8Value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a string value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed, or <see langword="null"/> to write an empty element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<char> localName, string? value)
        {
            WriteStartElement(localName);
            if (value is not null)
            {
                WriteStringValue(value);
            }

            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and text specified as a read-only span of UTF-8 bytes as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="utf8Value">The UTF-8 encoded text to write as the content of the element, escaped as needed.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="utf8Value"/> is not valid UTF-8, or contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<char> localName, ReadOnlySpan<byte> utf8Value)
        {
            WriteStartElement(localName);
            WriteStringValue(utf8Value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="DateTime"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The value to write as an XML Schema <c>dateTime</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The value is formatted as it is by <see cref="WriteStringValue(DateTime)"/>.
        /// </remarks>
        public void WriteElementString(ReadOnlySpan<char> localName, DateTime value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="DateTimeOffset"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The value to write as an XML Schema <c>dateTime</c> with its offset.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<char> localName, DateTimeOffset value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of characters and a <see cref="Guid"/> value as its content.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="value">The value to write in the form <c>xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<char> localName, Guid value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a string value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed, or <see langword="null"/> to write an empty element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<byte> utf8LocalName, string? value)
        {
            WriteStartElement(utf8LocalName);
            if (value is not null)
            {
                WriteStringValue(value);
            }

            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and text specified as a read-only span of characters as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<byte> utf8LocalName, ReadOnlySpan<char> value)
        {
            WriteStartElement(utf8LocalName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="DateTime"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The value to write as an XML Schema <c>dateTime</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The value is formatted as it is by <see cref="WriteStringValue(DateTime)"/>.
        /// </remarks>
        public void WriteElementString(ReadOnlySpan<byte> utf8LocalName, DateTime value)
        {
            WriteStartElement(utf8LocalName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="DateTimeOffset"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The value to write as an XML Schema <c>dateTime</c> with its offset.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<byte> utf8LocalName, DateTimeOffset value)
        {
            WriteStartElement(utf8LocalName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a read-only span of UTF-8 bytes and a <see cref="Guid"/> value as its content.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The value to write in the form <c>xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(ReadOnlySpan<byte> utf8LocalName, Guid value)
        {
            WriteStartElement(utf8LocalName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a string value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed, or <see langword="null"/> to write an empty element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(XmlEncodedText localName, string? value)
        {
            if (value is null || !TryWriteElementText(localName.EncodedUtf8Bytes, value))
            {
                WriteCompleteElement(localName, value);
            }
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and text specified as a read-only span of characters as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The text to write as the content of the element, escaped as needed.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(XmlEncodedText localName, ReadOnlySpan<char> value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and text specified as a read-only span of UTF-8 bytes as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="utf8Value">The UTF-8 encoded text to write as the content of the element, escaped as needed.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="utf8Value"/> is not valid UTF-8, or contains a character that XML does not allow.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(XmlEncodedText localName, ReadOnlySpan<byte> utf8Value)
        {
            WriteStartElement(localName);
            WriteStringValue(utf8Value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="DateTime"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The value to write as an XML Schema <c>dateTime</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The value is formatted as it is by <see cref="WriteStringValue(DateTime)"/>.
        /// </remarks>
        public void WriteElementString(XmlEncodedText localName, DateTime value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="DateTimeOffset"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The value to write as an XML Schema <c>dateTime</c> with its offset.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(XmlEncodedText localName, DateTimeOffset value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/> and a <see cref="Guid"/> value as its content.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <param name="value">The value to write in the form <c>xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx</c>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteElementString(XmlEncodedText localName, Guid value)
        {
            WriteStartElement(localName);
            WriteStringValue(value);
            WriteEndElement();
        }

        /// <summary>
        /// Writes an empty element (<c>&lt;localName/&gt;</c>) with the local name specified as a string.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteEmptyElement(string localName)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteStartElementLiteral(localName, prefix: null, namespaceUri: null, empty: true);
        }

        /// <summary>
        /// Writes an empty element with the local name and the namespace URI specified as strings.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element. An empty string means no namespace. <see langword="null"/> leaves the namespace unstated, so the element is written as named and inherits the default namespace in scope. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string)"/>.
        /// </remarks>
        public void WriteEmptyElement(string localName, string? namespaceUri)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteEmptyElementChars(localName, default, namespaceUri.AsSpan(), explicitNamespace: namespaceUri is not null);
        }

        /// <summary>
        /// Writes an empty element with the prefix, the local name, and the namespace URI specified as strings.
        /// </summary>
        /// <param name="prefix">The prefix of the element, or <see langword="null"/> or an empty string for none.</param>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element. An empty string means no namespace. <see langword="null"/> leaves the namespace unstated, so the element is written as named and inherits the default namespace in scope. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> or <paramref name="prefix"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="prefix"/> is <c>xmlns</c>, or is a prefix other than <c>xml</c> and <paramref name="namespaceUri"/> is <see langword="null"/> or empty.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string, string)"/>.
        /// </remarks>
        public void WriteEmptyElement(string? prefix, string localName, string? namespaceUri)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteEmptyElementChars(localName, prefix.AsSpan(), namespaceUri.AsSpan(), explicitNamespace: namespaceUri is not null);
        }

        /// <summary>
        /// Writes an empty element (<c>&lt;localName/&gt;</c>) with the local name specified as a read-only span of characters.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteEmptyElement(ReadOnlySpan<char> localName)
        {
            WriteEmptyElementChars(localName, default, default, explicitNamespace: false);
        }

        /// <summary>
        /// Writes an empty element with the local name and the namespace URI specified as read-only spans of characters.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element. An empty span means no namespace. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string)"/>.
        /// </remarks>
        public void WriteEmptyElement(ReadOnlySpan<char> localName, ReadOnlySpan<char> namespaceUri)
        {
            WriteEmptyElementChars(localName, default, namespaceUri, explicitNamespace: true);
        }

        /// <summary>
        /// Writes an empty element with the local name specified as a read-only span of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteEmptyElement(ReadOnlySpan<byte> utf8LocalName)
        {
            WriteStartElementUtf8(utf8LocalName, [], [], empty: true);
        }

        /// <summary>
        /// Writes an empty element with the local name and the namespace URI specified as read-only spans of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="utf8NamespaceUri">The UTF-8 encoded namespace URI of the element. An empty span means no namespace. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string)"/>.
        /// </remarks>
        public void WriteEmptyElement(ReadOnlySpan<byte> utf8LocalName, ReadOnlySpan<byte> utf8NamespaceUri)
        {
            WriteStartElementUtf8(utf8LocalName, [], utf8NamespaceUri, empty: true, explicitNamespace: true);
        }

        /// <summary>
        /// Writes an empty element with the prefix, the local name, and the namespace URI specified as read-only
        /// spans of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8Prefix">The UTF-8 encoded prefix of the element, or an empty span for none.</param>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="utf8NamespaceUri">The UTF-8 encoded namespace URI of the element. An empty span means no namespace. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> or <paramref name="utf8Prefix"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="utf8Prefix"/> is <c>xmlns</c>, or is a prefix other than <c>xml</c> and <paramref name="utf8NamespaceUri"/> is empty.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string, string)"/>.
        /// </remarks>
        public void WriteEmptyElement(ReadOnlySpan<byte> utf8Prefix, ReadOnlySpan<byte> utf8LocalName, ReadOnlySpan<byte> utf8NamespaceUri)
        {
            WriteStartElementUtf8(utf8LocalName, utf8Prefix, utf8NamespaceUri, empty: true, explicitNamespace: true);
        }

        /// <summary>
        /// Writes an empty element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/>.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteEmptyElement(XmlEncodedText localName)
        {
            WriteStartElementUtf8(localName.EncodedUtf8Bytes, [], [], empty: true);
        }

        /// <summary>
        /// Writes the end of the current attribute.
        /// </summary>
        /// <exception cref="XmlException">
        /// No attribute is open.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteEndAttribute()
        {
            ThrowIfDisposed();
            if (!_inAttribute)
            {
                throw XmlException.Create("No attribute to end.");
            }

            if (_declarationPrefix is not null)
            {
                EndDeclarationAttribute();
                return;
            }

            WriteRaw("\""u8);
            _inAttribute = false;
        }

        /// <summary>
        /// Writes the end of the current element.
        /// </summary>
        /// <exception cref="XmlException">
        /// No element is open.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// An element that has no content is closed as an empty element (<c>/&gt;</c>). Any other element gets an
        /// end tag (<c>&lt;/name&gt;</c>). An attribute that is still open is ended first.
        /// </remarks>
        public void WriteEndElement()
        {
            ThrowIfDisposed();
            if (_inAttribute)
            {
                WriteEndAttribute();
            }

            if (_depth == 0)
            {
                throw XmlException.Create("No element to end.");
            }

            ref var frame = ref CurrentFrame();
            var empty = _tagOpen && !_hasContent;
            if (empty && _options.EmptyElementStyle is not XmlEmptyElementStyle.StartAndEndTag)
            {
                WriteSelfClose();
            }
            else
            {
                CloseStartTag();
                if (!empty && _options.Indented && !_hasText)
                {
                    WriteIndent(_depth - 1);
                }

                WriteTagClose(frame);
            }

            PopFrame(frame);
        }

        /// <summary>
        /// Writes the end of the current element as a full end tag (<c>&lt;/name&gt;</c>), even when the element has no content.
        /// </summary>
        /// <exception cref="XmlException">
        /// No element is open.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// An attribute that is still open is ended first.
        /// </remarks>
        public void WriteFullEndElement()
        {
            ThrowIfDisposed();
            if (_inAttribute)
            {
                WriteEndAttribute();
            }

            if (_depth == 0)
            {
                throw XmlException.Create("No element to end.");
            }

            CloseStartTag();
            ref var frame = ref CurrentFrame();
            if (_options.Indented && _hasContent && !_hasText)
            {
                WriteIndent(_depth - 1);
            }

            WriteTagClose(frame);
            PopFrame(frame);
        }

        /// <summary>
        /// Writes a namespace declaration (<c>xmlns:prefix="namespaceUri"</c>) on the start tag of the current
        /// element, with the prefix and the namespace URI specified as strings.
        /// </summary>
        /// <param name="prefix">The prefix to declare, or an empty string to declare the default namespace.</param>
        /// <param name="namespaceUri">The namespace URI to bind to <paramref name="prefix"/>. An empty string removes the binding, which XML 1.0 allows only for the default namespace.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="prefix"/> or <paramref name="namespaceUri"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or an attribute is still open.
        /// -or-
        /// <paramref name="prefix"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The declaration is not allowed by Namespaces in XML: it binds the <c>xml</c> prefix to another namespace, declares the <c>xmlns</c> prefix, binds the <c>xml</c> or <c>xmlns</c> namespace to another prefix or as the default namespace, or removes the binding of a prefix in an XML 1.0 document.
        /// -or-
        /// The element already declares <paramref name="prefix"/>, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// The element's name or one of its attributes already uses <paramref name="prefix"/>, bound by an ancestor to another namespace.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The binding is in scope for the element and its descendants. A declaration counts as an attribute
        /// toward <see cref="XmlWriterOptions.MaxAttributeCount"/>. An attribute named <c>xmlns</c> or <c>xmlns:prefix</c>, or
        /// in the <c>xmlns</c> namespace, is the same declaration, checked the same way. A declaration applies to the whole
        /// start tag, so it cannot change the namespace of a name the tag has already written with a binding it
        /// inherited. An element written with no namespace stated takes the default namespace declared on its own tag.
        /// </remarks>
        public void WriteNamespaceDeclaration(string prefix, string namespaceUri)
        {
            ArgumentNullException.ThrowIfNull(prefix);
            ArgumentNullException.ThrowIfNull(namespaceUri);
            WriteNamespaceDeclaration(
                EncodeUtf8(prefix, stackalloc byte[64], out _),
                EncodeUtf8(namespaceUri, stackalloc byte[256], out _));
        }

        /// <summary>
        /// Writes a namespace declaration (<c>xmlns:prefix="namespaceUri"</c>) on the start tag of the current
        /// element, with the prefix and the namespace URI specified as read-only spans of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8Prefix">The UTF-8 encoded prefix to declare, or an empty span to declare the default namespace.</param>
        /// <param name="utf8NamespaceUri">The UTF-8 encoded namespace URI to bind to <paramref name="utf8Prefix"/>. An empty span removes the binding, which XML 1.0 allows only for the default namespace.</param>
        /// <exception cref="XmlException">
        /// No start tag is open, or an attribute is still open.
        /// -or-
        /// <paramref name="utf8Prefix"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The declaration is not allowed by Namespaces in XML: it binds the <c>xml</c> prefix to another namespace, declares the <c>xmlns</c> prefix, binds the <c>xml</c> or <c>xmlns</c> namespace to another prefix or as the default namespace, or removes the binding of a prefix in an XML 1.0 document.
        /// -or-
        /// The element already declares <paramref name="utf8Prefix"/>, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// -or-
        /// The element's name or one of its attributes already uses <paramref name="utf8Prefix"/>, bound by an ancestor to another namespace.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The binding is in scope for the element and its descendants. A declaration counts as an attribute
        /// toward <see cref="XmlWriterOptions.MaxAttributeCount"/>. An attribute named <c>xmlns</c> or <c>xmlns:prefix</c>, or
        /// in the <c>xmlns</c> namespace, is the same declaration, checked the same way. A declaration applies to the whole
        /// start tag, so it cannot change the namespace of a name the tag has already written with a binding it
        /// inherited. An element written with no namespace stated takes the default namespace declared on its own tag.
        /// </remarks>
        public void WriteNamespaceDeclaration(ReadOnlySpan<byte> utf8Prefix, ReadOnlySpan<byte> utf8NamespaceUri)
        {
            RegisterNamespace(utf8Prefix, utf8NamespaceUri);
            WriteRegisteredNamespace(utf8Prefix, utf8NamespaceUri);
        }

        /// <summary>
        /// Writes an empty element that has the attribute <c>xsi:nil="true"</c>, with the local name specified as a string.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// If the XML Schema instance namespace (<see cref="XmlNamespaces.Xsi"/>) is not in scope, the writer
        /// declares it on the element with the prefix <c>xsi</c>.
        /// </remarks>
        public void WriteNilElement(string localName)
        {
            WriteStartElement(localName);
            WriteNilValue();
            WriteEndElement();
        }

        /// <summary>
        /// Writes an empty element that has the attribute <c>xsi:nil="true"</c>, with the local name and the
        /// namespace URI specified as strings.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element. An empty string means no namespace. <see langword="null"/> leaves the namespace unstated, so the element is written as named and inherits the default namespace in scope. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string)"/>. If the XML Schema
        /// instance namespace (<see cref="XmlNamespaces.Xsi"/>) is not in scope, the writer declares it on the
        /// element with the prefix <c>xsi</c>.
        /// </remarks>
        public void WriteNilElement(string localName, string? namespaceUri)
        {
            WriteStartElement(localName, namespaceUri);
            WriteNilValue();
            WriteEndElement();
        }

        /// <summary>
        /// Writes an empty element that has the attribute <c>xsi:nil="true"</c>, with the local name specified as a
        /// read-only span of characters.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// If the XML Schema instance namespace (<see cref="XmlNamespaces.Xsi"/>) is not in scope, the writer
        /// declares it on the element with the prefix <c>xsi</c>.
        /// </remarks>
        public void WriteNilElement(ReadOnlySpan<char> localName)
        {
            WriteStartElement(localName);
            WriteNilValue();
            WriteEndElement();
        }

        /// <summary>
        /// Writes an empty element that has the attribute <c>xsi:nil="true"</c>, with the local name specified as a
        /// read-only span of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// If the XML Schema instance namespace (<see cref="XmlNamespaces.Xsi"/>) is not in scope, the writer
        /// declares it on the element with the prefix <c>xsi</c>.
        /// </remarks>
        public void WriteNilElement(ReadOnlySpan<byte> utf8LocalName)
        {
            WriteStartElement(utf8LocalName);
            WriteNilValue();
            WriteEndElement();
        }

        /// <summary>
        /// Writes an empty element that has the attribute <c>xsi:nil="true"</c>, with the local name specified as a
        /// pre-encoded <see cref="XmlEncodedText"/>.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// If the XML Schema instance namespace (<see cref="XmlNamespaces.Xsi"/>) is not in scope, the writer
        /// declares it on the element with the prefix <c>xsi</c>.
        /// </remarks>
        public void WriteNilElement(XmlEncodedText localName)
        {
            WriteStartElement(localName);
            WriteNilValue();
            WriteEndElement();
        }

        /// <summary>
        /// Writes the attribute <c>xsi:nil="true"</c> on the start tag of the current element.
        /// </summary>
        /// <exception cref="XmlException">
        /// No start tag is open, or an attribute is open.
        /// -or-
        /// The element already has an <c>xsi:nil</c> attribute, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// If the XML Schema instance namespace (<see cref="XmlNamespaces.Xsi"/>) is not in scope, the writer first
        /// declares it on the element with the prefix <c>xsi</c>.
        /// </remarks>
        public void WriteNilValue()
        {
            RequireOpenTag();
            EnsureXsi();
            MarkBindingUsed(FindBinding("xsi"u8));
            TrackAttribute("nil"u8, XmlWriterName.From(XsiNamespace, XmlUtf8.Xsi.Length));
            WriteAttributeSeparator();
            WriteRaw("xsi:nil=\"true\""u8);
        }

        /// <summary>
        /// Writes an <see cref="int"/> value to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The number to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteNumberValue(int value)
        {
            WriteNumberUtf8(value, 16);
        }

        /// <summary>
        /// Writes a <see cref="long"/> value to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The number to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteNumberValue(long value)
        {
            WriteNumberUtf8(value, 24);
        }

        /// <summary>
        /// Writes a <see cref="double"/> value to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The number to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteNumberValue(double value)
        {
            if (double.IsNaN(value))
            {
                WriteStringValue("NaN"u8);
                return;
            }

            if (double.IsPositiveInfinity(value))
            {
                WriteStringValue("INF"u8);
                return;
            }

            if (double.IsNegativeInfinity(value))
            {
                WriteStringValue("-INF"u8);
                return;
            }

            WriteNumberUtf8(value, 32);
        }

        /// <summary>
        /// Writes a <see cref="float"/> value to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The number to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Not-a-number is written as <c>NaN</c>, positive infinity as <c>INF</c>, and negative infinity as <c>-INF</c>.
        /// </remarks>
        public void WriteNumberValue(float value)
        {
            if (float.IsNaN(value))
            {
                WriteStringValue("NaN"u8);
                return;
            }

            if (float.IsPositiveInfinity(value))
            {
                WriteStringValue("INF"u8);
                return;
            }

            if (float.IsNegativeInfinity(value))
            {
                WriteStringValue("-INF"u8);
                return;
            }

            WriteNumberUtf8(value, 24);
        }

        /// <summary>
        /// Writes a <see cref="decimal"/> value to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The number to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteNumberValue(decimal value)
        {
            WriteNumberUtf8(value, 32);
        }

        /// <summary>
        /// Writes a <see cref="uint"/> value to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The number to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteNumberValue(uint value)
        {
            WriteNumberUtf8(value, 16);
        }

        /// <summary>
        /// Writes a <see cref="ulong"/> value to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The number to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        [CLSCompliant(false)]
        public void WriteNumberValue(ulong value)
        {
            WriteNumberUtf8(value, 24);
        }

        /// <summary>
        /// Writes a processing instruction (<c>&lt;?target data?&gt;</c>) with the target and the data specified as strings.
        /// </summary>
        /// <param name="target">The target of the processing instruction.</param>
        /// <param name="data">The data of the processing instruction, or <see langword="null"/> or an empty string for none. It is written as it is, without escaping.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="target"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// An attribute is open.
        /// -or-
        /// <paramref name="target"/> is not a valid XML name without a colon, is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>, or is <c>xml</c> in any letter case.
        /// -or-
        /// <paramref name="data"/> contains <c>?&gt;</c>.
        /// -or-
        /// <paramref name="data"/> contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// A processing instruction can be written inside an element, and before or after the root element.
        /// </remarks>
        public void WriteProcessingInstruction(string target, string? data)
        {
            ArgumentNullException.ThrowIfNull(target);
            WriteProcessingInstructionUtf8(
                EncodeUtf8(target, stackalloc byte[64], out _),
                EncodeUtf8(data, stackalloc byte[256], out _));
        }

        /// <summary>
        /// Writes the input as XML content, with the input specified as a read-only span of UTF-8 bytes. The
        /// input is copied to the output without escaping.
        /// </summary>
        /// <param name="utf8Xml">The UTF-8 encoded XML text to write.</param>
        /// <param name="skipInputValidation"><see langword="true"/> to copy the input without checking it; <see langword="false"/> to check first that the input is well formed in the place where it is written. The default is <see langword="false"/>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="skipInputValidation"/> is <see langword="false"/> and the input is not well formed in the place where it is written.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Unless <paramref name="skipInputValidation"/> is <see langword="true"/> or
        /// <see cref="XmlWriterOptions.SkipValidation"/> is set, the writer reads the input before it copies it and
        /// throws if the document would not be well formed: inside an element the input must be element content
        /// that uses only prefixes in scope, in an attribute it must be an attribute value with no quotation
        /// mark, and at the document level it must be comments, processing instructions, white space, and at
        /// most the one root element. Inside an element, the input counts as text of that element, so the
        /// element's end tag is not indented. At the document level, the writer does not write the XML
        /// declaration before the input.
        /// </remarks>
        public void WriteRawValue(ReadOnlySpan<byte> utf8Xml, bool skipInputValidation = false)
        {
            ThrowIfDisposed();
            if (!skipInputValidation && !_options.SkipValidation)
            {
                ValidateRawValue(utf8Xml);
            }

            if (_depth > 0 && !_inAttribute)
            {
                CloseStartTag();
                MarkText();
            }

            WriteRaw(utf8Xml);
        }

        /// <summary>
        /// Writes the input as XML content, with the input specified as a read-only span of characters. The
        /// input is copied to the output without escaping.
        /// </summary>
        /// <param name="xml">The XML text to write.</param>
        /// <param name="skipInputValidation"><see langword="true"/> to copy the input without checking it; <see langword="false"/> to check first that the input is well formed in the place where it is written. The default is <see langword="false"/>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="skipInputValidation"/> is <see langword="false"/> and the input is not well formed in the place where it is written.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Unless <paramref name="skipInputValidation"/> is <see langword="true"/> or
        /// <see cref="XmlWriterOptions.SkipValidation"/> is set, the writer reads the input before it copies it and
        /// throws if the document would not be well formed: inside an element the input must be element content
        /// that uses only prefixes in scope, in an attribute it must be an attribute value with no quotation
        /// mark, and at the document level it must be comments, processing instructions, white space, and at
        /// most the one root element. Inside an element, the input counts as text of that element, so the
        /// element's end tag is not indented. At the document level, the writer does not write the XML
        /// declaration before the input.
        /// </remarks>
        public void WriteRawValue(ReadOnlySpan<char> xml, bool skipInputValidation = false)
        {
            WriteRawValue(EncodeUtf8(xml, stackalloc byte[256], out _), skipInputValidation);
        }

        /// <summary>
        /// Writes the input as XML content, with the input specified as a string. The input is copied to the
        /// output without escaping.
        /// </summary>
        /// <param name="xml">The XML text to write.</param>
        /// <param name="skipInputValidation"><see langword="true"/> to copy the input without checking it; <see langword="false"/> to check first that the input is well formed in the place where it is written. The default is <see langword="false"/>.</param>
        /// <exception cref="XmlException">
        /// <paramref name="skipInputValidation"/> is <see langword="false"/> and the input is not well formed in the place where it is written.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="xml"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Unless <paramref name="skipInputValidation"/> is <see langword="true"/> or
        /// <see cref="XmlWriterOptions.SkipValidation"/> is set, the writer reads the input before it copies it and
        /// throws if the document would not be well formed: inside an element the input must be element content
        /// that uses only prefixes in scope, in an attribute it must be an attribute value with no quotation
        /// mark, and at the document level it must be comments, processing instructions, white space, and at
        /// most the one root element. Inside an element, the input counts as text of that element, so the
        /// element's end tag is not indented. At the document level, the writer does not write the XML
        /// declaration before the input.
        /// </remarks>
        public void WriteRawValue(string xml, bool skipInputValidation = false)
        {
            ArgumentNullException.ThrowIfNull(xml);
            WriteRawValue(xml.AsSpan(), skipInputValidation);
        }

        /// <summary>
        /// Writes the beginning of an attribute with the name specified as a string.
        /// </summary>
        /// <param name="name">The name of the attribute, without a prefix.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="name"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="name"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// </exception>
        /// <remarks>
        /// Write the value with one or more calls to the value methods, such as <see cref="WriteStringValue(string)"/>,
        /// and then call <see cref="WriteEndAttribute"/>. The name <c>xmlns</c> declares the default namespace, which is
        /// checked and put in scope as <see cref="WriteDefaultNamespace(string)"/> does it, when the attribute ends.
        /// </remarks>
        public void WriteStartAttribute(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            WriteStartAttributeLiteral(name);
        }

        /// <summary>
        /// Writes the beginning of an attribute with the name specified as a read-only span of characters.
        /// </summary>
        /// <param name="name">The name of the attribute, without a prefix.</param>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="name"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The element already has an attribute with the same name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// Write the value with one or more calls to the value methods, such as <see cref="WriteStringValue(string)"/>,
        /// and then call <see cref="WriteEndAttribute"/>. The name <c>xmlns</c> declares the default namespace, which is
        /// checked and put in scope as <see cref="WriteDefaultNamespace(string)"/> does it, when the attribute ends.
        /// </remarks>
        public void WriteStartAttribute(ReadOnlySpan<char> name)
        {
            WriteStartAttributeChars(name, default, default);
        }

        /// <summary>
        /// Writes the beginning of an attribute with the prefix, the local name, and the namespace URI specified as strings.
        /// </summary>
        /// <param name="prefix">The prefix of the attribute, or <see langword="null"/> or an empty string for none.</param>
        /// <param name="localName">The local name of the attribute.</param>
        /// <param name="namespaceUri">The namespace URI of the attribute, or <see langword="null"/> or an empty string for none.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// No start tag is open, or another attribute is still open.
        /// -or-
        /// <paramref name="localName"/> or <paramref name="prefix"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="prefix"/> is a prefix other than <c>xml</c> and <c>xmlns</c>, and <paramref name="namespaceUri"/> is <see langword="null"/> or empty.
        /// -or-
        /// The element already has an attribute with the same local name and namespace URI, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// With a prefix, the writer declares <paramref name="prefix"/> on the element unless it is already bound to
        /// <paramref name="namespaceUri"/>. With a namespace URI and no prefix, the writer uses a prefix that is
        /// already bound to <paramref name="namespaceUri"/>, or declares a generated prefix (<c>ns1</c>, <c>ns2</c>,
        /// and so on) on the element. Write the value with one or more calls to the value methods, such as
        /// <see cref="WriteStringValue(string)"/>, and then call <see cref="WriteEndAttribute"/>.
        /// An attribute named <c>xmlns</c> or <c>xmlns:prefix</c>, or with no prefix in the <c>xmlns</c> namespace, is a
        /// namespace declaration. It is checked and put in scope as <see cref="WriteNamespaceDeclaration(string, string)"/>
        /// does it, when <see cref="WriteEndAttribute"/> ends it.
        /// </remarks>
        public void WriteStartAttribute(string? prefix, string localName, string? namespaceUri)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteStartAttributeString(localName, prefix, namespaceUri);
        }

        /// <summary>
        /// Writes the start tag of an element with the local name specified as a string.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The start tag stays open for attributes and namespace declarations until content or an end tag is written.
        /// </remarks>
        public void WriteStartElement(string localName)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteStartElementLiteral(localName, prefix: null, namespaceUri: null, empty: false);
        }

        /// <summary>
        /// Writes the start tag of an element with the local name and the namespace URI specified as strings.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element. An empty string means no namespace. <see langword="null"/> leaves the namespace unstated, so the element is written as named and inherits the default namespace in scope. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// If <paramref name="namespaceUri"/> is the default namespace in scope, the element is written without a
        /// prefix. If it is bound to a prefix that is in scope, the element is written with that prefix. Otherwise,
        /// the writer declares it as the default namespace on the element. For an empty string, that declaration
        /// is <c>xmlns=""</c>, and it is written only when a default namespace is in scope.
        /// </remarks>
        public void WriteStartElement(string localName, string? namespaceUri)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteStartElementLiteral(localName, prefix: null, namespaceUri, empty: false);
        }

        /// <summary>
        /// Writes the start tag of an element with the prefix, the local name, and the namespace URI specified as strings.
        /// </summary>
        /// <param name="prefix">The prefix of the element, or <see langword="null"/> or an empty string for none.</param>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element. An empty string means no namespace. <see langword="null"/> leaves the namespace unstated, so the element is written as named and inherits the default namespace in scope. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="localName"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> or <paramref name="prefix"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="prefix"/> is <c>xmlns</c>, or is a prefix other than <c>xml</c> and <paramref name="namespaceUri"/> is <see langword="null"/> or empty.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The element is written with <paramref name="prefix"/>. Unless <paramref name="prefix"/> is already bound
        /// to <paramref name="namespaceUri"/>, the writer declares it on the element, even when the namespace has
        /// another prefix in scope. Without a prefix, this overload behaves as
        /// <see cref="WriteStartElement(string, string)"/> does.
        /// </remarks>
        public void WriteStartElement(string? prefix, string localName, string? namespaceUri)
        {
            ArgumentNullException.ThrowIfNull(localName);
            WriteStartElementLiteral(localName, prefix, namespaceUri, empty: false);
        }

        /// <summary>
        /// Writes the start tag of an element with the local name specified as a read-only span of characters.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteStartElement(ReadOnlySpan<char> localName)
        {
            WriteStartElementChars(localName, default, default, empty: false, explicitNamespace: false);
        }

        /// <summary>
        /// Writes the start tag of an element with the local name specified as a read-only span of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteStartElement(ReadOnlySpan<byte> utf8LocalName)
        {
            if (TryStoreShortName(utf8LocalName))
            {
                BeginStartElement();
                WriteTagOpen([], utf8LocalName);
                PushStoredFrame(utf8LocalName.Length, empty: false);
                return;
            }

            WriteStartElementUtf8(utf8LocalName, [], []);
        }

        /// <summary>
        /// Writes the start tag of an element with the local name specified as a pre-encoded <see cref="XmlEncodedText"/>.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name of the element.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteStartElement(XmlEncodedText localName)
        {
            WriteStartElement(localName.EncodedUtf8Bytes);
        }

        /// <summary>
        /// Writes the start tag of an element with the local name and the namespace URI specified as read-only
        /// spans of characters.
        /// </summary>
        /// <param name="localName">The local name of the element.</param>
        /// <param name="namespaceUri">The namespace URI of the element. An empty span means no namespace. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="XmlException">
        /// <paramref name="localName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string)"/>.
        /// </remarks>
        public void WriteStartElement(ReadOnlySpan<char> localName, ReadOnlySpan<char> namespaceUri)
        {
            WriteStartElementChars(localName, default, namespaceUri, empty: false, explicitNamespace: true);
        }

        /// <summary>
        /// Writes the start tag of an element with the local name and the namespace URI specified as read-only
        /// spans of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="utf8NamespaceUri">The UTF-8 encoded namespace URI of the element. An empty span means no namespace. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string)"/>.
        /// </remarks>
        public void WriteStartElement(ReadOnlySpan<byte> utf8LocalName, ReadOnlySpan<byte> utf8NamespaceUri)
        {
            WriteStartElementUtf8(utf8LocalName, [], utf8NamespaceUri, empty: false, explicitNamespace: true);
        }

        /// <summary>
        /// Writes the start tag of an element with the prefix, the local name, and the namespace URI specified as
        /// read-only spans of UTF-8 bytes.
        /// </summary>
        /// <param name="utf8Prefix">The UTF-8 encoded prefix of the element, or an empty span for none.</param>
        /// <param name="utf8LocalName">The UTF-8 encoded local name of the element.</param>
        /// <param name="utf8NamespaceUri">The UTF-8 encoded namespace URI of the element. An empty span means no namespace. It cannot be the <c>xmlns</c> namespace, which no element is in.</param>
        /// <exception cref="XmlException">
        /// <paramref name="utf8LocalName"/> or <paramref name="utf8Prefix"/> is not a valid XML name without a colon, or is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>.
        /// -or-
        /// <paramref name="utf8Prefix"/> is <c>xmlns</c>, or is a prefix other than <c>xml</c> and <paramref name="utf8NamespaceUri"/> is empty.
        /// -or-
        /// The document already has a root element.
        /// -or-
        /// The element is nested deeper than <see cref="XmlWriterOptions.MaxDepth"/>.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The namespace is handled as it is by <see cref="WriteStartElement(string, string, string)"/>.
        /// </remarks>
        public void WriteStartElement(ReadOnlySpan<byte> utf8Prefix, ReadOnlySpan<byte> utf8LocalName, ReadOnlySpan<byte> utf8NamespaceUri)
        {
            WriteStartElementUtf8(utf8LocalName, utf8Prefix, utf8NamespaceUri, empty: false, explicitNamespace: true);
        }

        /// <summary>
        /// Writes text specified as a string to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The text to write, or <see langword="null"/> to write nothing.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// </exception>
        /// <remarks>
        /// The text is escaped as needed: <c>&amp;</c> and <c>&lt;</c> become entity references, and a character
        /// that would not survive a round trip (such as a carriage return, or a tab or line feed in an attribute
        /// value) becomes a character reference.
        /// </remarks>
        public void WriteStringValue(string? value)
        {
            if (value is null)
            {
                return;
            }

            WriteStringValue(value.AsSpan());
        }

        /// <summary>
        /// Writes text specified as a read-only span of characters to the content of the current element or to the
        /// value of the current attribute.
        /// </summary>
        /// <param name="value">The text to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// -or-
        /// <paramref name="value"/> contains a character that XML does not allow.
        /// </exception>
        /// <remarks>
        /// The text is escaped as it is by <see cref="WriteStringValue(string)"/>.
        /// </remarks>
        public void WriteStringValue(ReadOnlySpan<char> value)
        {
            ThrowIfDisposed();
            if ((_inAttribute ? value.IndexOfAnyExcept(XmlChars.PlainAttributeChars) : IndexOfEscapedText(value)) < 0
                && (_inAttribute || PendingBrackets() == 0))
            {
                if (_inAttribute)
                {
                    WriteCharsRaw(value);
                    return;
                }

                if (_depth == 0)
                {
                    throw XmlException.Create("Text is not allowed at the document level.");
                }

                CloseStartTag();
                MarkText();
                WriteCharsRaw(value);
                return;
            }

            if (!_inAttribute)
            {
                if (_depth == 0)
                {
                    throw XmlException.Create("Text is not allowed at the document level.");
                }

                CloseStartTag();
                MarkText();
            }

            WriteEscapedChars(value, _inAttribute);
        }

        /// <summary>
        /// Writes text specified as a read-only span of UTF-8 bytes to the content of the current element or to the
        /// value of the current attribute.
        /// </summary>
        /// <param name="utf8Value">The UTF-8 encoded text to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// -or-
        /// <paramref name="utf8Value"/> is not valid UTF-8, or contains a character that XML does not allow.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The text is escaped as it is by <see cref="WriteStringValue(string)"/>.
        /// </remarks>
        public void WriteStringValue(ReadOnlySpan<byte> utf8Value)
        {
            ThrowIfDisposed();
            if (_inAttribute)
            {
                WriteAttributeText(utf8Value);
                return;
            }

            if (_depth == 0)
            {
                throw XmlException.Create("Text is not allowed at the document level.");
            }

            CloseStartTag();
            MarkText();
            WriteElementText(utf8Value);
        }

        /// <summary>
        /// Writes a <see cref="DateTime"/> value as an XML Schema <c>dateTime</c> to the content of the current
        /// element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The value to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// A value whose <see cref="DateTime.Kind"/> is <see cref="DateTimeKind.Utc"/> ends with <c>Z</c>. A
        /// <see cref="DateTimeKind.Local"/> value ends with the offset of the local time zone. A
        /// <see cref="DateTimeKind.Unspecified"/> value has no time zone.
        /// </remarks>
        public void WriteStringValue(DateTime value)
        {
            // The count is read after the value is written: getting ready for a value can close a start tag.
            var written = XmlLexical.FormatDateTimeWithZone(value, BeginPlainValue(40));
            _buffered += written;
        }

        /// <summary>
        /// Writes a <see cref="DateTimeOffset"/> value as an XML Schema <c>dateTime</c> with its offset to the
        /// content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The value to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteStringValue(DateTimeOffset value)
        {
            var destination = BeginPlainValue(40);
            var written = XmlLexical.FormatDateTime(value.DateTime, destination);
            _buffered += written + XmlLexical.FormatOffset(value.Offset, destination[written..]);
        }

        /// <summary>
        /// Writes a <see cref="DateOnly"/> value as an XML Schema <c>date</c> to the content of the current element
        /// or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The value to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteStringValue(DateOnly value)
        {
            var written = XmlLexical.FormatDate(value.Year, value.Month, value.Day, BeginPlainValue(10));
            _buffered += written;
        }

        /// <summary>
        /// Writes a <see cref="TimeOnly"/> value as an XML Schema <c>time</c> to the content of the current element
        /// or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The value to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteStringValue(TimeOnly value)
        {
            var written = XmlLexical.FormatTime(value.Ticks, BeginPlainValue(16));
            _buffered += written;
        }

        /// <summary>
        /// Writes a <see cref="TimeSpan"/> value as an XML Schema <c>duration</c> to the content of the current
        /// element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The value to write.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteStringValue(TimeSpan value)
        {
            var written = XmlLexical.FormatDuration(value, BeginPlainValue(32));
            _buffered += written;
        }

        /// <summary>
        /// Writes a <see cref="Guid"/> value to the content of the current element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The value to write in the form <c>xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx</c>.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        public void WriteStringValue(Guid value)
        {
            WriteFormatted(value, "D");
        }

        /// <summary>
        /// Writes a segment of text specified as a read-only span of UTF-8 bytes to the content of the current
        /// element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The UTF-8 encoded segment of the text to write.</param>
        /// <param name="isFinalSegment"><see langword="true"/> to indicate that this is the final segment of the text; otherwise, <see langword="false"/>.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// -or-
        /// The text is not valid UTF-8, or contains a character that XML does not allow.
        /// -or-
        /// A value of another kind is being written in segments.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <example>
        /// <code>
        /// writer.WriteStartElement("note");
        /// writer.WriteStringValueSegment(firstBlock, isFinalSegment: false);
        /// writer.WriteStringValueSegment(lastBlock, isFinalSegment: true);
        /// writer.WriteEndElement();
        /// </code>
        /// </example>
        /// <remarks>
        /// The segments together are written as <see cref="WriteStringValue(ReadOnlySpan{byte})"/> writes the whole
        /// text. A segment can end in the middle of a multi-byte character: the writer keeps the bytes of the
        /// incomplete character and writes it when the next segment completes it. After a segment that is not
        /// final, the next call on the writer must be the next segment, apart from <see cref="Flush"/> and
        /// <see cref="FlushAsync(CancellationToken)"/>; any other call throws an <see cref="XmlException"/>.
        /// </remarks>
        public void WriteStringValueSegment(ReadOnlySpan<byte> value, bool isFinalSegment)
        {
            var carry = BeginSegment(XmlWriterSegment.Utf8Text, out var carryLength);
            if (carryLength > 0)
            {
                // The segment before ended inside a character. Its bytes and the first bytes of this segment
                // are that character, or are not UTF-8 at all, which the value writer reports.
                Span<byte> joined = stackalloc byte[4];
                for (var i = 0; i < carryLength; i++)
                {
                    joined[i] = (byte)(carry >> (8 * i));
                }

                var take = Math.Min(joined.Length - carryLength, value.Length);
                value[..take].CopyTo(joined[carryLength..]);
                joined = joined[..(carryLength + take)];
                var status = Rune.DecodeFromUtf8(joined, out _, out var consumed);
                if (status is OperationStatus.NeedMoreData && !isFinalSegment)
                {
                    EndSegment(XmlWriterSegment.Utf8Text, PackCarry(joined), joined.Length);
                    return;
                }

                if (status is not OperationStatus.Done)
                {
                    // The bytes are not the start of any character, or the text ended inside one. Writing
                    // the whole text in one call reports the same.
                    throw XmlException.Create("Invalid UTF-8 in XML value.");
                }

                WriteStringValue(joined[..consumed]);
                value = value[(consumed - carryLength)..];
            }

            var tail = isFinalSegment ? 0 : IncompleteUtf8Tail(value);
            WriteStringValue(value[..^tail]);
            if (isFinalSegment)
            {
                return;
            }

            EndSegment(XmlWriterSegment.Utf8Text, PackCarry(value[^tail..]), tail);
        }

        /// <summary>
        /// Writes a segment of text specified as a read-only span of characters to the content of the current
        /// element or to the value of the current attribute.
        /// </summary>
        /// <param name="value">The segment of the text to write.</param>
        /// <param name="isFinalSegment"><see langword="true"/> to indicate that this is the final segment of the text; otherwise, <see langword="false"/>.</param>
        /// <exception cref="XmlException">
        /// The writer is not inside an element or an attribute.
        /// -or-
        /// The text contains a character that XML does not allow.
        /// -or-
        /// A value of another kind is being written in segments.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The segments together are written as <see cref="WriteStringValue(ReadOnlySpan{char})"/> writes the whole
        /// text. A segment can end between the two halves of a surrogate pair: the writer keeps the first half
        /// and writes the character when the next segment brings the second. After a segment that is not final,
        /// the next call on the writer must be the next segment, apart from <see cref="Flush"/> and
        /// <see cref="FlushAsync(CancellationToken)"/>; any other call throws an <see cref="XmlException"/>.
        /// </remarks>
        public void WriteStringValueSegment(ReadOnlySpan<char> value, bool isFinalSegment)
        {
            var carry = BeginSegment(XmlWriterSegment.CharText, out var carryLength);
            if (carryLength > 0)
            {
                Span<char> pair = [(char)carry, '\0'];
                if (!value.IsEmpty && char.IsLowSurrogate(value[0]))
                {
                    pair[1] = value[0];
                    WriteStringValue(pair);
                    value = value[1..];
                }
                else if (value.IsEmpty && !isFinalSegment)
                {
                    EndSegment(XmlWriterSegment.CharText, carry, 1);
                    return;
                }
                else
                {
                    // The other half never came. The half that did is written as it is in a single call.
                    WriteStringValue(pair[..1]);
                }
            }

            var tail = !isFinalSegment && !value.IsEmpty && char.IsHighSurrogate(value[^1]) ? 1 : 0;
            WriteStringValue(value[..^tail]);
            if (isFinalSegment)
            {
                return;
            }

            EndSegment(XmlWriterSegment.CharText, tail == 0 ? 0 : value[^1], tail);
        }

        /// <summary>
        /// Writes the XML declaration (<c>&lt;?xml version="1.0" encoding="utf-8"?&gt;</c>).
        /// </summary>
        /// <exception cref="XmlException">
        /// The writer has already written output for this document.
        /// </exception>
        /// <exception cref="ObjectDisposedException">
        /// This instance has been disposed.
        /// </exception>
        /// <remarks>
        /// The declaration carries the version from <see cref="XmlWriterOptions.Version"/>, the encoding <c>utf-8</c>,
        /// and the <c>standalone</c> pseudo-attribute when <see cref="XmlWriterOptions.Standalone"/> is set. A byte
        /// order mark comes first when <see cref="XmlWriterOptions.EmitByteOrderMark"/> is <see langword="true"/>.
        /// The writer writes the declaration by itself before the first element, comment, or processing
        /// instruction unless <see cref="XmlWriterOptions.OmitXmlDeclaration"/> is <see langword="true"/>.
        /// Call this method to write the declaration even when that option is <see langword="true"/>.
        /// </remarks>
        public void WriteXmlDeclaration()
        {
            ThrowIfDisposed();
            if (_wroteDeclaration || _seenRoot || _buffered > 0 || _committed > 0)
            {
                throw XmlException.Create("The XML declaration must be the first output.");
            }

            EmitDeclaration();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Counts bytes that were formatted into the span <see cref="BeginPlainValue"/> returned as written.
        /// </summary>
        /// <param name="count">The number of bytes.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Advance(int count)
        {
            _buffered += count;
        }

        /// <summary>
        /// Appends the name of an open element, as its start tag has it.
        /// </summary>
        /// <param name="destination">The destination.</param>
        /// <param name="frame">The element.</param>
        internal void AppendFrameName(IBufferWriter<byte> destination, in XmlWriterFrame frame)
        {
            if (frame.Prefix.Length > 0)
            {
                destination.Write(NameSpan(frame.Prefix));
                destination.Write(":"u8);
            }

            destination.Write(NameSpan(frame.Local));
        }

        /// <summary>
        /// Appends <paramref name="utf8"/> to the name store.
        /// </summary>
        /// <param name="utf8">The UTF-8 name.</param>
        /// <returns>The stored slice.</returns>
        internal XmlWriterName AppendName(ReadOnlySpan<byte> utf8)
        {
            if (utf8.IsEmpty)
            {
                return default;
            }

            EnsureNameStore(utf8.Length);
            utf8.CopyTo(_names.AsSpan(_namesLength));
            var name = XmlWriterName.From(_namesLength, utf8.Length);
            _namesLength += utf8.Length;
            return name;
        }

        /// <summary>
        /// Appends an ASCII or UTF-16 name to the name store without a UTF-8 transcode when the name is ASCII.
        /// </summary>
        /// <param name="chars">The name characters.</param>
        /// <returns>The stored slice.</returns>
        internal XmlWriterName AppendNameFromChars(ReadOnlySpan<char> chars)
        {
            if (Ascii.IsValid(chars))
            {
                EnsureNameStore(chars.Length);
                Encoding.Latin1.GetBytes(chars, _names.AsSpan(_namesLength));
                var name = XmlWriterName.From(_namesLength, chars.Length);
                _namesLength += chars.Length;
                return name;
            }

            var utf8 = EncodeUtf8(chars, stackalloc byte[256], out var heap);
            var stored = AppendName(utf8);
            _ = heap;
            return stored;
        }

        /// <summary>
        /// Appends a declaration for every namespace binding that is in effect, so that text read on its own
        /// sees the prefixes it would see in the document.
        /// </summary>
        /// <param name="destination">The destination, inside a start tag.</param>
        /// <remarks>
        /// A binding is in effect when no binding of its prefix is newer. Past <see cref="NamespaceIndexThreshold"/>
        /// bindings that is asked of the <see cref="XmlWriterNamespaceIndex"/>, so the work grows with the number of
        /// bindings and not with its square.
        /// </remarks>
        internal void AppendNamespacesInScope(IBufferWriter<byte> destination)
        {
            for (var i = _nsCount - 1; i >= 0; i--)
            {
                var binding = NsAt(i);
                var hidden = false;
                if (_nsIndex is not null)
                {
                    hidden = _nsIndex.Find(_nsHeap.AsSpan(0, _nsCount), binding.Prefix) != i;
                }
                else
                {
                    for (var inner = i + 1; inner < _nsCount && !hidden; inner++)
                    {
                        hidden = binding.Prefix.AsSpan().SequenceEqual(NsAt(inner).Prefix);
                    }
                }

                if (hidden || binding.Uri.Length == 0)
                {
                    // Hidden by a declaration on an element further in, or a declaration that removes a binding.
                    continue;
                }

                destination.Write(" xmlns"u8);
                if (binding.Prefix.Length > 0)
                {
                    destination.Write(":"u8);
                    destination.Write(binding.Prefix);
                }

                destination.Write("=\""u8);
                foreach (var b in binding.Uri)
                {
                    switch (b)
                    {
                        case (byte)'&': destination.Write("&amp;"u8); break;
                        case (byte)'<': destination.Write("&lt;"u8); break;
                        case (byte)'"': destination.Write("&quot;"u8); break;
                        default: destination.Write([b]); break;
                    }
                }

                destination.Write("\""u8);
            }
        }

        /// <summary>
        /// Gives a writer that <see cref="Detach"/> left with no destination a buffer writer to write to.
        /// </summary>
        /// <param name="bufferWriter">The destination.</param>
        internal void Attach(IBufferWriter<byte> bufferWriter)
        {
            _bufferWriter = bufferWriter;
        }

        /// <summary>
        /// Gives a writer that <see cref="Detach"/> left with no destination a stream to write to.
        /// </summary>
        /// <param name="utf8Xml">The destination.</param>
        internal void Attach(Stream utf8Xml)
        {
            _stream = utf8Xml;
            _buffer = ArrayPool<byte>.Shared.Rent(XmlLimits.DefaultBufferSize);
            _memory = _buffer;
        }

        /// <summary>
        /// Returns the URI of an attribute's namespace as <see cref="AttributeNamespaceName"/> named it.
        /// </summary>
        /// <param name="ns">The name of the namespace.</param>
        /// <returns>The URI bytes; empty for no namespace.</returns>
        internal ReadOnlySpan<byte> AttributeNamespace(XmlWriterName ns)
        {
            return ns.Start < FirstBindingNamespace ? s_fixedNamespaces[ns.Start] : NsAt(ns.Start - FirstBindingNamespace).Uri;
        }

        /// <summary>
        /// Returns the <see cref="XmlNameHash"/> of an attribute's namespace without reading its URI.
        /// </summary>
        /// <param name="ns">The name of the namespace.</param>
        /// <returns>The hash, which is equal for equal URIs however they are named.</returns>
        internal int AttributeNamespaceHash(XmlWriterName ns)
        {
            return ns.Start < FirstBindingNamespace ? s_fixedNamespaceHashes[ns.Start] : NsAt(ns.Start - FirstBindingNamespace).UriHash;
        }

        /// <summary>
        /// Returns the name an attribute's namespace is recorded under: the binding of <paramref name="prefix"/>, or one of
        /// the namespaces no binding declares.
        /// </summary>
        /// <param name="prefix">The prefix the attribute is written with; it is bound to <paramref name="ns"/> by now, or is <c>xml</c>. An attribute in the
        /// <c>xmlns</c> namespace is a namespace declaration and never reaches here.</param>
        /// <param name="ns">The namespace URI; empty for none.</param>
        /// <returns>The name, whose <see cref="XmlWriterName.Length"/> is the length of the URI.</returns>
        /// <remarks>
        /// The binding is recorded as used by the open start tag (<see cref="MarkBindingUsed"/>), so a later declaration on the
        /// tag cannot move the attribute to another namespace.
        /// </remarks>
        internal XmlWriterName AttributeNamespaceName(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns)
        {
            if (ns.IsEmpty)
            {
                return default;
            }

            var index = FindBinding(prefix);
            if (index >= 0)
            {
                MarkBindingUsed(index);
                return XmlWriterName.From(FirstBindingNamespace + index, ns.Length);
            }

            return XmlWriterName.From(XmlNamespace, ns.Length);
        }

        /// <summary>
        /// Returns whether two attribute namespaces are the same URI.
        /// </summary>
        /// <param name="left">The name of one namespace.</param>
        /// <param name="right">The name of the other.</param>
        /// <returns><see langword="true"/> when the URIs are the same bytes.</returns>
        /// <remarks>
        /// One binding is one URI. Two names are compared byte for byte only when their lengths and hashes match, which
        /// for different URIs happens only by chance, so attributes that share a local name in many namespaces with long
        /// URIs compare no URIs.
        /// </remarks>
        internal bool AttributeNamespacesEqual(XmlWriterName left, XmlWriterName right)
        {
            return left.Start == right.Start
                || (left.Length == right.Length
                    && AttributeNamespaceHash(left) == AttributeNamespaceHash(right)
                    && AttributeNamespace(left).SequenceEqual(AttributeNamespace(right)));
        }

        /// <summary>
        /// Writes what comes before the value of an attribute in no namespace, from bytes built ahead of time,
        /// and returns the place for a value that needs no escaping. <see cref="EndAttribute"/> closes it.
        /// </summary>
        /// <param name="local">The attribute name, an NCName that was checked when <paramref name="head"/> was built.</param>
        /// <param name="head">Everything up to the value: a space, the name, <c>="</c>.</param>
        /// <param name="room">The most bytes the value can take.</param>
        /// <returns>The place in the output where the value goes, with room for it and the closing quote.</returns>
        /// <remarks>
        /// The name is still recorded and compared with the attributes already on the element, so a duplicate is
        /// reported as it is for any other attribute.
        /// </remarks>
        /// <exception cref="XmlException">No start tag is open, the name is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>, or the element already has an attribute with this name.</exception>
        internal Span<byte> BeginAttribute(ReadOnlySpan<byte> local, ReadOnlySpan<byte> head, int room)
        {
            RequireOpenTag();
            if (local.Length > _maxNameBytes)
            {
                ValidateNcName(local);
            }

            TrackAttribute(local, default);
            if (_attributesPerLine != 0)
            {
                // The head starts with the space that separates it from what is before it.
                WriteAttributeSeparator();
                head = head[1..];
            }

            Ensure(head.Length + room + 1);
            var destination = _memory.Span[_buffered..];
            head.CopyTo(destination);
            _buffered += head.Length;
            return destination[head.Length..];
        }

        /// <summary>
        /// Begins an attribute that is a namespace declaration (<see cref="IsDeclarationName"/>).
        /// </summary>
        /// <param name="prefix">The prefix it declares, or empty for the default namespace.</param>
        /// <exception cref="XmlException">
        /// <paramref name="prefix"/> is <c>xmlns</c>, or the start tag already declares <paramref name="prefix"/> or already has
        /// <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.
        /// </exception>
        /// <remarks>
        /// The declaration is checked and put in scope as <see cref="WriteNamespaceDeclaration(ReadOnlySpan{byte}, ReadOnlySpan{byte})"/>
        /// puts one, so the attribute methods and the declaration methods share one record of the tag's declarations, and
        /// the names written after it are resolved with it. The value is not known until <see cref="WriteEndAttribute"/>:
        /// until then the value methods write to <see cref="_declarationBuffer"/> in place of the output
        /// (<see cref="SwapHeldOutput"/>), and <see cref="EndDeclarationAttribute"/> writes the declaration. The name is
        /// recorded now, so a duplicate is reported by the call that writes it.
        /// </remarks>
        internal void BeginDeclarationAttribute(ReadOnlySpan<byte> prefix)
        {
            if (!_options.SkipValidation && prefix.SequenceEqual("xmlns"u8))
            {
                throw XmlException.Create("The xmlns prefix cannot be declared.");
            }

            TrackDeclaration(prefix);
            var buffer = _declarationBuffer ??= new Serialization.XmlPooledBufferWriter();
            buffer.Rent(256);
            _declarationPrefix = prefix.IsEmpty ? [] : prefix.ToArray();
            _heldBufferWriter = buffer;
            _heldStream = null;
            _heldMemory = default;
            _heldBuffered = 0;
            _heldCommitted = 0;
            _heldLineScanned = 0;
            SwapHeldOutput();
            _inAttribute = true;
        }

        /// <summary>
        /// Writes the start tag of an element that has no prefix, is in no stated namespace, and holds one
        /// value that needs no escaping. <see cref="EndElementValue(ReadOnlySpan{byte}, Span{byte}, int)"/>
        /// writes its end tag.
        /// </summary>
        /// <param name="localName">The UTF-8 local name.</param>
        /// <param name="valueRoom">The most bytes the value can take.</param>
        /// <returns>
        /// The place in the output where the value goes, with room for it and for the end tag; or an empty
        /// span when the name is not a short ASCII NCName, in which case nothing has been written and the
        /// caller writes the element a part at a time.
        /// </returns>
        /// <remarks>
        /// The element is written in one reservation and gets no frame: it cannot have attributes, namespaces
        /// or children, so there is nothing to remember about it. Nothing counts as written until the end tag is.
        /// </remarks>
        internal Span<byte> BeginElementValue(ReadOnlySpan<byte> localName, int valueRoom)
        {
            if (!XmlChars.IsShortAsciiNcName(localName, Math.Min(_maxNameBytes, XmlChars.ShortNameLength)))
            {
                return default;
            }

            BeginStartElement();
            Ensure((2 * localName.Length) + 5 + valueRoom);
            var destination = _memory.Span[_buffered..];
            destination[0] = (byte)'<';
            localName.CopyTo(destination[1..]);
            destination[localName.Length + 1] = (byte)'>';
            return destination[(localName.Length + 2)..];
        }

        /// <summary>
        /// Writes the start tag of an element that has no prefix, is in no stated namespace, and holds one
        /// value that needs no escaping. <see cref="EndElementValue(ReadOnlySpan{char}, Span{byte}, int)"/>
        /// writes its end tag.
        /// </summary>
        /// <param name="localName">The local name.</param>
        /// <param name="valueRoom">The most bytes the value can take.</param>
        /// <returns>
        /// The place in the output where the value goes, with room for it and for the end tag; or an empty
        /// span when the name is not a short ASCII NCName, in which case nothing has been written and the
        /// caller writes the element a part at a time.
        /// </returns>
        internal Span<byte> BeginElementValue(ReadOnlySpan<char> localName, int valueRoom)
        {
            if (!XmlChars.IsShortAsciiNcName(localName, Math.Min(_maxNameBytes, XmlChars.ShortNameLength)))
            {
                return default;
            }

            BeginStartElement();
            Ensure((2 * localName.Length) + 5 + valueRoom);
            var destination = _memory.Span[_buffered..];
            destination[0] = (byte)'<';
            XmlChars.NarrowAscii(localName, destination[1..]);
            destination[localName.Length + 1] = (byte)'>';
            return destination[(localName.Length + 2)..];
        }

        /// <summary>
        /// Writes the start tag of a child element that holds exactly one value that needs no escaping and has
        /// no attributes, from a start tag built ahead of time. <see cref="EndLeaf"/> writes its end tag.
        /// </summary>
        /// <param name="openTag">
        /// The whole start tag, <c>&lt;name&gt;</c>. The name is an NCName that was checked when the tag was built,
        /// has no prefix, and is in no namespace of its own.
        /// </param>
        /// <param name="room">The most bytes the value and the end tag can take together.</param>
        /// <returns>The place in the output where the value goes.</returns>
        /// <exception cref="XmlException">The name is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>, the element is deeper than <see cref="XmlWriterOptions.MaxDepth"/>, or no element is open.</exception>
        /// <remarks>
        /// The whole element is written in one reservation and gets no frame. The value is not recorded as text
        /// of the element that holds this one, so nothing has to be put back afterwards.
        /// </remarks>
        internal Span<byte> BeginLeaf(ReadOnlySpan<byte> openTag, int room)
        {
            PrepareLeaf(openTag);
            Ensure(openTag.Length + room);
            var destination = _memory.Span[_buffered..];
            openTag.CopyTo(destination);
            _buffered += openTag.Length;
            return destination[openTag.Length..];
        }

        /// <summary>
        /// Gets ready to write a value that needs no escaping, such as a number or a date, and returns the place
        /// to format it. The caller adds the bytes it wrote to <c>_buffered</c>.
        /// </summary>
        /// <param name="maxBytes">The most bytes the value can take.</param>
        /// <returns>The free part of the output buffer, at least <paramref name="maxBytes"/> long.</returns>
        /// <exception cref="XmlException">The writer is at the document level, where text is not allowed.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal Span<byte> BeginPlainValue(int maxBytes)
        {
            ThrowIfDisposed();
            if (!_inAttribute)
            {
                if (_depth == 0)
                {
                    throw XmlException.Create("Text is not allowed at the document level.");
                }

                CloseStartTag();
                MarkText();
            }

            Ensure(maxBytes);
            return _memory.Span[_buffered..];
        }

        /// <summary>
        /// Starts a segment of <paramref name="kind"/> and takes what the segment before it left over.
        /// </summary>
        /// <param name="kind">The kind of value the segment belongs to.</param>
        /// <param name="carryLength">The number of bytes or characters left over by the segment before.</param>
        /// <returns>What was left over: UTF-8 or binary bytes, lowest byte first, or one UTF-16 character.</returns>
        /// <exception cref="ObjectDisposedException">The writer has been disposed.</exception>
        /// <exception cref="XmlException">
        /// A segmented value of another kind is open, or the writer is at the document level.
        /// </exception>
        /// <remarks>
        /// The writer is left with no segmented value open, so the segment can write through the ordinary value
        /// methods and an exception leaves nothing behind. The caller calls <see cref="EndSegment"/> last.
        /// </remarks>
        internal int BeginSegment(XmlWriterSegment kind, out int carryLength)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_segment is not XmlWriterSegment.None && _segment != kind)
            {
                ThrowSegmentOpen();
            }

            if (!_inAttribute && _depth == 0)
            {
                throw XmlException.Create("Text is not allowed at the document level.");
            }

            var carry = _segmentCarry;
            carryLength = _segmentCarryLength;
            _segment = XmlWriterSegment.None;
            _segmentCarry = 0;
            _segmentCarryLength = 0;
            return carry;
        }

        /// <summary>
        /// Closes a parent start tag, writes indent, and enforces depth before a new element.
        /// </summary>
        internal void BeginStartElement()
        {
            ThrowIfDisposed();
            if (_inAttribute)
            {
                WriteEndAttribute();
            }

            if (_depth == 0 && _seenRoot)
            {
                throw XmlException.Create("Multiple root elements are not allowed.");
            }

            if (_depth > 0)
            {
                CloseStartTag();
                MarkContent();
            }
            else
            {
                EnsureDeclaration();
            }

            if (_depth + 1 > _maxDepth)
            {
                throw XmlException.Create($"{nameof(XmlWriterOptions.MaxDepth)} exceeded ({_maxDepth}).");
            }

            WriteElementIndent(_depth);
        }

        /// <summary>
        /// Closes an open start tag with <c>&gt;</c> when attributes are finished.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void CloseStartTag()
        {
            if (!_tagOpen)
            {
                return;
            }

            WriteRawByte((byte)'>');
            _tagOpen = false;
        }

        /// <summary>
        /// Applies <paramref name="options"/> to the writer.
        /// </summary>
        /// <param name="options">The options.</param>
        internal void Configure(in XmlWriterOptions options)
        {
            _options = options;
            _attributesPerLine = options.AttributeStyle is XmlAttributeStyle.PerLine ? XmlLimits.Resolve(options.AttributesPerLine, 1) : 0;
            _indentSize = XmlLimits.Resolve(options.IndentSize, 2);
            _maxAttributes = XmlLimits.Resolve(options.MaxAttributeCount, XmlLimits.DefaultMaxAttributeCount);
            _maxDepth = XmlLimits.Resolve(options.MaxDepth, XmlLimits.DefaultMaxDepth);
            _maxNameBytes = XmlLimits.Resolve(options.MaxNameByteCount, XmlLimits.DefaultMaxNameByteCount);
            _newLineIsCrLf = options.NewLine is "\r\n";
            _version = options.Version;
        }

        /// <summary>
        /// Returns a reference to the current element frame.
        /// </summary>
        /// <returns>The current frame.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ref XmlWriterFrame CurrentFrame()
        {
            return ref _frames[_depth - 1];
        }

        /// <summary>
        /// Returns the path of the element that is open: the name of each open element from the document
        /// element down, each after a slash.
        /// </summary>
        /// <returns>The path, such as <c>/Order/Lines/Line</c>, or an empty string when no element is open.</returns>
        /// <remarks>
        /// The serializer puts this on an <see cref="XmlException"/> that is thrown while it writes. An element
        /// that is written whole, with no frame of its own, is not in the path: the path then ends at the element
        /// that holds it.
        /// </remarks>
        internal string CurrentPath()
        {
            var path = new ArrayBufferWriter<byte>();
            for (var index = 0; index < _depth; index++)
            {
                ref var frame = ref _frames[index];
                if (frame.Local.Length == 0)
                {
                    // An element with no content and a namespace declaration is given a frame with no name.
                    continue;
                }

                path.Write("/"u8);
                AppendFrameName(path, frame);
            }

            return Encoding.UTF8.GetString(path.WrittenSpan);
        }

        /// <summary>
        /// Writes an xmlns declaration for <paramref name="prefix"/>, or a default xmlns declaration when it is empty.
        /// </summary>
        /// <param name="prefix">The prefix, or empty for the default namespace.</param>
        /// <param name="ns">The namespace URI. Empty undeclares.</param>
        internal void DeclareNamespace(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns)
        {
            RegisterNamespace(prefix, ns);
            WriteRegisteredNamespace(prefix, ns);
        }

        /// <summary>
        /// Drops everything not yet flushed, forgets the destination, returns the output buffer, and leaves
        /// the writer as <see cref="Reset()"/> leaves it, ready for a new destination.
        /// </summary>
        /// <remarks>
        /// The serializer calls this when a write fails part way through a document, so the half-written
        /// bytes still in the buffer never reach the destination, and when it puts a writer back in its cache,
        /// so the cache keeps neither the caller's destination nor an output buffer alive. The small buffer
        /// of names stays with the writer until it is disposed: giving it back and renting it again for every
        /// document costs more than the document's own tags.
        /// </remarks>
        internal void Detach()
        {
            Reset();
            _bufferWriter = null;
            _stream = null;
            _memory = default;
            if (_buffer.Length > 0)
            {
                ArrayPool<byte>.Shared.Return(_buffer);
                _buffer = [];
            }
        }

        /// <summary>
        /// Writes the XML declaration (and BOM when requested).
        /// </summary>
        internal void EmitDeclaration()
        {
            EnsureBom();

            // The longest declaration is 55 bytes. It is written in one reservation, from parts of fixed length.
            Ensure(64);
            var destination = _memory.Span[_buffered..];
            "<?xml version=\"1."u8.CopyTo(destination);
            destination[17] = (byte)(_version is XmlVersion.Version11 ? '1' : '0');
            "\" encoding=\"utf-8\""u8.CopyTo(destination[18..]);
            var position = 36;
            if (_options.Standalone is { } standalone)
            {
                var text = standalone ? " standalone=\"yes\""u8 : " standalone=\"no\""u8;
                text.CopyTo(destination[position..]);
                position += text.Length;
            }

            destination[position] = (byte)'?';
            destination[position + 1] = (byte)'>';
            _buffered += position + 2;
            _wroteDeclaration = true;
        }

        /// <summary>
        /// Encodes <paramref name="value"/> to UTF-8 on the heap.
        /// </summary>
        /// <param name="value">The characters.</param>
        /// <returns>UTF-8 bytes, or empty.</returns>
        internal static byte[] EncodeChars(ReadOnlySpan<char> value)
        {
            var utf8 = new byte[Encoding.UTF8.GetByteCount(value)];
            Transcode(value, utf8);
            return utf8;
        }

        /// <summary>
        /// Encodes <paramref name="value"/> into <paramref name="scratch"/> when it fits, otherwise onto the heap.
        /// </summary>
        /// <param name="value">The characters.</param>
        /// <param name="scratch">Stack scratch space.</param>
        /// <param name="heap">Heap bytes when scratch is too small, otherwise null.</param>
        /// <returns>The UTF-8 bytes.</returns>
        internal static ReadOnlySpan<byte> EncodeUtf8(ReadOnlySpan<char> value, Span<byte> scratch, out byte[]? heap)
        {
            heap = null;
            if (value.IsEmpty)
            {
                return [];
            }

            var max = Encoding.UTF8.GetMaxByteCount(value.Length);
            if (max <= scratch.Length)
            {
                var written = Transcode(value, scratch);
                return scratch[..written];
            }

            heap = EncodeChars(value);
            return heap;
        }

        /// <summary>
        /// Writes the quote that closes an attribute started with <see cref="BeginAttribute"/>.
        /// </summary>
        /// <param name="destination">The span that <see cref="BeginAttribute"/> returned.</param>
        /// <param name="written">The number of bytes of value that were put in <paramref name="destination"/>.</param>
        internal void EndAttribute(Span<byte> destination, int written)
        {
            destination[written] = (byte)'"';
            _buffered += written + 1;
        }

        /// <summary>
        /// Ends an attribute begun with <see cref="BeginDeclarationAttribute"/>: checks the declaration, puts it in scope, and
        /// writes it.
        /// </summary>
        /// <exception cref="XmlException">
        /// The declaration is not allowed by Namespaces in XML, or would change a name the start tag already wrote
        /// (<see cref="RequireUnusedPrefix"/>).
        /// </exception>
        /// <remarks>
        /// The value methods escaped the value as attribute text, and that text is what is written, as it is for any other
        /// attribute. It is read back as a reader reads the attribute, so the namespace put in scope is the one a reader of
        /// the output finds.
        /// </remarks>
        internal void EndDeclarationAttribute()
        {
            var prefix = _declarationPrefix!;
            var buffer = _declarationBuffer!;
            buffer.Advance(_buffered);
            RestoreHeldOutput();
            try
            {
                var escapedLength = buffer.WrittenSpan.Length;
                var value = buffer.WrittenSpan.IndexOfAny("&\t\n\r"u8) >= 0 ? ReadDeclarationValue(buffer) : buffer.WrittenSpan;
                RegisterNamespace(prefix, value);
                WriteDeclarationStart(prefix);
                WriteRaw(buffer.WrittenSpan[..escapedLength]);
                WriteRaw("\""u8);
            }
            finally
            {
                buffer.Return();
            }
        }

        /// <summary>
        /// Writes the end tag of an element started with <see cref="BeginElementValue(ReadOnlySpan{byte}, int)"/>
        /// and counts the whole element as written.
        /// </summary>
        /// <param name="localName">The UTF-8 local name that was passed to start the element.</param>
        /// <param name="destination">The span that starting the element returned.</param>
        /// <param name="written">The number of bytes of value that were put in <paramref name="destination"/>.</param>
        internal void EndElementValue(ReadOnlySpan<byte> localName, Span<byte> destination, int written)
        {
            destination[written] = (byte)'<';
            destination[written + 1] = (byte)'/';
            localName.CopyTo(destination[(written + 2)..]);
            destination[written + 2 + localName.Length] = (byte)'>';
            _buffered += (2 * localName.Length) + 5 + written;
            _seenRoot = true;
        }

        /// <summary>
        /// Writes the end tag of an element started with <see cref="BeginElementValue(ReadOnlySpan{char}, int)"/>
        /// and counts the whole element as written.
        /// </summary>
        /// <param name="localName">The local name that was passed to start the element.</param>
        /// <param name="destination">The span that starting the element returned.</param>
        /// <param name="written">The number of bytes of value that were put in <paramref name="destination"/>.</param>
        internal void EndElementValue(ReadOnlySpan<char> localName, Span<byte> destination, int written)
        {
            destination[written] = (byte)'<';
            destination[written + 1] = (byte)'/';
            XmlChars.NarrowAscii(localName, destination[(written + 2)..]);
            destination[written + 2 + localName.Length] = (byte)'>';
            _buffered += (2 * localName.Length) + 5 + written;
            _seenRoot = true;
        }

        /// <summary>
        /// Writes the end tag of an element started with <see cref="BeginLeaf"/>.
        /// </summary>
        /// <param name="destination">The span that <see cref="BeginLeaf"/> returned.</param>
        /// <param name="written">The number of bytes of value that were put in <paramref name="destination"/>.</param>
        /// <param name="closeTag">The whole end tag, <c>&lt;/name&gt;</c>.</param>
        internal void EndLeaf(Span<byte> destination, int written, ReadOnlySpan<byte> closeTag)
        {
            closeTag.CopyTo(destination[written..]);
            _buffered += written + closeTag.Length;
        }

        /// <summary>
        /// Ends a segment, keeping what it left over for the next one.
        /// </summary>
        /// <param name="kind">The kind of value, or <see cref="XmlWriterSegment.None"/> after the final segment.</param>
        /// <param name="carry">What is left over.</param>
        /// <param name="carryLength">The number of bytes or characters in <paramref name="carry"/>.</param>
        internal void EndSegment(XmlWriterSegment kind, int carry, int carryLength)
        {
            _segment = kind;
            _segmentCarry = carry;
            _segmentCarryLength = carryLength;
        }

        /// <summary>
        /// Ensures <paramref name="needed"/> bytes of buffer remain.
        /// </summary>
        /// <param name="needed">The number of bytes about to be written.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Ensure(int needed)
        {
            if ((uint)_buffered + (uint)needed <= (uint)_memory.Length)
            {
                return;
            }

            Grow(needed);
        }

        /// <summary>
        /// Writes a UTF-8 BOM when <see cref="XmlWriterOptions.EmitByteOrderMark"/> is set and nothing has been written.
        /// </summary>
        internal void EnsureBom()
        {
            if (_emittedBom || !_options.EmitByteOrderMark)
            {
                return;
            }

            WriteRaw([(byte)0xEF, (byte)0xBB, (byte)0xBF]);
            _emittedBom = true;
        }

        /// <summary>
        /// Writes the XML declaration when it has not been omitted and has not been written yet.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void EnsureDeclaration()
        {
            if (!_wroteDeclaration && !_options.OmitXmlDeclaration)
            {
                EmitDeclaration();
                return;
            }

            EnsureBom();
        }
        /// <summary>
        /// Declares the namespace of the open start tag's own name unless the in-scope binding already matches, for a URI
        /// given as a string.
        /// </summary>
        /// <param name="prefix">The element prefix, or empty.</param>
        /// <param name="ns">The element namespace URI, or empty for no namespace.</param>
        /// <remarks>
        /// A binding last found equal to this string instance (<see cref="XmlWriterNsBinding.Owner"/>) is bound to it, so the
        /// string is not encoded again. A tree of nodes made from a document keeps one string for each namespace.
        /// </remarks>
        [SkipLocalsInit]
        internal void EnsureElementNamespace(ReadOnlySpan<byte> prefix, string ns)
        {
            if (ns.Length > 0 && FindBinding(prefix) is >= 0 and var index && ReferenceEquals(NsAt(index).Owner, ns))
            {
                MarkBindingUsed(index);
                return;
            }

            EnsureElementNamespace(prefix, EncodeUtf8(ns, stackalloc byte[256], out _), ns, 0);
        }

        /// <summary>
        /// Declares the namespace of the open start tag's own name unless the in-scope binding already matches, for a URI
        /// that <paramref name="owner"/> holds at <paramref name="token"/>.
        /// </summary>
        /// <param name="prefix">The element prefix, or empty.</param>
        /// <param name="ns">The element namespace URI, or empty for no namespace.</param>
        /// <param name="owner">An <see cref="XmlDocument"/> or a string that holds <paramref name="ns"/>, or null (<see cref="IsBound"/>).</param>
        /// <param name="token">Where in <paramref name="owner"/> <paramref name="ns"/> is.</param>
        /// <remarks>
        /// Pairs with <see cref="WriteStartElementDeferred"/>. An unprefixed element in no namespace under a
        /// non-empty default namespace gets <c>xmlns=""</c>, which is the only way to keep it out of that
        /// namespace (Namespaces in XML, section 6.2).
        /// </remarks>
        internal void EnsureElementNamespace(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns, object? owner, int token)
        {
            if (!prefix.IsEmpty && ns.IsEmpty)
            {
                if (!_options.SkipValidation)
                {
                    throw XmlException.Create("Prefixed names require a namespace URI.");
                }

                return;
            }

            if (!_options.SkipValidation && ns.SequenceEqual(XmlUtf8.Xmlns))
            {
                throw XmlException.Create("Element names must not be in the xmlns namespace.");
            }

            if (!IsBound(prefix, ns, owner, token))
            {
                DeclareNamespace(prefix, ns);
            }
            else if (prefix.IsEmpty && ns.IsEmpty)
            {
                MarkNoNamespaceElement();
            }
            else
            {
                MarkBindingUsed(FindBinding(prefix));
            }
        }

        /// <summary>
        /// Grows the name store so <paramref name="needed"/> more bytes fit.
        /// </summary>
        /// <param name="needed">Additional bytes to store.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void EnsureNameStore(int needed)
        {
            if (_namesLength + needed > _names.Length)
            {
                GrowNameStore(needed);
            }
        }

        /// <summary>
        /// Ensures the XML Schema instance namespace is in scope as prefix <c>xsi</c>.
        /// </summary>
        internal void EnsureXsi()
        {
            // The attribute is written as xsi:nil, so it is the xsi prefix that has to be bound to the
            // namespace. Another prefix for the same namespace does not help.
            if (XmlUtf8.Xsi.AsSpan().SequenceEqual(LookupUri("xsi"u8)))
            {
                return;
            }

            WriteNamespaceDeclaration("xsi"u8, XmlUtf8.Xsi);
        }

        /// <summary>
        /// Returns the index of the binding in effect for <paramref name="prefix"/>.
        /// </summary>
        /// <param name="prefix">The prefix bytes, or empty for the default namespace.</param>
        /// <returns>The binding index, or -1 when no declaration in scope binds the prefix.</returns>
        /// <remarks>
        /// A document uses a handful of prefixes over and over, usually declared on its root. A small
        /// direct-mapped cache from prefix to binding index, emptied whenever a binding is pushed or
        /// popped, answers those with one compare instead of a scan of every binding in scope. Past
        /// <see cref="NamespaceIndexThreshold"/> bindings a miss is answered by the <see cref="XmlWriterNamespaceIndex"/>,
        /// so a document whose elements take turns with prefixes declared far out does not make each name cost a
        /// comparison with thousands of bindings.
        /// </remarks>
        internal int FindBinding(ReadOnlySpan<byte> prefix)
        {
            var slot = prefix.IsEmpty ? 0 : (prefix[0] ^ (prefix[^1] << 1) ^ prefix.Length) & 7;
            if ((_nsCacheMask & (1 << slot)) != 0)
            {
                var cached = _nsCacheIndexes[slot];
                if (prefix.SequenceEqual(NsAt(cached).Prefix))
                {
                    return cached;
                }
            }

            var found = -1;
            if (_nsIndex is not null)
            {
                found = _nsIndex.Find(_nsHeap.AsSpan(0, _nsCount), prefix);
            }
            else
            {
                for (var i = _nsCount - 1; i >= 0; i--)
                {
                    if (prefix.SequenceEqual(NsAt(i).Prefix))
                    {
                        found = i;
                        break;
                    }
                }
            }

            if (found >= 0)
            {
                _nsCacheMask |= 1 << slot;
                _nsCacheIndexes[slot] = found;
            }

            return found;
        }

        /// <summary>
        /// Writes buffered bytes to the destination.
        /// </summary>
        internal void FlushBuffer()
        {
            if (_buffered == 0)
            {
                return;
            }

            TrackFlushedLine();
            if (_stream is not null)
            {
                _stream.Write(_buffer, 0, _buffered);
                _committed += _buffered;
                _buffered = 0;
                return;
            }

            _bufferWriter!.Advance(_buffered);
            _committed += _buffered;
            _buffered = 0;
            _memory = default;
        }

        /// <summary>
        /// Writes buffered bytes to the destination asynchronously, and flushes a stream.
        /// </summary>
        /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
        /// <returns>A task representing the asynchronous flush operation.</returns>
        internal async Task FlushPendingAsync(CancellationToken cancellationToken)
        {
            if (_buffered > 0)
            {
                TrackFlushedLine();
                if (_stream is not null)
                {
                    await _stream.WriteAsync(_buffer.AsMemory(0, _buffered), cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    _bufferWriter!.Advance(_buffered);
                }

                _committed += _buffered;
                _buffered = 0;
                _memory = _stream is not null ? _buffer : default;
            }

            if (_stream is not null)
            {
                await _stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Commits the current buffer and obtains a destination span of at least <paramref name="needed"/> bytes.
        /// </summary>
        /// <param name="needed">The number of bytes about to be written.</param>
        /// <remarks>
        /// <see cref="IBufferWriter{T}"/> destinations write into <c>GetMemory</c> like
        /// <c>Utf8JsonWriter</c>, so the catalog path does not rent a 16 KB staging buffer or copy
        /// the document on flush. Stream destinations keep a pooled buffer with BCL-style overflow
        /// growth.
        /// </remarks>
        internal void Grow(int needed)
        {
            TrackFlushedLine();
            if (_bufferWriter is not null)
            {
                if (_buffered > 0)
                {
                    _bufferWriter.Advance(_buffered);
                    _committed += _buffered;
                    _buffered = 0;
                }

                _memory = _bufferWriter.GetMemory(Math.Max(needed, 4096));
                if (_memory.Length == 0)
                {
                    throw XmlException.Create("The destination buffer is too small.");
                }

                return;
            }

            if (_buffered > 0)
            {
                _stream!.Write(_buffer, 0, _buffered);
                _committed += _buffered;
                _buffered = 0;
            }

            if (needed > _buffer.Length)
            {
                var rented = ArrayPool<byte>.Shared.Rent(needed);
                ArrayPool<byte>.Shared.Return(_buffer);
                _buffer = rented;
            }

            _memory = _buffer;
        }

        /// <summary>
        /// Rents a larger name store and moves the names that are in use to it.
        /// </summary>
        /// <param name="needed">Additional bytes to store.</param>
        internal void GrowNameStore(int needed)
        {
            if (_names.Length == 0)
            {
                _names = ArrayPool<byte>.Shared.Rent(Math.Max(256, needed));
                return;
            }

            var rented = ArrayPool<byte>.Shared.Rent(Math.Max(_names.Length * 2, _namesLength + needed));
            _names.AsSpan(0, _namesLength).CopyTo(rented);
            ArrayPool<byte>.Shared.Return(_names);
            _names = rented;
        }

        /// <summary>
        /// Returns the number of bytes at the end of <paramref name="utf8"/> that are the start of a character
        /// whose other bytes have not arrived.
        /// </summary>
        /// <param name="utf8">A segment of UTF-8 text.</param>
        /// <returns>1 to 3, or 0 when the text ends on a character boundary or ends with bytes that are not valid UTF-8.</returns>
        internal static int IncompleteUtf8Tail(ReadOnlySpan<byte> utf8)
        {
            for (var back = 1; back <= 3 && back <= utf8.Length; back++)
            {
                var b = utf8[^back];
                if (b < 0x80)
                {
                    return 0;
                }

                if ((b & 0xC0) == 0x80)
                {
                    continue;
                }

                return Rune.DecodeFromUtf8(utf8[^back..], out _, out _) is OperationStatus.NeedMoreData ? back : 0;
            }

            return 0;
        }

        /// <summary>
        /// Returns the URI that <paramref name="prefix"/> has without a declaration.
        /// </summary>
        /// <param name="prefix">The prefix bytes.</param>
        /// <returns>The <c>xml</c> or <c>xmlns</c> namespace for those prefixes, otherwise null.</returns>
        internal static byte[]? ImplicitUri(ReadOnlySpan<byte> prefix)
        {
            if (prefix.SequenceEqual("xml"u8))
            {
                return XmlUtf8.Xml;
            }

            return prefix.SequenceEqual("xmlns"u8) ? XmlUtf8.Xmlns : null;
        }

        /// <summary>
        /// Increments the current start tag's attribute count, including xmlns*.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void IncrementAttributeCount()
        {
            if (_attributeCount >= _maxAttributes)
            {
                throw XmlException.Create($"{nameof(XmlWriterOptions.MaxAttributeCount)} exceeded ({_maxAttributes}).");
            }

            _attributeCount++;
        }

        /// <summary>
        /// Returns the index of the first byte of element text that cannot be copied as it is, or -1.
        /// </summary>
        /// <param name="utf8">The text.</param>
        /// <returns>The index, or -1 when all of <paramref name="utf8"/> is copied as it is.</returns>
        /// <remarks>
        /// A line feed is copied as it is unless the line ending is CR LF.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int IndexOfEscapedText(ReadOnlySpan<byte> utf8)
        {
            // Each branch searches for a set the JIT knows, so the search is inlined. A set held in a field of
            // the writer is searched through a virtual call, and element text pays that for every run it copies.
            return _newLineIsCrLf
                ? utf8.IndexOfAnyExcept(XmlChars.AsciiTextWriteCharsNoLineFeed)
                : utf8.IndexOfAnyExcept(XmlChars.AsciiTextWriteChars);
        }

        /// <summary>
        /// Returns the index of the first character of element text that cannot be copied as it is, or -1.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The index, or -1 when all of <paramref name="text"/> is copied as it is.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int IndexOfEscapedText(ReadOnlySpan<char> text)
        {
            return _newLineIsCrLf
                ? text.IndexOfAnyExcept(XmlChars.PlainTextCharsNoLineFeed)
                : text.IndexOfAnyExcept(XmlChars.PlainTextChars);
        }

        /// <summary>
        /// Returns an array this writer owns that holds <paramref name="value"/>, reusing one from an earlier declaration.
        /// </summary>
        /// <param name="value">A namespace prefix or URI.</param>
        /// <returns>The owned bytes.</returns>
        /// <remarks>
        /// A binding slot remembers the last declaration it held, which covers a document whose declarations
        /// repeat in the same order. Sibling elements that declare different prefixes land in the same slot
        /// in turn, so the writer also keeps the first <see cref="MaxInternedNamespaceValues"/> distinct
        /// values it has seen. Past that limit a value is copied each time it is declared.
        /// </remarks>
        internal byte[] InternNamespaceBytes(ReadOnlySpan<byte> value)
        {
            for (var i = 0; i < _nsInternedCount; i++)
            {
                if (value.SequenceEqual(_nsInterned![i]))
                {
                    return _nsInterned[i];
                }
            }

            var owned = value.ToArray();
            if (_nsInternedCount < MaxInternedNamespaceValues)
            {
                _nsInterned ??= new byte[MaxInternedNamespaceValues][];
                _nsInterned[_nsInternedCount] = owned;
                _nsInternedCount++;
            }

            return owned;
        }

        /// <summary>
        /// Returns whether <paramref name="prefix"/> is bound to <paramref name="ns"/>.
        /// </summary>
        /// <param name="prefix">The prefix bytes, or empty for the default namespace.</param>
        /// <param name="ns">The namespace URI; empty for none.</param>
        /// <param name="owner">An <see cref="XmlDocument"/> or a string that holds <paramref name="ns"/>, or null.</param>
        /// <param name="token">Where in <paramref name="owner"/> <paramref name="ns"/> is.</param>
        /// <returns><see langword="true"/> when the prefix is bound to those bytes, or is unbound and they are empty.</returns>
        /// <remarks>
        /// A binding records the owner and token of the last URI found equal to it (<see cref="XmlWriterNsBinding.Owner"/>),
        /// so the names of a document or a tree that share one copy of a URI compare it once, however long it is.
        /// </remarks>
        internal bool IsBound(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns, object? owner, int token)
        {
            var index = FindBinding(prefix);
            if (index < 0)
            {
                return ns.SequenceEqual(ImplicitUri(prefix));
            }

            var binding = NsAt(index);
            if (owner is not null && ReferenceEquals(binding.Owner, owner) && binding.Token == token && ns.Length == binding.Uri.Length)
            {
                return true;
            }

            if (!ns.SequenceEqual(binding.Uri))
            {
                return false;
            }

            if (owner is not null)
            {
                _nsHeap![index] = binding.WithOwner(owner, token);
            }

            return true;
        }

        /// <summary>
        /// Returns whether an attribute name is a namespace declaration, and which prefix it declares.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix, or empty.</param>
        /// <param name="ns">The namespace URI, or empty.</param>
        /// <param name="declared">When this method returns true, the prefix declared, or empty for the default namespace.</param>
        /// <returns>
        /// <see langword="true"/> for <c>xmlns</c> and <c>xmlns:p</c> in no stated namespace or in the xmlns namespace, and for
        /// any name with no prefix in the xmlns namespace, as <c>System.Xml.XmlWriter</c> reads them.
        /// </returns>
        /// <remarks>
        /// Namespaces in XML, section 3: every such attribute is a declaration, in the xmlns namespace. A prefix other than
        /// <c>xmlns</c> with the xmlns namespace is not one: it binds that prefix to the xmlns namespace, which
        /// <see cref="RegisterPrefixedNamespace"/> refuses.
        /// </remarks>
        internal static bool IsDeclarationName(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns, out ReadOnlySpan<byte> declared)
        {
            var inXmlns = ns.SequenceEqual(XmlUtf8.Xmlns);
            if (!ns.IsEmpty && !inXmlns)
            {
                declared = default;
                return false;
            }

            if (!prefix.IsEmpty)
            {
                declared = local;
                return prefix.SequenceEqual("xmlns"u8);
            }

            if (local.SequenceEqual("xmlns"u8))
            {
                declared = default;
                return true;
            }

            declared = local;
            return inXmlns;
        }

        /// <summary>
        /// Returns an in-scope non-empty prefix bound to <paramref name="uri"/>, or null.
        /// </summary>
        /// <param name="uri">The namespace URI.</param>
        /// <returns>The prefix bytes, or null.</returns>
        /// <remarks>
        /// Past <see cref="NamespaceIndexThreshold"/> bindings, the <see cref="XmlWriterNamespaceIndex"/> answers from the
        /// bindings in effect that hash like the URI, so neither the bindings in scope nor the ones hidden further in are
        /// searched.
        /// </remarks>
        internal byte[]? LookupPrefixedPrefix(ReadOnlySpan<byte> uri)
        {
            if (_nsIndex is not null)
            {
                var found = _nsIndex.FindPrefixed(_nsHeap.AsSpan(0, _nsCount), uri);
                if (found >= 0)
                {
                    return NsAt(found).Prefix;
                }
            }
            else
            {
                for (var i = _nsCount - 1; i >= 0; i--)
                {
                    var binding = NsAt(i);
                    if (binding.Prefix.Length > 0 && uri.SequenceEqual(binding.Uri) && uri.SequenceEqual(LookupUri(binding.Prefix)))
                    {
                        // The second test skips a prefix that an inner element has bound to something else.
                        return binding.Prefix;
                    }
                }
            }

            if (uri.SequenceEqual(XmlUtf8.Xml))
            {
                return XmlUtf8.XmlPrefix;
            }

            if (uri.SequenceEqual(XmlUtf8.Xmlns))
            {
                return XmlUtf8.XmlnsPrefix;
            }

            return null;
        }

        /// <summary>
        /// Returns the URI bound to <paramref name="prefix"/>, or null.
        /// </summary>
        /// <param name="prefix">The prefix bytes.</param>
        /// <returns>The URI bytes, or null if the prefix is unbound.</returns>
        internal byte[]? LookupUri(ReadOnlySpan<byte> prefix)
        {
            var index = FindBinding(prefix);
            return index >= 0 ? NsAt(index).Uri : ImplicitUri(prefix);
        }

        /// <summary>
        /// Records that the open start tag has written a name with binding <paramref name="index"/>, when the tag inherited it.
        /// </summary>
        /// <param name="index">The binding index, or -1 for none.</param>
        /// <remarks>
        /// <see cref="RequireUnusedPrefix"/> then refuses a declaration on the tag that would rebind the prefix. A binding
        /// the tag declared itself needs no record: declaring its prefix again is a duplicate attribute.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void MarkBindingUsed(int index)
        {
            if (index >= 0 && _nsHeap![index].Depth < _depth)
            {
                _nsUsedBy[index] = _tagSerial;
            }
        }

        /// <summary>
        /// Marks the current element as having content.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void MarkContent()
        {
            _hasContent = true;
        }

        /// <summary>
        /// Records that an XML declaration was already written (for example by <see cref="XmlDocument.WriteTo"/>).
        /// </summary>
        /// <remarks>
        /// Prevents <see cref="EnsureDeclaration"/> from emitting a second declaration when
        /// <see cref="XmlWriterOptions.OmitXmlDeclaration"/> is false.
        /// </remarks>
        internal void MarkDeclarationWritten()
        {
            _wroteDeclaration = true;
        }

        /// <summary>
        /// Records that the open start tag's element was written in no namespace because the caller asked for none.
        /// </summary>
        /// <remarks>
        /// With a default namespace undeclared in scope (<c>xmlns=""</c>), that binding is what the element used. With none at
        /// all, <see cref="_tagInNoNamespace"/> stands for it, so a declaration of a default namespace on the tag is refused.
        /// An element written with no namespace stated is not held to one: a default namespace declared on its tag is its
        /// namespace.
        /// </remarks>
        internal void MarkNoNamespaceElement()
        {
            var index = FindBinding([]);
            if (index >= 0)
            {
                MarkBindingUsed(index);
                return;
            }

            _tagInNoNamespace = true;
        }

        /// <summary>
        /// Marks the current element as having character data.
        /// </summary>
        /// <remarks>
        /// Whitespace is significant next to character data, so an element that holds text is never
        /// indented: not its child start tags, and not its end tag.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void MarkText()
        {
            if (_depth > 0)
            {
                _hasContent = true;
                _hasText = true;
            }
        }

        /// <summary>
        /// Returns the UTF-8 bytes for <paramref name="name"/>.
        /// </summary>
        /// <param name="name">The stored slice.</param>
        /// <returns>The UTF-8 span.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ReadOnlySpan<byte> NameSpan(XmlWriterName name)
        {
            return _names.AsSpan(name.Start, name.Length);
        }

        /// <summary>
        /// Returns the UTF-8 line ending that <see cref="XmlWriterOptions.NewLine"/> asks for.
        /// </summary>
        /// <returns>The newline bytes.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ReadOnlySpan<byte> NewLineUtf8()
        {
            return _newLineIsCrLf ? "\r\n"u8 : "\n"u8;
        }

        /// <summary>
        /// Returns the next auto-generated prefix <c>nsN</c> that is not in scope.
        /// </summary>
        /// <returns>The prefix bytes.</returns>
        internal byte[] NextAutoPrefix()
        {
            Span<byte> buffer = stackalloc byte[16];
            "ns"u8.CopyTo(buffer);
            while (true)
            {
                _autoNs++;
                Utf8Formatter.TryFormat(_autoNs, buffer[2..], out var written);
                var prefix = buffer[..(2 + written)];
                if (!PrefixInUse(prefix))
                {
                    return prefix.ToArray();
                }
            }
        }

        /// <summary>
        /// Returns the slot the next element's frame goes in, growing the stack when it is full.
        /// </summary>
        /// <returns>The slot at the current depth. It still holds whatever frame used it last.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal ref XmlWriterFrame NextFrame()
        {
            if (_depth == _frames.Length)
            {
                Array.Resize(ref _frames, _frames.Length * 2);
            }

            return ref _frames[_depth];
        }

        /// <summary>
        /// Returns the namespace binding at <paramref name="index"/>.
        /// </summary>
        /// <param name="index">The binding index.</param>
        /// <returns>The binding.</returns>
        internal XmlWriterNsBinding NsAt(int index)
        {
            return _nsHeap![index];
        }

        /// <summary>
        /// Records that a start tag was just written and is open: the element has no attributes and no content yet.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void OpenTag()
        {
            _attributeCount = 0;
            _attributeIndexed = -1;
            _hasContent = false;
            _hasText = false;
            _tagInNoNamespace = false;
            _tagOpen = true;
            _tagSerial++;
        }

        /// <summary>
        /// Packs up to three bytes into one number, lowest byte first.
        /// </summary>
        /// <param name="bytes">The bytes.</param>
        /// <returns>The packed bytes.</returns>
        internal static int PackCarry(ReadOnlySpan<byte> bytes)
        {
            var carry = 0;
            for (var i = 0; i < bytes.Length; i++)
            {
                carry |= bytes[i] << (8 * i);
            }

            return carry;
        }

        /// <summary>
        /// Returns the number of <c>]</c> characters that end the element text written so far, when they are the
        /// last thing written.
        /// </summary>
        /// <returns>The count, or 0 when anything else has been written since.</returns>
        /// <remarks>
        /// The count is kept with the output position it was true at. Any write moves the position, so nothing
        /// has to clear the count.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal int PendingBrackets()
        {
            return _bracketRun > 0 && _bracketEnd == _committed + _buffered ? _bracketRun : 0;
        }

        /// <summary>
        /// Leaves the element whose end was just written and goes back to the element that holds it.
        /// </summary>
        /// <param name="frame">The frame of the element that ended.</param>
        /// <remarks>
        /// The element that holds it had its start tag closed and was given content when this one started.
        /// The names the element put in the name buffer, its own and those of its attributes, are let go, so
        /// the buffer holds the names of the open elements and no more.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void PopFrame(in XmlWriterFrame frame)
        {
            PopNs(_depth);
            _depth--;
            _hasContent = true;
            _hasText = frame.ParentHasText;
            _namesLength = frame.NamesMark;
            _tagOpen = false;
        }

        /// <summary>
        /// Pops xmlns bindings owned by <paramref name="depth"/>.
        /// </summary>
        /// <param name="depth">The ending element depth.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void PopNs(int depth)
        {
            if (_nsCount > 0)
            {
                PopNsAt(depth);
            }
        }

        /// <summary>
        /// Pops xmlns bindings that belong to <paramref name="depth"/>, when any binding is in scope.
        /// </summary>
        /// <param name="depth">The ending element depth.</param>
        internal void PopNsAt(int depth)
        {
            while (_nsCount > 0 && NsAt(_nsCount - 1).Depth == depth)
            {
                _nsIndex?.Pop(_nsCount - 1);
                _nsCount--;
                _nsCacheMask = 0;
            }
        }

        /// <summary>
        /// Returns true when <paramref name="prefix"/> is already in scope.
        /// </summary>
        /// <param name="prefix">The prefix bytes.</param>
        /// <returns><see langword="true"/> if the prefix is bound.</returns>
        internal bool PrefixInUse(ReadOnlySpan<byte> prefix)
        {
            return LookupUri(prefix) is not null;
        }

        /// <summary>
        /// Records where the attributes of the start tag that is about to be written go when they are laid out
        /// a fixed number to a line.
        /// </summary>
        /// <param name="nameLength">The number of characters in the name of the element, with its prefix and colon.</param>
        /// <remarks>
        /// A line after the first starts with the white space that starts the line of the tag, and then one
        /// space for each character of the tag up to its first attribute: the <c>&lt;</c>, the name, and the
        /// space after it. Nothing is done unless <see cref="XmlAttributeStyle.PerLine"/> is set.
        /// </remarks>
        internal void PrepareAttributeLayout(int nameLength)
        {
            if (_attributesPerLine == 0)
            {
                return;
            }

            TrackLine();
            var length = _lineIndentLength + nameLength + 2;
            if (length > _tagIndent.Length)
            {
                _tagIndent = new byte[Math.Max(64, 2 * length)];
            }

            _lineIndent.AsSpan(0, _lineIndentLength).CopyTo(_tagIndent);
            _tagIndent.AsSpan(_lineIndentLength, nameLength + 2).Fill((byte)' ');
            _tagIndentLength = length;
        }

        /// <summary>
        /// Makes the writer ready for the start tag of a child element that gets no frame: checks the limits,
        /// closes the start tag of the element that holds it, and writes the indentation.
        /// </summary>
        /// <param name="openTag">The whole start tag, <c>&lt;name&gt;</c>.</param>
        /// <exception cref="XmlException">The name is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>, the element is deeper than <see cref="XmlWriterOptions.MaxDepth"/>, or no element is open.</exception>
        internal void PrepareLeaf(ReadOnlySpan<byte> openTag)
        {
            ThrowIfDisposed();
            if (_depth == 0)
            {
                throw XmlException.Create("A leaf element must be written inside an element.");
            }

            if (openTag.Length - 2 > _maxNameBytes)
            {
                ValidateNcName(openTag[1..^1]);
            }

            if (_inAttribute)
            {
                WriteEndAttribute();
            }

            if (_depth + 1 > _maxDepth)
            {
                throw XmlException.Create($"{nameof(XmlWriterOptions.MaxDepth)} exceeded ({_maxDepth}).");
            }

            CloseStartTag();
            _hasContent = true;
            WriteElementIndent(_depth);
        }

        /// <summary>
        /// Pushes the frame of an element whose name is given as UTF-8, and keeps the name in the name buffer.
        /// </summary>
        /// <param name="local">The local name; empty for an element that is ended at once and never named again.</param>
        /// <param name="prefix">The prefix; empty for none.</param>
        /// <remarks>
        /// The frame is built in its slot. Passing a whole frame and storing it copies a struct that holds
        /// references, which goes through the collector's block move on every start tag.
        /// </remarks>
        internal void PushFrame(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix)
        {
            ref var frame = ref NextFrame();
            frame = default;
            frame.NamesMark = _namesLength;
            frame.Local = AppendName(local);
            frame.Prefix = AppendName(prefix);
            frame.ParentHasText = _hasText;
            OpenTag();
        }

        /// <summary>
        /// Pushes an xmlns binding.
        /// </summary>
        /// <param name="depth">The owning depth.</param>
        /// <param name="prefix">The prefix bytes.</param>
        /// <param name="uri">The URI bytes.</param>
        /// <remarks>
        /// A popped slot keeps its arrays. Documents declare the same namespaces over and over (sibling
        /// elements, or the next document after <see cref="Reset()"/>), so a push whose bytes match the
        /// slot's previous occupant reuses those arrays instead of allocating new ones.
        /// </remarks>
        internal void PushNs(int depth, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> uri)
        {
            if (_nsHeap is null)
            {
                _nsHeap = new XmlWriterNsBinding[8];
                _nsUsedBy = new int[8];
            }
            else if (_nsCount == _nsHeap.Length)
            {
                Array.Resize(ref _nsHeap, _nsHeap.Length * 2);
                Array.Resize(ref _nsUsedBy, _nsHeap.Length);
            }

            _nsUsedBy[_nsCount] = 0;
            var stale = _nsHeap[_nsCount];
            var ownedPrefix = stale.Prefix is { } stalePrefix && prefix.SequenceEqual(stalePrefix) ? stalePrefix : InternNamespaceBytes(prefix);
            var ownedUri = stale.Uri is { } staleUri && uri.SequenceEqual(staleUri) ? staleUri : InternNamespaceBytes(uri);
            _nsHeap[_nsCount] = new XmlWriterNsBinding(depth, ownedPrefix, ownedUri);
            _nsCount++;
            _nsCacheMask = 0;
            if (_nsIndex is not null)
            {
                _nsIndex.Push(_nsHeap.AsSpan(0, _nsCount));
            }
            else if (_nsCount == NamespaceIndexThreshold)
            {
                // Built once for the writer and kept, emptied, by Reset.
                _nsIndex = new XmlWriterNamespaceIndex(_nsHeap.AsSpan(0, _nsCount));
            }
        }

        /// <summary>
        /// Finishes the start tag of an element with no prefix, in no stated namespace, whose name
        /// <see cref="TryStoreShortName(ReadOnlySpan{char})"/> has just checked and put in the name buffer,
        /// and whose <c>&lt;</c> and name have just been written.
        /// </summary>
        /// <param name="length">The length of the name in bytes.</param>
        /// <param name="empty">Whether the element is ended at once.</param>
        /// <remarks>
        /// The name stays where it is in the name buffer and becomes the name of the element's frame, so the
        /// end tag is a copy of bytes and the frame holds no reference. The start tag is written from the
        /// caller's name and not from the name buffer: reading back bytes that were stored a moment ago is slow.
        /// </remarks>
        internal void PushStoredFrame(int length, bool empty)
        {
            _seenRoot = true;
            if (empty && _options.EmptyElementStyle is not XmlEmptyElementStyle.StartAndEndTag)
            {
                WriteSelfClose();
                return;
            }

            ref var frame = ref NextFrame();
            frame.NamesMark = _namesLength;
            frame.Local = XmlWriterName.From(_namesLength, length);
            frame.Prefix = default;
            frame.ParentHasText = _hasText;
            _namesLength += length;
            OpenTag();
            _depth++;
            if (empty)
            {
                // The end tag needs the name, so the element is started and ended as any other is.
                WriteEndElement();
            }
        }

        /// <summary>
        /// Reads the value of a declaration written as an attribute as a reader reads the attribute: references replaced
        /// and white space normalized.
        /// </summary>
        /// <param name="buffer">The value as the value methods wrote it, escaped as attribute text. The result is appended to it.</param>
        /// <returns>The value, in <paramref name="buffer"/> after the escaped text.</returns>
        /// <exception cref="XmlException">The value is not well formed attribute text, which only a raw value written without validation can make.</exception>
        internal ReadOnlySpan<byte> ReadDeclarationValue(Serialization.XmlPooledBufferWriter buffer)
        {
            var escapedLength = buffer.WrittenSpan.Length;
            var document = _rawDocument ??= new Serialization.XmlPooledBufferWriter();
            document.Rent(escapedLength + 32);
            try
            {
                if (_version is XmlVersion.Version11)
                {
                    document.Write("<?xml version=\"1.1\"?>"u8);
                }

                document.Write("<r a=\""u8);
                document.Write(buffer.WrittenSpan);
                document.Write("\"/>"u8);
                var reader = new Utf8XmlReader(document.WrittenSpan, new XmlReaderOptions { MaxTextByteCount = int.MaxValue });
                reader.Read();
                if (reader.TokenType is XmlTokenType.XmlDeclaration)
                {
                    reader.Read();
                }

                reader.MoveToNextAttribute();
                buffer.Write(reader.ValueSpan);
            }
            catch (XmlException ex)
            {
                throw XmlException.Create("The namespace declaration is not well formed: " + ex.Message, ex);
            }
            finally
            {
                document.Return();
            }

            return buffer.WrittenSpan[escapedLength..];
        }

        /// <summary>
        /// Validates a namespace declaration for the open start tag and puts it in scope without writing it.
        /// </summary>
        /// <param name="prefix">The prefix, or empty for the default namespace.</param>
        /// <param name="ns">The namespace URI. Empty undeclares.</param>
        /// <remarks>
        /// The DOM registers every declaration of a start tag first, then writes the tag's attributes in
        /// document order with <see cref="WriteRegisteredNamespace"/>. A prefixed attribute that precedes
        /// its own declaration (<c>&lt;e p:a="1" xmlns:p="u"/&gt;</c>) then finds the prefix bound instead
        /// of triggering a second, automatic declaration.
        /// </remarks>
        internal void RegisterNamespace(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns)
        {
            ThrowIfDisposed();
            RequireOpenTag();
            if (!_options.SkipValidation)
            {
                RequireUnusedPrefix(prefix, ns);
            }

            if (prefix.IsEmpty)
            {
                if (!_options.SkipValidation && Utf8XmlReader.IsReservedNamespace(ns))
                {
                    throw XmlException.Create("The xml and xmlns namespaces cannot be declared as the default namespace.");
                }

                PushNs(_depth, [], ns);
                return;
            }

            RegisterPrefixedNamespace(prefix, ns);
        }

        /// <summary>
        /// Validates an <c>xmlns:prefix</c> declaration and puts it in scope.
        /// </summary>
        /// <param name="utf8Prefix">The prefix.</param>
        /// <param name="utf8NamespaceUri">The namespace URI.</param>
        internal void RegisterPrefixedNamespace(ReadOnlySpan<byte> utf8Prefix, ReadOnlySpan<byte> utf8NamespaceUri)
        {
            ValidateNcName(utf8Prefix);
            if (!_options.SkipValidation && utf8NamespaceUri.IsEmpty && _version is XmlVersion.Version10)
            {
                throw XmlException.Create("Prefix undeclaration is not allowed in XML 1.0.");
            }

            if (!_options.SkipValidation && utf8Prefix.SequenceEqual("xml"u8) && !utf8NamespaceUri.SequenceEqual(XmlUtf8.Xml))
            {
                throw XmlException.Create("The xml prefix cannot be rebound.");
            }

            if (!_options.SkipValidation && utf8Prefix.SequenceEqual("xmlns"u8))
            {
                throw XmlException.Create("The xmlns prefix cannot be declared.");
            }

            if (!_options.SkipValidation
                && !utf8Prefix.SequenceEqual("xml"u8)
                && Utf8XmlReader.IsReservedNamespace(utf8NamespaceUri))
            {
                throw XmlException.Create("The xml and xmlns namespaces cannot be bound to another prefix.");
            }

            PushNs(_depth, utf8Prefix, utf8NamespaceUri);
        }

        /// <summary>
        /// Drops a namespace declaration written as an attribute that is still open, and gives the destination back.
        /// </summary>
        /// <remarks>
        /// <see cref="Reset()"/> and <see cref="Dispose"/> call this: the declaration was never written, so nothing collected
        /// for it reaches the output.
        /// </remarks>
        internal void ReleaseDeclarationAttribute()
        {
            if (_declarationPrefix is null)
            {
                return;
            }

            RestoreHeldOutput();
            _declarationBuffer!.Return();
        }

        /// <summary>
        /// Records an attribute key and throws when <c>{local, ns}</c> is already on the start tag.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="ns">The namespace, as <see cref="AttributeNamespaceName"/> names it.</param>
        /// <remarks>
        /// A start tag with fewer than <see cref="AttributeIndexThreshold"/> attributes is searched. Past that the
        /// attribute is looked up in a hash table of the tag's attributes by local name and namespace
        /// (<see cref="RememberIndexedAttribute"/>), so a tag with many attributes costs work in proportion to them, not to
        /// their square. Either way namespaces are compared through their bindings (<see cref="AttributeNamespacesEqual"/>),
        /// so a long URI is not read for each pair of attributes that share a local name.
        /// </remarks>
        internal void RememberAttribute(ReadOnlySpan<byte> local, XmlWriterName ns)
        {
            if (_attributeCount >= AttributeIndexThreshold)
            {
                RememberIndexedAttribute(local, ns);
                return;
            }

            var attributes = _attributes.AsSpan(0, 2 * _attributeCount);
            for (var i = 0; i < attributes.Length; i += 2)
            {
                if (NameSpan(attributes[i]).SequenceEqual(local) && AttributeNamespacesEqual(attributes[i + 1], ns))
                {
                    throw XmlException.Create("Duplicate attribute.");
                }
            }
        }

        /// <summary>
        /// Throws when <c>{local, ns}</c> is in the hash table of the open start tag's attributes, and adds it as the
        /// attribute about to be stored.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="ns">The namespace, as <see cref="AttributeNamespaceName"/> names it.</param>
        /// <remarks>
        /// The table is filled again from the stored attributes when it does not hold exactly the tag's attributes so
        /// far: on the first attribute past <see cref="AttributeIndexThreshold"/>, when it is half full, and after an
        /// attribute it took was not stored. The hash combines the <see cref="XmlNameHash"/> of the local name with the hash
        /// of the namespace that its binding took once (<see cref="AttributeNamespaceHash"/>).
        /// </remarks>
        internal void RememberIndexedAttribute(ReadOnlySpan<byte> local, XmlWriterName ns)
        {
            var count = _attributeCount;
            if (_attributeIndexed != count || 2 * (count + 1) > _attributeTable.Length)
            {
                var size = (int)BitOperations.RoundUpToPowerOf2((uint)Math.Max(4 * (count + 1), 64));
                if (size > _attributeTable.Length)
                {
                    _attributeTable = new int[size];
                }
                else
                {
                    _attributeTable.AsSpan().Clear();
                }

                for (var i = 0; i < count; i++)
                {
                    var stored = HashCode.Combine(XmlNameHash.Compute(NameSpan(_attributes[2 * i])), AttributeNamespaceHash(_attributes[(2 * i) + 1]));
                    var free = stored & (_attributeTable.Length - 1);
                    while (_attributeTable[free] != 0)
                    {
                        free = (free + 1) & (_attributeTable.Length - 1);
                    }

                    _attributeTable[free] = i + 1;
                }
            }

            var hash = HashCode.Combine(XmlNameHash.Compute(local), AttributeNamespaceHash(ns));
            var mask = _attributeTable.Length - 1;
            var place = hash & mask;
            while (_attributeTable[place] != 0)
            {
                var other = _attributeTable[place] - 1;
                if (NameSpan(_attributes[2 * other]).SequenceEqual(local) && AttributeNamespacesEqual(_attributes[(2 * other) + 1], ns))
                {
                    throw XmlException.Create("Duplicate attribute.");
                }

                place = (place + 1) & mask;
            }

            _attributeTable[place] = count + 1;
            _attributeIndexed = count + 1;
        }

        /// <summary>
        /// Throws if attributes are not allowed.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RequireOpenTag()
        {
            // Every attribute, namespace declaration and nil marker starts here, so this is also where a
            // disposed writer and an open segmented value are caught for the paths that write names directly.
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_segment is not XmlWriterSegment.None)
            {
                ThrowSegmentOpen();
            }

            if (!_tagOpen || _inAttribute)
            {
                throw XmlException.Create("Attributes must be written on an open start tag.");
            }
        }

        /// <summary>
        /// Throws when a declaration of <paramref name="prefix"/> on the open start tag would change the namespace of a name
        /// that the tag has already written with the binding it inherited.
        /// </summary>
        /// <param name="prefix">The prefix being declared, or empty for the default namespace.</param>
        /// <param name="ns">The namespace URI it is being bound to. Empty undeclares.</param>
        /// <exception cref="XmlException">The tag's element or one of its attributes already uses the prefix for another namespace.</exception>
        /// <remarks>
        /// A declaration applies to the whole start tag, including the names written before it (Namespaces in XML,
        /// section 6.1), so a later declaration would silently move them. Binding the prefix to the namespace it already
        /// has changes nothing and is allowed. A binding declared on the tag itself is not inherited: declaring its prefix
        /// again is a duplicate attribute, reported as one.
        /// </remarks>
        internal void RequireUnusedPrefix(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns)
        {
            var index = FindBinding(prefix);
            if (index < 0)
            {
                if (prefix.IsEmpty && _tagInNoNamespace && !ns.IsEmpty)
                {
                    throw XmlException.Create("A namespace declaration cannot change the default namespace that this start tag already uses.");
                }

                return;
            }

            var binding = NsAt(index);
            if (binding.Depth < _depth && _nsUsedBy[index] == _tagSerial && !ns.SequenceEqual(binding.Uri))
            {
                throw XmlException.Create(prefix.IsEmpty
                    ? "A namespace declaration cannot change the default namespace that this start tag already uses."
                    : "A namespace declaration cannot rebind a prefix that this start tag already uses.");
            }
        }

        /// <summary>
        /// Gives the destination back after a namespace declaration written as an attribute has been collected, and closes
        /// the attribute.
        /// </summary>
        internal void RestoreHeldOutput()
        {
            SwapHeldOutput();
            _heldBufferWriter = null;
            _heldMemory = default;
            _heldStream = null;
            _declarationPrefix = null;
            _inAttribute = false;
        }

        /// <summary>
        /// Returns the pending buffer to <see cref="ArrayPool{T}"/>.
        /// </summary>
        internal void ReturnBuffer()
        {
            if (_buffer.Length > 0)
            {
                ArrayPool<byte>.Shared.Return(_buffer);
                _buffer = [];
            }

            _memory = default;
            _buffered = 0;
            if (_names.Length > 0)
            {
                ArrayPool<byte>.Shared.Return(_names);
                _names = [];
                _namesLength = 0;
            }
        }

        /// <summary>
        /// Stores an attribute key at the current count and increments.
        /// </summary>
        /// <param name="storedLocal">The stored local name.</param>
        /// <param name="storedNs">The stored namespace URI.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void StoreAttribute(XmlWriterName storedLocal, XmlWriterName storedNs)
        {
            var index = 2 * _attributeCount;
            if (index == _attributes.Length)
            {
                Array.Resize(ref _attributes, 2 * index);
            }

            _attributes[index] = storedLocal;
            _attributes[index + 1] = storedNs;
            IncrementAttributeCount();
        }

        /// <summary>
        /// Exchanges the destination with the one held aside: the output and <see cref="_declarationBuffer"/>, while a namespace
        /// declaration written as an attribute is open.
        /// </summary>
        /// <remarks>
        /// Everything that writes goes through <see cref="_memory"/>, <see cref="_buffered"/> and the destination, so while
        /// they are exchanged the value methods write the declaration's value, escaped as they always escape it, where it can
        /// be read back, however it is written and whenever the buffer is handed on.
        /// </remarks>
        internal void SwapHeldOutput()
        {
            (_bufferWriter, _heldBufferWriter) = (_heldBufferWriter, _bufferWriter);
            (_stream, _heldStream) = (_heldStream, _stream);
            (_memory, _heldMemory) = (_heldMemory, _memory);
            (_buffered, _heldBuffered) = (_heldBuffered, _buffered);
            (_committed, _heldCommitted) = (_heldCommitted, _committed);
            (_lineScanned, _heldLineScanned) = (_heldLineScanned, _lineScanned);
        }

        /// <summary>
        /// Throws if the writer has been disposed, or if a value is part way through being written in segments.
        /// </summary>
        /// <exception cref="ObjectDisposedException">The writer has been disposed.</exception>
        /// <exception cref="XmlException">A segmented value is open, and this call is not its next segment.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_segment is not XmlWriterSegment.None)
            {
                ThrowSegmentOpen();
            }
        }

        /// <summary>
        /// Throws for a write that is not the next segment of the value being written in segments.
        /// </summary>
        /// <exception cref="XmlException">Always.</exception>
        [DoesNotReturn]
        internal static void ThrowSegmentOpen()
        {
            throw XmlException.Create("A value is being written in segments. Write its final segment before anything else.");
        }

        /// <summary>
        /// Stores the attribute key at the current count, then increments.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="ns">The namespace, as <see cref="AttributeNamespaceName"/> names it.</param>
        internal void TrackAttribute(ReadOnlySpan<byte> local, XmlWriterName ns)
        {
            if (!_options.SkipValidation)
            {
                RememberAttribute(local, ns);
            }

            StoreAttribute(AppendName(local), ns);
        }

        /// <summary>
        /// Records an attribute in no namespace from a UTF-16 name without a UTF-8 transcode when the name is ASCII.
        /// </summary>
        /// <param name="local">The local name.</param>
        internal void TrackAttributeChars(ReadOnlySpan<char> local)
        {
            var storedLocal = AppendNameFromChars(local);
            if (!_options.SkipValidation)
            {
                RememberAttribute(NameSpan(storedLocal), default);
            }

            StoreAttribute(storedLocal, default);
        }

        /// <summary>
        /// Records a namespace declaration on the open start tag as the attribute it is, so a second declaration of the same
        /// prefix is a duplicate attribute, and the declaration counts toward <see cref="XmlWriterOptions.MaxAttributeCount"/>.
        /// </summary>
        /// <param name="prefix">The prefix declared, or empty for the default namespace.</param>
        internal void TrackDeclaration(ReadOnlySpan<byte> prefix)
        {
            TrackAttribute(prefix.IsEmpty ? "xmlns"u8 : prefix, XmlWriterName.From(XmlnsNamespace, XmlUtf8.Xmlns.Length));
        }

        /// <summary>
        /// Reads what is in the buffer before it is handed on, as <see cref="TrackLine"/> does, and starts
        /// again at the start of the buffer.
        /// </summary>
        internal void TrackFlushedLine()
        {
            TrackLine();
            _lineScanned = 0;
        }

        /// <summary>
        /// Reads what was written since the last call, to keep the white space that starts the current line.
        /// </summary>
        /// <remarks>
        /// The output may have left the buffer by the time a start tag needs the white space, so it is read as
        /// it goes: before each start tag, and before the buffer is handed on. Nothing is done unless
        /// <see cref="XmlAttributeStyle.PerLine"/> is set.
        /// </remarks>
        internal void TrackLine()
        {
            if (_attributesPerLine == 0)
            {
                return;
            }

            var written = _memory.Span[_lineScanned.._buffered];
            _lineScanned = _buffered;
            var lineEnd = written.LastIndexOf((byte)'\n');
            if (lineEnd >= 0)
            {
                _lineIndentLength = 0;
                _lineOpen = true;
                written = written[(lineEnd + 1)..];
            }

            if (!_lineOpen)
            {
                return;
            }

            var white = written.IndexOfAnyExcept((byte)' ', (byte)'\t');
            if (white < 0)
            {
                white = written.Length;
            }
            else
            {
                _lineOpen = false;
            }

            if (_lineIndentLength + white > _lineIndent.Length)
            {
                Array.Resize(ref _lineIndent, Math.Max(64, 2 * (_lineIndentLength + white)));
            }

            written[..white].CopyTo(_lineIndent.AsSpan(_lineIndentLength));
            _lineIndentLength += white;
        }

        /// <summary>
        /// Encodes <paramref name="value"/> as UTF-8 into <paramref name="destination"/>.
        /// </summary>
        /// <param name="value">The characters.</param>
        /// <param name="destination">Room for the whole of <paramref name="value"/> in UTF-8.</param>
        /// <returns>The number of bytes written.</returns>
        /// <exception cref="XmlException"><paramref name="value"/> holds half of a surrogate pair.</exception>
        /// <remarks>
        /// Half a surrogate pair is not a character. An encoder would put U+FFFD in its place, and the
        /// document would then read back as text the caller never wrote.
        /// </remarks>
        internal static int Transcode(ReadOnlySpan<char> value, Span<byte> destination)
        {
            if (Utf8.FromUtf16(value, destination, out _, out var written, replaceInvalidSequences: false) is not OperationStatus.Done)
            {
                throw XmlException.Create("The text contains half of a surrogate pair.");
            }

            return written;
        }

        /// <summary>
        /// Decodes one UTF-8 rune from <paramref name="span"/> at <paramref name="index"/>.
        /// </summary>
        /// <param name="span">The UTF-8 bytes.</param>
        /// <param name="index">The byte index, advanced on success.</param>
        /// <param name="cp">The code point.</param>
        /// <returns><see langword="true"/> if a rune was decoded.</returns>
        internal static bool TryReadRune(ReadOnlySpan<byte> span, ref int index, out int cp)
        {
            cp = 0;
            if (index >= span.Length)
            {
                return false;
            }

            var b = span[index];
            if (b < 0x80)
            {
                cp = b;
                index++;
                return true;
            }

            var status = Rune.DecodeFromUtf8(span[index..], out var rune, out var consumed);
            if (status is not OperationStatus.Done)
            {
                return false;
            }

            cp = rune.Value;
            index += consumed;
            return true;
        }

        /// <summary>
        /// Puts <paramref name="name"/> at the end of the name buffer as UTF-8, without making it part of the
        /// buffer yet, when it is a short ASCII NCName.
        /// </summary>
        /// <param name="name">The name.</param>
        /// <returns>
        /// <see langword="true"/> if the name is valid and its bytes are in the name buffer from
        /// <c>_namesLength</c>; <see langword="false"/> if the name has to take the general path.
        /// </returns>
        internal bool TryStoreShortName(ReadOnlySpan<char> name)
        {
            EnsureNameStore(name.Length);
            return XmlChars.TryCopyShortAsciiNcName(name, _names.AsSpan(_namesLength), Math.Min(_maxNameBytes, XmlChars.ShortNameLength));
        }

        /// <summary>
        /// Puts <paramref name="name"/> at the end of the name buffer, without making it part of the buffer
        /// yet, when it is a short ASCII NCName.
        /// </summary>
        /// <param name="name">The UTF-8 name.</param>
        /// <returns>
        /// <see langword="true"/> if the name is valid and its bytes are in the name buffer from
        /// <c>_namesLength</c>; <see langword="false"/> if the name has to take the general path.
        /// </returns>
        internal bool TryStoreShortName(ReadOnlySpan<byte> name)
        {
            if (!XmlChars.IsShortAsciiNcName(name, Math.Min(_maxNameBytes, XmlChars.ShortNameLength)))
            {
                return false;
            }

            EnsureNameStore(name.Length);
            name.CopyTo(_names.AsSpan(_namesLength));
            return true;
        }

        /// <summary>
        /// Writes what comes before the value of an unprefixed attribute in no namespace, when its name is a
        /// short ASCII NCName: the separator, the name, and <c>="</c>. The bytes are not counted as written.
        /// </summary>
        /// <param name="name">The attribute name.</param>
        /// <param name="valueRoom">The number of bytes to keep free after what is written.</param>
        /// <param name="destination">The output at the place the next byte goes.</param>
        /// <returns>
        /// The number of bytes written to <paramref name="destination"/>, which the caller adds to
        /// <c>_buffered</c> with what it writes after them; or 0 when the name has to take the general path,
        /// in which case nothing was recorded.
        /// </returns>
        /// <exception cref="XmlException">The element already has an attribute with this name, or already has <see cref="XmlWriterOptions.MaxAttributeCount"/> attributes.</exception>
        /// <remarks>
        /// The name is checked as it is copied into the output, and recorded from there, so it is read once.
        /// Nothing counts as written until the caller says so, so a name that is refused leaves no trace.
        /// </remarks>
        internal int TryWriteAttributeHead(ReadOnlySpan<char> name, int valueRoom, out Span<byte> destination)
        {
            var separator = _attributesPerLine == 0 || _attributeCount == 0 || _attributeCount % _attributesPerLine != 0
                ? " "u8
                : _tagIndent.AsSpan(0, _tagIndentLength);
            var position = separator.Length;
            if (position != 1)
            {
                // The attribute starts a line: a line break, then the indentation that was worked out for the tag.
                position += NewLineUtf8().Length;
            }

            Ensure(position + name.Length + 2 + valueRoom);
            EnsureNameStore(name.Length);
            destination = _memory.Span[_buffered..];
            if (!XmlChars.TryCopyShortAsciiNcName(name, destination[position..], _names.AsSpan(_namesLength), Math.Min(_maxNameBytes, XmlChars.ShortNameLength)))
            {
                return 0;
            }

            var stored = XmlWriterName.From(_namesLength, name.Length);
            if (!_options.SkipValidation)
            {
                RememberAttribute(NameSpan(stored), default);
            }

            StoreAttribute(stored, default);
            _namesLength += name.Length;
            if (position == 1)
            {
                destination[0] = (byte)' ';
            }
            else
            {
                var newLine = NewLineUtf8();
                newLine.CopyTo(destination);
                separator.CopyTo(destination[newLine.Length..]);
            }

            position += name.Length;
            destination[position] = (byte)'=';
            destination[position + 1] = (byte)'"';
            return position + 2;
        }

        /// <summary>
        /// Writes an element with no prefix, in no stated namespace, whose content is text that needs no
        /// escaping, when the name and the text allow it to be written in one step.
        /// </summary>
        /// <param name="localName">The local name.</param>
        /// <param name="value">The text.</param>
        /// <returns>
        /// <see langword="true"/> if the element was written; <see langword="false"/> if the name is not a
        /// short ASCII NCName or the text holds a character that is not plain ASCII, in which case nothing
        /// has been written.
        /// </returns>
        internal bool TryWriteElementText(ReadOnlySpan<char> localName, ReadOnlySpan<char> value)
        {
            if (IndexOfEscapedText(value) >= 0)
            {
                return false;
            }

            var destination = BeginElementValue(localName, value.Length);
            if (destination.IsEmpty)
            {
                return false;
            }

            XmlChars.NarrowAscii(value, destination);
            EndElementValue(localName, destination, value.Length);
            return true;
        }

        /// <summary>
        /// Writes an element with no prefix, in no stated namespace, whose content is text that needs no
        /// escaping, when the name and the text allow it to be written in one step.
        /// </summary>
        /// <param name="localName">The UTF-8 local name.</param>
        /// <param name="value">The text.</param>
        /// <returns>
        /// <see langword="true"/> if the element was written; <see langword="false"/> if the name is not a
        /// short ASCII NCName or the text holds a character that is not plain ASCII, in which case nothing
        /// has been written.
        /// </returns>
        internal bool TryWriteElementText(ReadOnlySpan<byte> localName, ReadOnlySpan<char> value)
        {
            if (IndexOfEscapedText(value) >= 0)
            {
                return false;
            }

            var destination = BeginElementValue(localName, value.Length);
            if (destination.IsEmpty)
            {
                return false;
            }

            XmlChars.NarrowAscii(value, destination);
            EndElementValue(localName, destination, value.Length);
            return true;
        }

        /// <summary>
        /// Writes text that is copied as it is but for its line feeds, each of which is written as CR LF.
        /// </summary>
        /// <param name="utf8">The text.</param>
        /// <returns>
        /// <see langword="false"/>, with nothing written, when the text holds anything else that is not copied
        /// as it is.
        /// </returns>
        /// <remarks>
        /// Short text is looked at once, a byte at a time, which costs less than the searches a long text is
        /// worth. For long text, room for all of it is taken once and the runs between the line feeds are
        /// copied one after another.
        /// </remarks>
        internal bool TryWriteLinesAsCrLf(ReadOnlySpan<byte> utf8)
        {
            Span<byte> destination;
            var written = 0;
            if (utf8.Length <= 32)
            {
                Ensure(utf8.Length * 2);
                destination = _memory.Span[_buffered..];
                foreach (var value in utf8)
                {
                    if (value is (byte)'\n')
                    {
                        destination[written++] = (byte)'\r';
                        destination[written++] = (byte)'\n';
                    }
                    else if (XmlChars.AsciiTextWriteChars.Contains(value))
                    {
                        destination[written++] = value;
                    }
                    else
                    {
                        return false;
                    }
                }

                _buffered += written;
                return true;
            }

            if (utf8.IndexOfAnyExcept(XmlChars.AsciiTextWriteChars) >= 0)
            {
                return false;
            }

            Ensure(utf8.Length + utf8.Count((byte)'\n'));
            destination = _memory.Span[_buffered..];
            while (true)
            {
                var lineFeed = utf8.IndexOf((byte)'\n');
                if (lineFeed < 0)
                {
                    break;
                }

                utf8[..lineFeed].CopyTo(destination[written..]);
                written += lineFeed;
                destination[written++] = (byte)'\r';
                destination[written++] = (byte)'\n';
                utf8 = utf8[(lineFeed + 1)..];
            }

            utf8.CopyTo(destination[written..]);
            _buffered += written + utf8.Length;
            return true;
        }

        /// <summary>
        /// Writes an attribute in no namespace, from a name built ahead of time, when its value is plain ASCII
        /// that needs no escaping.
        /// </summary>
        /// <param name="local">The attribute name, an NCName that was checked when <paramref name="head"/> was built.</param>
        /// <param name="head">Everything up to the value: a space, the name, <c>="</c>.</param>
        /// <param name="value">The value.</param>
        /// <returns>
        /// <see langword="true"/> if the attribute was written; <see langword="false"/> if the value holds a
        /// character that has to be escaped or is not ASCII, in which case nothing has been written.
        /// </returns>
        /// <exception cref="XmlException">No start tag is open, the name is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>, or the element already has an attribute with this name.</exception>
        internal bool TryWritePlainAttribute(ReadOnlySpan<byte> local, ReadOnlySpan<byte> head, ReadOnlySpan<char> value)
        {
            if (value.IndexOfAnyExcept(XmlChars.PlainAttributeChars) >= 0)
            {
                return false;
            }

            var destination = BeginAttribute(local, head, value.Length);
            XmlChars.NarrowAscii(value, destination);
            EndAttribute(destination, value.Length);
            return true;
        }

        /// <summary>
        /// Writes a child element that holds text and has no attributes, from tags built ahead of time, when
        /// the text is plain ASCII that needs no escaping.
        /// </summary>
        /// <param name="openTag">The whole start tag, <c>&lt;name&gt;</c>.</param>
        /// <param name="closeTag">The whole end tag, <c>&lt;/name&gt;</c>.</param>
        /// <param name="value">The text.</param>
        /// <returns>
        /// <see langword="true"/> if the element was written; <see langword="false"/> if the text holds a
        /// character that has to be escaped or is not ASCII, in which case nothing has been written.
        /// </returns>
        /// <exception cref="XmlException">The name is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>, the element is deeper than <see cref="XmlWriterOptions.MaxDepth"/>, or no element is open.</exception>
        internal bool TryWritePlainLeaf(ReadOnlySpan<byte> openTag, ReadOnlySpan<byte> closeTag, ReadOnlySpan<char> value)
        {
            if (IndexOfEscapedText(value) >= 0)
            {
                return false;
            }

            var destination = BeginLeaf(openTag, value.Length + closeTag.Length);
            XmlChars.NarrowAscii(value, destination);
            EndLeaf(destination, value.Length, closeTag);
            return true;
        }

        /// <summary>
        /// Checks the characters of a comment, CDATA section, or processing instruction payload.
        /// </summary>
        /// <param name="utf8">The payload.</param>
        /// <exception cref="XmlException">
        /// The payload is not valid UTF-8, holds a character outside the Char production of the output version,
        /// or holds an XML 1.1 RestrictedChar.
        /// </exception>
        /// <remarks>
        /// Character references are not recognized in these constructs, so a character that cannot appear
        /// literally cannot be written at all. Element text and attribute values escape it instead.
        /// </remarks>
        internal void ValidateContentChars(ReadOnlySpan<byte> utf8)
        {
            if (_options.SkipValidation || utf8.IndexOfAnyExcept(XmlChars.AsciiContentChars) < 0)
            {
                return;
            }

            var i = 0;
            while (i < utf8.Length)
            {
                if (!TryReadRune(utf8, ref i, out var cp))
                {
                    throw XmlException.Create("Invalid UTF-8 in XML content.");
                }

                var legal = _version is XmlVersion.Version11
                    ? XmlChars.IsXml11Char(cp) && !XmlChars.IsXml11RestrictedChar(cp)
                    : XmlChars.IsXml10Char(cp);
                if (!legal)
                {
                    throw XmlException.Create("Illegal character in a comment, CDATA section, or processing instruction.");
                }
            }
        }

        /// <summary>
        /// Rejects the <c>xmlns</c> prefix on an element name.
        /// </summary>
        /// <param name="prefix">The UTF-8 element prefix.</param>
        /// <exception cref="XmlException">The prefix is <c>xmlns</c> (Namespaces in XML, section 3: element names must not use it).</exception>
        internal void ValidateElementPrefix(ReadOnlySpan<byte> prefix)
        {
            if (!_options.SkipValidation && prefix.SequenceEqual(XmlUtf8.XmlnsPrefix))
            {
                throw XmlException.Create("Element names must not use the xmlns prefix.");
            }
        }

        /// <summary>
        /// Validates <paramref name="name"/> as an XML Name.
        /// </summary>
        /// <param name="name">The UTF-8 name.</param>
        internal void ValidateName(ReadOnlySpan<byte> name)
        {
            if (_options.SkipValidation)
            {
                return;
            }

            if (name.IsEmpty)
            {
                throw XmlException.Create("Name is empty.");
            }

            if (name.Length > _maxNameBytes)
            {
                throw XmlException.Create($"{nameof(XmlWriterOptions.MaxNameByteCount)} exceeded ({_maxNameBytes}).");
            }

            if (XmlChars.IsAsciiNameStart(name[0]) && name[0] is not (byte)':' && name.IndexOfAnyExcept(XmlChars.AsciiNcNameChars) < 0)
            {
                return;
            }

            var i = 0;
            if (!TryReadRune(name, ref i, out var cp) || !XmlChars.IsNameStartChar(cp, _version))
            {
                throw XmlException.Create("Invalid XML name.");
            }

            while (i < name.Length)
            {
                if (!TryReadRune(name, ref i, out cp) || !XmlChars.IsNameChar(cp, _version))
                {
                    throw XmlException.Create("Invalid XML name.");
                }
            }
        }

        /// <summary>
        /// Validates <paramref name="name"/> as an NCName (a Name with no colon).
        /// </summary>
        /// <param name="name">The UTF-8 name.</param>
        internal void ValidateNcName(ReadOnlySpan<byte> name)
        {
            if (XmlChars.IsShortAsciiNcName(name, Math.Min(_maxNameBytes, 16)))
            {
                return;
            }

            ValidateName(name);
            if (!_options.SkipValidation && name.IndexOf((byte)':') >= 0)
            {
                throw XmlException.Create("Invalid XML name.");
            }
        }

        /// <summary>
        /// Validates a UTF-16 NCName. ASCII names use the same start/NcName checks as BCL <c>CheckNCName</c>.
        /// </summary>
        /// <param name="name">The name characters.</param>
        internal void ValidateNcNameChars(ReadOnlySpan<char> name)
        {
            if (_options.SkipValidation)
            {
                return;
            }

            if (name.IsEmpty)
            {
                throw XmlException.Create("Name is empty.");
            }

            if (Ascii.IsValid(name))
            {
                if (name.Length > _maxNameBytes)
                {
                    throw XmlException.Create($"{nameof(XmlWriterOptions.MaxNameByteCount)} exceeded ({_maxNameBytes}).");
                }

                var start = (byte)name[0];
                if (!XmlChars.IsAsciiNameStart(start) || start is (byte)':')
                {
                    throw XmlException.Create("Invalid XML name.");
                }

                for (var i = 1; i < name.Length; i++)
                {
                    if (!XmlChars.IsAsciiNcNameChar((byte)name[i]))
                    {
                        throw XmlException.Create("Invalid XML name.");
                    }
                }

                return;
            }

            var utf8 = EncodeUtf8(name, stackalloc byte[256], out var heap);
            ValidateNcName(utf8);
            _ = heap;
        }

        /// <summary>
        /// Checks that raw input is well formed in the place it is about to be written.
        /// </summary>
        /// <param name="utf8Xml">The raw input.</param>
        /// <exception cref="XmlException">The document would not be well formed with the input in it.</exception>
        /// <remarks>
        /// The input is read, with the reader this library has, inside the smallest document that puts it in
        /// the same place: the element that is open, with the namespace declarations in scope; an attribute of
        /// an element; or nothing at all at the document level. The reader's limits are lifted, because the
        /// question is whether the input is XML, not how large it is.
        /// </remarks>
        internal void ValidateRawValue(ReadOnlySpan<byte> utf8Xml)
        {
            // The document the input is read in is built in an array from the pool. The writer keeps the object
            // that holds the array, so a second raw value allocates nothing.
            var document = _rawDocument ??= new Serialization.XmlPooledBufferWriter();
            document.Rent(utf8Xml.Length + 128);
            try
            {
                ValidateRawValue(utf8Xml, document);
            }
            finally
            {
                document.Return();
            }
        }

        /// <summary>
        /// Checks that raw input is well formed in the place it is about to be written, building the document it
        /// is read in into <paramref name="document"/>.
        /// </summary>
        /// <param name="utf8Xml">The raw input.</param>
        /// <param name="document">An empty buffer for the document.</param>
        /// <exception cref="XmlException">The document would not be well formed with the input in it.</exception>
        internal void ValidateRawValue(ReadOnlySpan<byte> utf8Xml, Serialization.XmlPooledBufferWriter document)
        {
            var hasDeclaration = utf8Xml.StartsWith("<?xml"u8) && utf8Xml.Length > 5 && XmlChars.IsWhiteSpace(utf8Xml[5]);
            if (_version is XmlVersion.Version11 && !hasDeclaration)
            {
                document.Write("<?xml version=\"1.1\"?>"u8);
            }

            if (_inAttribute)
            {
                if (utf8Xml.IndexOfAny((byte)'"', (byte)'<') >= 0)
                {
                    // Either one could end the value and start something else, which a reader would then accept.
                    throw XmlException.Create("The raw XML is not well formed: An attribute value must not contain a quotation mark or '<'.");
                }

                document.Write("<r a=\""u8);
                document.Write(utf8Xml);
                document.Write("\"/>"u8);
            }
            else if (_depth > 0)
            {
                ref var frame = ref CurrentFrame();
                document.Write("<"u8);
                AppendFrameName(document, frame);
                AppendNamespacesInScope(document);
                document.Write(">"u8);
                document.Write(utf8Xml);
                document.Write("</"u8);
                AppendFrameName(document, frame);
                document.Write(">"u8);
            }
            else
            {
                if (hasDeclaration && _committed + _buffered > 0)
                {
                    throw XmlException.Create("The raw XML is not well formed: An XML declaration is allowed only at the start of the document.");
                }

                document.Write(utf8Xml);
            }

            var options = new XmlReaderOptions
            {
                AllowMultipleRoots = _depth == 0,
                MaxAttributeCount = int.MaxValue,
                MaxCommentByteCount = int.MaxValue,
                MaxDepth = int.MaxValue,
                MaxNameByteCount = int.MaxValue,
                MaxTextByteCount = int.MaxValue,
            };
            var roots = 0;
            try
            {
                var reader = new Utf8XmlReader(document.WrittenSpan, options);
                while (reader.Read())
                {
                    if (reader.TokenType is XmlTokenType.StartElement && reader.CurrentDepth == 0)
                    {
                        roots++;
                    }
                }
            }
            catch (XmlException ex)
            {
                throw XmlException.Create("The raw XML is not well formed: " + ex.Message, ex);
            }

            if (_depth > 0)
            {
                return;
            }

            if (roots + (_seenRoot ? 1 : 0) > 1)
            {
                throw XmlException.Create("The raw XML is not well formed: Multiple root elements are not allowed.");
            }

            _seenRoot |= roots == 1;
        }

        /// <summary>
        /// Writes a complete unprefixed integer attribute without entering attribute state.
        /// </summary>
        /// <param name="name">The attribute name.</param>
        /// <param name="value">The value.</param>
        internal void WriteAttributeNumberLiteral(string name, int value)
        {
            RequireOpenTag();
            // A declaration of the default namespace takes the path that recognizes one.
            var destination = Span<byte>.Empty;
            var head = name is "xmlns" ? 0 : TryWriteAttributeHead(name, valueRoom: 12, out destination);
            if (head == 0)
            {
                WriteStartAttributeLiteral(name);
                WriteNumberValue(value);
                WriteEndAttribute();
                return;
            }

            Utf8Formatter.TryFormat(value, destination[head..], out var digits);
            destination[head + digits] = (byte)'"';
            _buffered += head + digits + 1;
        }

        /// <summary>
        /// Writes what separates an attribute from what is before it in the start tag: a space, or a new line
        /// and the indentation when the attributes are laid out a fixed number to a line.
        /// </summary>
        /// <remarks>
        /// The attribute has been counted already, so the count of the element is one more than its index.
        /// </remarks>
        internal void WriteAttributeSeparator()
        {
            if (_attributesPerLine == 0)
            {
                WriteRawByte((byte)' ');
                return;
            }

            var index = _attributeCount - 1;
            if (index == 0 || index % _attributesPerLine != 0)
            {
                WriteRawByte((byte)' ');
                return;
            }

            WriteRaw(NewLineUtf8());
            WriteRaw(_tagIndent.AsSpan(0, _tagIndentLength));
        }

        /// <summary>
        /// Writes escaped attribute text.
        /// </summary>
        /// <param name="utf8">The raw UTF-8 text.</param>
        internal void WriteAttributeText(ReadOnlySpan<byte> utf8)
        {
            if (utf8.IndexOfAnyExcept(XmlChars.AsciiAttributeWriteChars) < 0)
            {
                WriteRaw(utf8);
                return;
            }

            var i = 0;
            while (i < utf8.Length)
            {
                var plain = utf8[i..].IndexOfAnyExcept(XmlChars.AsciiAttributeWriteChars);
                if (plain != 0)
                {
                    plain = plain < 0 ? utf8.Length - i : plain;
                    WriteRaw(utf8.Slice(i, plain));
                    i += plain;
                    continue;
                }

                int cp = utf8[i];
                if (cp >= 0x80)
                {
                    i += WriteMultiByteRun(utf8[i..]);
                    continue;
                }

                var start = i;
                i++;
                if (cp is (byte)'&')
                {
                    WriteRaw("&amp;"u8);
                    continue;
                }

                if (cp is '\t' or '\n' or '\r')
                {
                    // Literal TAB, LF, and CR in an attribute value are read back as a space
                    // (attribute-value normalization, XML 1.0 and 1.1 section 3.3.3).
                    WriteNcr(cp);
                    continue;
                }

                if (cp is '<')
                {
                    WriteRaw("&lt;"u8);
                    continue;
                }

                if (cp is '"')
                {
                    WriteRaw("&quot;"u8);
                    continue;
                }

                WriteValueSlice(utf8[start..i], cp);
            }
        }

        /// <summary>
        /// Writes UTF-16 as UTF-8. ASCII is copied as bytes, matching BCL <c>XmlUtf8RawTextWriter.RawText</c>.
        /// </summary>
        /// <param name="chars">The characters.</param>
        internal void WriteCharsRaw(ReadOnlySpan<char> chars)
        {
            if (chars.IsEmpty)
            {
                return;
            }

            Ensure(chars.Length);
            var status = Ascii.FromUtf16(chars, _memory.Span[_buffered..], out var written);
            if (status is OperationStatus.Done)
            {
                _buffered += written;
                return;
            }

            if (written > 0)
            {
                _buffered += written;
                chars = chars[written..];
            }

            // The rest holds a character outside ASCII. It is transcoded into the output, with room for the
            // three bytes a character can take.
            Ensure(Encoding.UTF8.GetMaxByteCount(chars.Length));
            _buffered += Transcode(chars, _memory.Span[_buffered..]);
        }

        /// <summary>
        /// Writes a complete unprefixed element without pushing a frame.
        /// </summary>
        /// <param name="localName">The local name.</param>
        /// <param name="value">The text, ignored when <paramref name="valueIsNull"/> is true.</param>
        /// <param name="valueIsNull">When true, writes an empty element.</param>
        internal void WriteCompleteElement(string localName, string? value, bool valueIsNull)
        {
            ValidateNcNameChars(localName);
            BeginStartElement();
            WriteRawByte((byte)'<');
            WriteCharsRaw(localName);
            if (valueIsNull && _options.EmptyElementStyle is not XmlEmptyElementStyle.StartAndEndTag)
            {
                WriteSelfClose();
                _seenRoot = true;
                return;
            }

            WriteRawByte((byte)'>');
            WriteElementContentChars(value.AsSpan());
            WriteRaw("</"u8);
            WriteCharsRaw(localName);
            WriteRawByte((byte)'>');
            _seenRoot = true;
        }

        /// <summary>
        /// Writes a complete unprefixed element whose name was encoded ahead of time and whose content is text.
        /// </summary>
        /// <param name="localName">The UTF-8 encoded local name.</param>
        /// <param name="value">The text, or null for an empty element.</param>
        /// <remarks>
        /// It writes what <see cref="WriteCompleteElement(string, string, bool)"/> writes for the same name.
        /// </remarks>
        internal void WriteCompleteElement(XmlEncodedText localName, string? value)
        {
            var name = localName.EncodedUtf8Bytes;
            ValidateNcName(name);
            BeginStartElement();
            WriteRawByte((byte)'<');
            WriteRaw(name);
            if (value is null && _options.EmptyElementStyle is not XmlEmptyElementStyle.StartAndEndTag)
            {
                WriteSelfClose();
                _seenRoot = true;
                return;
            }

            WriteRawByte((byte)'>');
            WriteElementContentChars(value.AsSpan());
            WriteRaw("</"u8);
            WriteRaw(name);
            WriteRawByte((byte)'>');
            _seenRoot = true;
        }

        /// <summary>
        /// Writes a complete element with a UTF-8 name and text content.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix, or empty.</param>
        /// <param name="ns">The namespace URI, or empty.</param>
        /// <param name="utf8Text">The unescaped text content.</param>
        /// <remarks>
        /// When the text needs no escaping and the name needs no new namespace declaration, the whole
        /// <c>&lt;n&gt;v&lt;/n&gt;</c> run is written in one reserved span and no frame is pushed.
        /// Anything else takes the start tag, text, end tag route and produces the same bytes.
        /// </remarks>
        internal void WriteCompleteElementUtf8(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns, ReadOnlySpan<byte> utf8Text)
        {
            WriteCompleteElementUtf8(local, prefix, ns, utf8Text, null, 0);
        }

        /// <summary>
        /// Writes a complete element with a UTF-8 name and text content, whose namespace URI <paramref name="owner"/> holds
        /// at <paramref name="token"/>.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix, or empty.</param>
        /// <param name="ns">The namespace URI, or empty.</param>
        /// <param name="utf8Text">The unescaped text content.</param>
        /// <param name="owner">An <see cref="XmlDocument"/> or a string that holds <paramref name="ns"/>, or null (<see cref="IsBound"/>).</param>
        /// <param name="token">Where in <paramref name="owner"/> <paramref name="ns"/> is.</param>
        internal void WriteCompleteElementUtf8(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns, ReadOnlySpan<byte> utf8Text, object? owner, int token)
        {
            ThrowIfDisposed();
            var nameIsBound = _nsCount == 0 && prefix.IsEmpty
                ? ns.IsEmpty
                : IsBound(prefix, ns, owner, token);
            if (!nameIsBound || _options.Indented || IndexOfEscapedText(utf8Text) >= 0)
            {
                WriteStartElementDeferred(local, prefix);
                EnsureElementNamespace(prefix, ns, owner, token);
                WriteStringValue(utf8Text);
                WriteFullEndElement();
                return;
            }

            ValidateNcName(local);
            var nameLength = local.Length;
            if (!prefix.IsEmpty)
            {
                ValidateNcName(prefix);
                ValidateElementPrefix(prefix);
                nameLength += prefix.Length + 1;
            }

            BeginStartElement();
            Ensure(5 + (2 * nameLength) + utf8Text.Length);
            var dest = _memory.Span[_buffered..];
            dest[0] = (byte)'<';
            var pos = 1;
            if (!prefix.IsEmpty)
            {
                prefix.CopyTo(dest[pos..]);
                pos += prefix.Length;
                dest[pos++] = (byte)':';
            }

            local.CopyTo(dest[pos..]);
            pos += local.Length;
            dest[pos++] = (byte)'>';
            utf8Text.CopyTo(dest[pos..]);
            pos += utf8Text.Length;
            dest[pos++] = (byte)'<';
            dest[pos++] = (byte)'/';
            dest.Slice(1, nameLength).CopyTo(dest[pos..]);
            pos += nameLength;
            dest[pos++] = (byte)'>';
            _buffered += pos;
            _seenRoot = true;
        }

        /// <summary>
        /// Writes element character data from UTF-16 without closing a start tag.
        /// </summary>
        /// <param name="value">The characters.</param>
        internal void WriteElementContentChars(ReadOnlySpan<char> value)
        {
            if (IndexOfEscapedText(value) < 0)
            {
                WriteCharsRaw(value);
                return;
            }

            WriteEscapedChars(value, attribute: false);
        }

        /// <summary>
        /// Writes an element with no prefix, in no stated namespace, whose content is <paramref name="value"/>
        /// formatted with the invariant culture.
        /// </summary>
        /// <typeparam name="T">A value type that formats itself as UTF-8 and needs no escaping.</typeparam>
        /// <param name="localName">The UTF-8 local name.</param>
        /// <param name="value">The value.</param>
        /// <param name="maxBytes">The most bytes the value can take.</param>
        internal void WriteElementFormatted<T>(ReadOnlySpan<byte> localName, T value, int maxBytes)
            where T : struct, IUtf8SpanFormattable
        {
            var destination = BeginElementValue(localName, maxBytes);
            if (destination.IsEmpty)
            {
                WriteStartElement(localName);
                WriteNumberUtf8(value, maxBytes);
                WriteEndElement();
                return;
            }

            value.TryFormat(destination, out var written, default, CultureInfo.InvariantCulture);
            EndElementValue(localName, destination, written);
        }

        /// <summary>
        /// Writes an element with no prefix, in no stated namespace, whose content is <paramref name="value"/>
        /// formatted with the invariant culture.
        /// </summary>
        /// <typeparam name="T">A value type that formats itself as UTF-8 and needs no escaping.</typeparam>
        /// <param name="localName">The local name.</param>
        /// <param name="value">The value.</param>
        /// <param name="maxBytes">The most bytes the value can take.</param>
        internal void WriteElementFormatted<T>(ReadOnlySpan<char> localName, T value, int maxBytes)
            where T : struct, IUtf8SpanFormattable
        {
            var destination = BeginElementValue(localName, maxBytes);
            if (destination.IsEmpty)
            {
                WriteStartElement(localName);
                WriteNumberUtf8(value, maxBytes);
                WriteEndElement();
                return;
            }

            value.TryFormat(destination, out var written, default, CultureInfo.InvariantCulture);
            EndElementValue(localName, destination, written);
        }

        /// <summary>
        /// Writes what comes before the value of a namespace declaration that <see cref="TrackDeclaration"/> has recorded on
        /// the open start tag: the separator, the name, and <c>="</c>.
        /// </summary>
        /// <param name="prefix">The prefix, or empty for the default namespace.</param>
        internal void WriteDeclarationStart(ReadOnlySpan<byte> prefix)
        {
            WriteAttributeSeparator();
            if (prefix.IsEmpty)
            {
                WriteRaw("xmlns=\""u8);
                return;
            }

            WriteRaw("xmlns:"u8);
            WriteRaw(prefix);
            WriteRaw("=\""u8);
        }

        /// <summary>
        /// Writes a namespace declaration that <see cref="TrackDeclaration"/> has recorded on the open start tag.
        /// </summary>
        /// <param name="prefix">The prefix, or empty for the default namespace.</param>
        /// <param name="ns">The namespace URI.</param>
        internal void WriteDeclarationText(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns)
        {
            WriteDeclarationStart(prefix);
            WriteAttributeText(ns);
            WriteRaw("\""u8);
        }

        /// <summary>
        /// Writes the newline and indent before a child start tag, unless the parent holds character data.
        /// </summary>
        /// <param name="depth">The depth of the element about to be written.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void WriteElementIndent(int depth)
        {
            if (_options.Indented && !_hasText)
            {
                WriteIndent(depth);
            }
        }

        /// <summary>
        /// Writes escaped element text.
        /// </summary>
        /// <param name="utf8">The raw UTF-8 text.</param>
        internal void WriteElementText(ReadOnlySpan<byte> utf8)
        {
            // Text may arrive in several calls, and "]]" at the end of one followed by ">" at the start of
            // the next is the same "]]>" as in one call.
            var bracket = PendingBrackets();
            if (bracket == 0)
            {
                var first = IndexOfEscapedText(utf8);
                if (first < 0)
                {
                    WriteRaw(utf8);
                    return;
                }

                // When the first thing that needs care is a line break, it is usually the only kind there is:
                // the white space between the elements of a document is a line break and an indent.
                if (utf8[first] is (byte)'\n' && TryWriteLinesAsCrLf(utf8))
                {
                    return;
                }
            }

            WriteElementText(utf8, bracket);
        }

        /// <summary>
        /// Writes escaped element text that follows <paramref name="bracket"/> closing brackets already written.
        /// </summary>
        /// <param name="utf8">The raw UTF-8 text.</param>
        /// <param name="bracket">The number of <c>]</c> characters that end the text written just before.</param>
        internal void WriteElementText(ReadOnlySpan<byte> utf8, int bracket)
        {
            var i = 0;
            while (i < utf8.Length)
            {
                if (bracket >= 2 && utf8[i] is (byte)'>')
                {
                    // "]]>" must not appear in character data (XML 1.0 and 1.1 section 2.4).
                    WriteRaw("&gt;"u8);
                    i++;
                    bracket = 0;
                    continue;
                }

                var plain = IndexOfEscapedText(utf8[i..]);
                if (plain != 0)
                {
                    plain = plain < 0 ? utf8.Length - i : plain;
                    WriteRaw(utf8.Slice(i, plain));
                    i += plain;
                    bracket = 0;
                    continue;
                }

                int cp = utf8[i];
                if (cp >= 0x80)
                {
                    i += WriteMultiByteRun(utf8[i..]);
                    bracket = 0;
                    continue;
                }

                var start = i;
                i++;
                if (cp is (byte)'&')
                {
                    WriteRaw("&amp;"u8);
                    bracket = 0;
                    continue;
                }

                if (cp is '\r')
                {
                    // A literal CR would be read back as LF (XML 1.0 and 1.1 section 2.11).
                    WriteRaw("&#xD;"u8);
                    bracket = 0;
                    continue;
                }

                if (cp is '<')
                {
                    WriteRaw("&lt;"u8);
                    bracket = 0;
                    continue;
                }

                if (cp is '\n')
                {
                    // A line feed is plain text unless the line ending is CR LF, so this is that case. A reader
                    // gives CR LF back as the line feed it was (XML 1.0 and 1.1 section 2.11).
                    WriteRaw("\r\n"u8);
                    bracket = 0;
                    continue;
                }

                WriteValueSlice(utf8[start..i], cp);
                bracket = cp is ']' ? bracket + 1 : 0;
            }

            _bracketRun = bracket;
            _bracketEnd = _committed + _buffered;
        }

        /// <summary>
        /// Writes an empty element from UTF-16 parts.
        /// </summary>
        /// <param name="localName">The local name.</param>
        /// <param name="prefix">The prefix.</param>
        /// <param name="namespaceUri">The namespace URI.</param>
        /// <param name="explicitNamespace">Whether the caller stated the namespace, so that an empty one means no namespace.</param>
        internal void WriteEmptyElementChars(ReadOnlySpan<char> localName, ReadOnlySpan<char> prefix, ReadOnlySpan<char> namespaceUri, bool explicitNamespace)
        {
            WriteStartElementChars(localName, prefix, namespaceUri, empty: true, explicitNamespace);
        }

        /// <summary>
        /// Closes the start tag of the current element with nothing after it, so that the element is ended
        /// with an end tag: <c>&lt;e&gt;&lt;/e&gt;</c>.
        /// </summary>
        /// <remarks>
        /// This is for an element that was read with an end tag and no content, and is written by a caller that
        /// writes the element's content and not its tags. The element counts as holding character data, so
        /// indentation puts nothing between the two tags.
        /// </remarks>
        internal void WriteEmptyText()
        {
            CloseStartTag();
            _hasContent = true;
            _hasText = true;
        }

        /// <summary>
        /// Writes characters as escaped text, a part at a time, so that text of any length is written from the
        /// stack and nothing is allocated for it.
        /// </summary>
        /// <param name="value">The characters.</param>
        /// <param name="attribute">Whether the text is an attribute value; otherwise it is element text.</param>
        /// <exception cref="XmlException">The text contains half of a surrogate pair.</exception>
        /// <remarks>
        /// A part never ends between the two halves of a surrogate pair. Element text keeps count of the
        /// <c>]</c> characters a part ends with, so a <c>]]&gt;</c> that two parts share is still escaped.
        /// </remarks>
        [SkipLocalsInit]
        internal void WriteEscapedChars(ReadOnlySpan<char> value, bool attribute)
        {
            // A character is three bytes at most; a surrogate pair is two characters and four bytes. The buffer
            // is not cleared: only the bytes a part was transcoded into are read.
            Span<byte> utf8 = stackalloc byte[1024];
            while (!value.IsEmpty)
            {
                var take = Math.Min(value.Length, utf8.Length / 3);
                if (take < value.Length && char.IsHighSurrogate(value[take - 1]))
                {
                    take--;
                }

                var written = Transcode(value[..take], utf8);
                if (attribute)
                {
                    WriteAttributeText(utf8[..written]);
                }
                else
                {
                    WriteElementText(utf8[..written]);
                }

                value = value[take..];
            }
        }

        /// <summary>
        /// Formats <paramref name="value"/> as UTF-8 on the stack with the invariant culture and writes it as a value.
        /// </summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="value">The value.</param>
        /// <param name="format">The format string. Its longest output must fit in 64 bytes.</param>
        internal void WriteFormatted<T>(T value, ReadOnlySpan<char> format)
            where T : struct, IUtf8SpanFormattable
        {
            value.TryFormat(BeginPlainValue(64), out var written, format, CultureInfo.InvariantCulture);
            _buffered += written;
        }

        /// <summary>
        /// Writes indent for <paramref name="depth"/>.
        /// </summary>
        /// <param name="depth">The indent depth.</param>
        internal void WriteIndent(int depth)
        {
            if (!_options.Indented)
            {
                return;
            }

            if (depth <= 0 && _buffered == 0 && _committed == 0)
            {
                return;
            }

            WriteRaw(NewLineUtf8());
            var ch = _options.IndentCharacter == '\0' ? (byte)' ' : (byte)_options.IndentCharacter;
            var count = Math.Max(depth, 0) * _indentSize;
            Ensure(count);
            _memory.Span.Slice(_buffered, count).Fill(ch);
            _buffered += count;
        }

        /// <summary>
        /// Ends an element started with <see cref="WriteLeafStart"/>.
        /// </summary>
        /// <param name="closeTag">The whole end tag, <c>&lt;/name&gt;</c>.</param>
        internal void WriteLeafEnd(ReadOnlySpan<byte> closeTag)
        {
            ThrowIfDisposed();
            if (_depth == 0)
            {
                throw XmlException.Create("A leaf element must be written inside an element.");
            }

            WriteRaw(closeTag);
            _hasText = _leafParentHadText;
        }

        /// <summary>
        /// Starts a child element that will hold exactly one value and no attributes, from a start tag built ahead
        /// of time. The caller writes the value and then calls <see cref="WriteLeafEnd"/>.
        /// </summary>
        /// <param name="openTag">
        /// The whole start tag, <c>&lt;name&gt;</c>. The name is an NCName that was checked when the tag was built,
        /// has no prefix, and is in no namespace of its own.
        /// </param>
        /// <remarks>
        /// No element frame is pushed: the element cannot have attributes, namespaces, or children, and its end tag
        /// is supplied by the caller, so there is nothing for a frame to remember. The value is written as text of
        /// the parent, and <see cref="WriteLeafEnd"/> puts back the one thing that changes, the parent's record of
        /// holding text. The writer must be inside an element.
        /// </remarks>
        /// <exception cref="XmlException">The name is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>, the element is deeper than <see cref="XmlWriterOptions.MaxDepth"/>, or no element is open.</exception>
        internal void WriteLeafStart(ReadOnlySpan<byte> openTag)
        {
            PrepareLeaf(openTag);
            _leafParentHadText = _hasText;
            WriteRaw(openTag);
        }

        /// <summary>
        /// Writes the run of multi-byte characters at the start of <paramref name="utf8"/>.
        /// </summary>
        /// <param name="utf8">Text whose first byte starts a multi-byte UTF-8 sequence.</param>
        /// <returns>The number of bytes consumed: everything up to the next ASCII byte.</returns>
        /// <exception cref="XmlException">The run is not valid UTF-8, or holds a character XML does not allow.</exception>
        /// <remarks>
        /// A valid run is copied in one piece when none of its characters needs a reference. Only XML 1.1
        /// has such characters outside ASCII (the C1 controls, NEL, and LS), and they all start with 0xC2 or 0xE2.
        /// </remarks>
        internal int WriteMultiByteRun(ReadOnlySpan<byte> utf8)
        {
            var ascii = utf8.IndexOfAnyInRange((byte)0x00, (byte)0x7F);
            var run = ascii < 0 ? utf8 : utf8[..ascii];
            if (Utf8.IsValid(run)
                && !XmlChars.ContainsNonCharacter(run)
                && (_version is XmlVersion.Version10 || run.IndexOfAny((byte)0xC2, (byte)0xE2) < 0))
            {
                WriteRaw(run);
                return run.Length;
            }

            var i = 0;
            while (i < run.Length)
            {
                var start = i;
                if (!TryReadRune(run, ref i, out var cp))
                {
                    throw XmlException.Create("Invalid UTF-8 in XML value.");
                }

                WriteValueSlice(run[start..i], cp);
            }

            return run.Length;
        }

        /// <summary>
        /// Writes a hexadecimal numeric character reference for <paramref name="cp"/>.
        /// </summary>
        /// <param name="cp">The code point.</param>
        internal void WriteNcr(int cp)
        {
            Span<byte> hex = stackalloc byte[8];
            Utf8Formatter.TryFormat(cp, hex, out var written, 'X');
            WriteRaw("&#x"u8);
            WriteRaw(hex[..written]);
            WriteRaw(";"u8);
        }

        /// <summary>
        /// Formats <paramref name="value"/> into the output without going through the text escaper.
        /// </summary>
        /// <typeparam name="T">A UTF-8 span-formattable number.</typeparam>
        /// <param name="value">The number.</param>
        /// <param name="maxBytes">Maximum UTF-8 digits to reserve.</param>
        internal void WriteNumberUtf8<T>(T value, int maxBytes)
            where T : struct, IUtf8SpanFormattable
        {
            value.TryFormat(BeginPlainValue(maxBytes), out var written, default, CultureInfo.InvariantCulture);
            _buffered += written;
        }

        /// <summary>
        /// Writes a processing instruction from UTF-8 parts.
        /// </summary>
        /// <param name="utf8Target">The UTF-8 PI target.</param>
        /// <param name="utf8Data">The UTF-8 PI data, or empty.</param>
        /// <remarks>
        /// <see cref="XmlDocument.WriteTo"/> replays parsed processing instructions through this overload
        /// without materializing strings.
        /// </remarks>
        internal void WriteProcessingInstructionUtf8(ReadOnlySpan<byte> utf8Target, ReadOnlySpan<byte> utf8Data)
        {
            ThrowIfDisposed();
            if (_inAttribute)
            {
                throw XmlException.Create("A processing instruction is not allowed in an attribute value.");
            }

            ValidateNcName(utf8Target);
            if (!_options.SkipValidation && utf8Target.Length == 3 && (utf8Target[0] | 0x20) is (byte)'x' && (utf8Target[1] | 0x20) is (byte)'m' && (utf8Target[2] | 0x20) is (byte)'l')
            {
                throw XmlException.Create("Processing instruction target cannot be 'xml'.");
            }

            if (utf8Data.IndexOf("?>"u8) >= 0)
            {
                throw XmlException.Create("Processing instruction data must not contain '?>'.");
            }

            ValidateContentChars(utf8Data);

            if (_depth > 0)
            {
                CloseStartTag();
                MarkContent();
            }
            else
            {
                EnsureDeclaration();
            }

            // A processing instruction between elements gets a line of its own, as an element does.
            WriteElementIndent(_depth);
            WriteRaw("<?"u8);
            WriteRaw(utf8Target);
            if (!utf8Data.IsEmpty)
            {
                WriteRaw(" "u8);
                WriteRawLines(utf8Data);
            }

            WriteRaw("?>"u8);
        }

        /// <summary>
        /// Writes UTF-8 bytes to the buffer.
        /// </summary>
        /// <param name="utf8">The bytes.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void WriteRaw(ReadOnlySpan<byte> utf8)
        {
            if (utf8.IsEmpty)
            {
                return;
            }

            Ensure(utf8.Length);
            utf8.CopyTo(_memory.Span[_buffered..]);
            _buffered += utf8.Length;
        }

        /// <summary>
        /// Writes one UTF-8 byte, matching BCL <c>_bufBytes[_bufPos++] = (byte)ch</c> for markup.
        /// </summary>
        /// <param name="value">The byte.</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void WriteRawByte(byte value)
        {
            if (_buffered == _memory.Length)
            {
                Ensure(1);
            }

            _memory.Span[_buffered] = value;
            _buffered++;
        }

        /// <summary>
        /// Writes the content of a comment, a CDATA section or a processing instruction, with each line break
        /// as the line ending <see cref="XmlWriterOptions.NewLine"/> asks for.
        /// </summary>
        /// <param name="utf8">The content, which holds no markup to escape.</param>
        /// <remarks>
        /// A line feed that follows a carriage return is left as it is: the two are the line ending already.
        /// </remarks>
        internal void WriteRawLines(ReadOnlySpan<byte> utf8)
        {
            if (!_newLineIsCrLf)
            {
                WriteRaw(utf8);
                return;
            }

            while (true)
            {
                var lineEnd = utf8.IndexOf((byte)'\n');
                if (lineEnd < 0)
                {
                    WriteRaw(utf8);
                    return;
                }

                WriteRaw(utf8[..lineEnd]);
                WriteRaw(lineEnd > 0 && utf8[lineEnd - 1] is (byte)'\r' ? "\n"u8 : "\r\n"u8);
                utf8 = utf8[(lineEnd + 1)..];
            }
        }

        /// <summary>
        /// Writes the text of a namespace declaration that <see cref="RegisterNamespace"/> already put in scope.
        /// </summary>
        /// <param name="prefix">The prefix, or empty for the default namespace.</param>
        /// <param name="ns">The namespace URI.</param>
        internal void WriteRegisteredNamespace(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns)
        {
            TrackDeclaration(prefix);
            WriteDeclarationText(prefix, ns);
        }

        /// <summary>
        /// Ends a start tag as the tag of an element with no content, in the form
        /// <see cref="XmlWriterOptions.EmptyElementStyle"/> asks for: <c>/&gt;</c> or <c> /&gt;</c>.
        /// </summary>
        /// <remarks>
        /// The caller writes a start tag and an end tag for <see cref="XmlEmptyElementStyle.StartAndEndTag"/>,
        /// because that needs the name of the element.
        /// </remarks>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void WriteSelfClose()
        {
            WriteRaw(_options.EmptyElementStyle is XmlEmptyElementStyle.SelfClosingWithSpace ? " />"u8 : "/>"u8);
        }

        /// <summary>
        /// Begins an attribute from UTF-16 parts.
        /// </summary>
        /// <param name="localName">The local name.</param>
        /// <param name="prefix">The prefix.</param>
        /// <param name="namespaceUri">The namespace URI.</param>
        [SkipLocalsInit]
        internal void WriteStartAttributeChars(ReadOnlySpan<char> localName, ReadOnlySpan<char> prefix, ReadOnlySpan<char> namespaceUri)
        {
            var localUtf8 = EncodeUtf8(localName, stackalloc byte[256], out var localHeap);
            var prefixUtf8 = EncodeUtf8(prefix, stackalloc byte[64], out var prefixHeap);
            var nsUtf8 = EncodeUtf8(namespaceUri, stackalloc byte[256], out var nsHeap);
            WriteStartAttributeUtf8(localUtf8, prefixUtf8, nsUtf8);
            _ = localHeap;
            _ = prefixHeap;
            _ = nsHeap;
        }

        /// <summary>
        /// Begins an unprefixed attribute from a string name without a UTF-8 transcode when the name is ASCII.
        /// </summary>
        /// <param name="name">The attribute name.</param>
        internal void WriteStartAttributeLiteral(string name)
        {
            if (name is "xmlns")
            {
                // A declaration of the default namespace, not an attribute (Namespaces in XML, section 3).
                WriteStartAttributeUtf8("xmlns"u8, [], []);
                return;
            }

            RequireOpenTag();
            var head = TryWriteAttributeHead(name, valueRoom: 0, out _);
            if (head == 0)
            {
                ValidateNcNameChars(name);
                TrackAttributeChars(name);
                WriteAttributeSeparator();
                WriteCharsRaw(name);
                WriteRaw("=\""u8);
            }

            _buffered += head;
            _inAttribute = true;
        }

        /// <summary>
        /// Begins an attribute from strings.
        /// </summary>
        /// <param name="localName">The local name.</param>
        /// <param name="prefix">The prefix, or null or empty for none.</param>
        /// <param name="namespaceUri">The namespace URI, or null or empty for none.</param>
        /// <remarks>
        /// When the prefix is bound and its binding was last found equal to this string instance
        /// (<see cref="XmlWriterNsBinding.Owner"/>), the URI is not encoded or compared again: callers that pass the same
        /// string for every name, such as a tree of nodes, pay for a long URI once.
        /// </remarks>
        [SkipLocalsInit]
        internal void WriteStartAttributeString(string localName, string? prefix, string? namespaceUri)
        {
            if (string.IsNullOrEmpty(prefix) || string.IsNullOrEmpty(namespaceUri))
            {
                WriteStartAttributeChars(localName, prefix, namespaceUri);
                return;
            }

            var localUtf8 = EncodeUtf8(localName, stackalloc byte[256], out _);
            var prefixUtf8 = EncodeUtf8(prefix, stackalloc byte[64], out _);
            if (FindBinding(prefixUtf8) is >= 0 and var index && ReferenceEquals(NsAt(index).Owner, namespaceUri))
            {
                WriteStartAttributeUtf8(localUtf8, prefixUtf8, NsAt(index).Uri, namespaceUri, 0);
                return;
            }

            WriteStartAttributeUtf8(localUtf8, prefixUtf8, EncodeUtf8(namespaceUri, stackalloc byte[256], out _), namespaceUri, 0);
        }

        /// <summary>
        /// Begins an attribute in no namespace from bytes built ahead of time.
        /// </summary>
        /// <param name="local">The attribute name, an NCName that was checked when <paramref name="head"/> was built.</param>
        /// <param name="head">Everything up to the value: a space, the name, <c>="</c>.</param>
        /// <remarks>
        /// The name is still recorded and compared with the attributes already on the element, so a duplicate is
        /// reported as it is for any other attribute.
        /// </remarks>
        /// <exception cref="XmlException">No start tag is open, the name is longer than <see cref="XmlWriterOptions.MaxNameByteCount"/>, or the element already has an attribute with this name.</exception>
        internal void WriteStartAttributeTrusted(ReadOnlySpan<byte> local, ReadOnlySpan<byte> head)
        {
            BeginAttribute(local, head, room: 0);
            _inAttribute = true;
        }

        /// <summary>
        /// Begins an attribute from UTF-8 parts.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix.</param>
        /// <param name="ns">The namespace URI.</param>
        internal void WriteStartAttributeUtf8(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns)
        {
            WriteStartAttributeUtf8(local, prefix, ns, null, 0);
        }

        /// <summary>
        /// Begins an attribute from UTF-8 parts whose namespace URI <paramref name="owner"/> holds at <paramref name="token"/>.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix.</param>
        /// <param name="ns">The namespace URI.</param>
        /// <param name="owner">An <see cref="XmlDocument"/> or a string that holds <paramref name="ns"/>, or null (<see cref="IsBound"/>).</param>
        /// <param name="token">Where in <paramref name="owner"/> <paramref name="ns"/> is.</param>
        /// <remarks>
        /// The attribute's namespace is recorded as the binding of its prefix (<see cref="AttributeNamespaceName"/>), not as a
        /// copy of the URI.
        /// </remarks>
        internal void WriteStartAttributeUtf8(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns, object? owner, int token)
        {
            ThrowIfDisposed();
            RequireOpenTag();
            ValidateNcName(local);
            if (!prefix.IsEmpty)
            {
                ValidateNcName(prefix);
            }

            if (IsDeclarationName(local, prefix, ns, out var declared))
            {
                BeginDeclarationAttribute(declared);
                return;
            }

            var nsUri = ns;
            if (!prefix.IsEmpty && nsUri.IsEmpty)
            {
                if (prefix.SequenceEqual("xml"u8))
                {
                    nsUri = XmlUtf8.Xml;
                }
                else if (!_options.SkipValidation)
                {
                    throw XmlException.Create("Prefixed names require a namespace URI.");
                }
            }

            byte[]? bound = null;
            if (!prefix.IsEmpty && !nsUri.IsEmpty)
            {
                // The owner stands for ns only, not for a URI the prefix supplied in its place.
                if (!IsBound(prefix, nsUri, ns.IsEmpty ? null : owner, token))
                {
                    WriteNamespaceDeclaration(prefix, nsUri);
                }
            }
            else if (prefix.IsEmpty && !nsUri.IsEmpty)
            {
                bound = LookupPrefixedPrefix(nsUri);
                if (bound is null)
                {
                    var generated = NextAutoPrefix();
                    WriteNamespaceDeclaration(generated, nsUri);
                    bound = generated;
                }
            }

            TrackAttribute(local, AttributeNamespaceName(prefix.IsEmpty ? bound : prefix, nsUri));
            WriteAttributeSeparator();
            if (!prefix.IsEmpty)
            {
                WriteRaw(prefix);
                WriteRaw(":"u8);
            }
            else if (bound is { Length: > 0 })
            {
                WriteRaw(bound);
                WriteRaw(":"u8);
            }

            WriteRaw(local);
            WriteRaw("=\""u8);
            _inAttribute = true;
        }

        /// <summary>
        /// Writes a start tag or empty element from UTF-16 parts.
        /// </summary>
        /// <param name="localName">The local name.</param>
        /// <param name="prefix">The prefix.</param>
        /// <param name="namespaceUri">The namespace URI.</param>
        /// <param name="empty">When true, closes as <c>/&gt;</c> without keeping a frame name.</param>
        /// <param name="explicitNamespace">
        /// Whether the caller stated the namespace. An empty <paramref name="namespaceUri"/> then means no
        /// namespace; otherwise it means the name is written as given and inherits the default namespace.
        /// </param>
        [SkipLocalsInit]
        internal void WriteStartElementChars(ReadOnlySpan<char> localName, ReadOnlySpan<char> prefix, ReadOnlySpan<char> namespaceUri, bool empty, bool explicitNamespace)
        {
            var localUtf8 = EncodeUtf8(localName, stackalloc byte[256], out var localHeap);
            var prefixUtf8 = EncodeUtf8(prefix, stackalloc byte[64], out var prefixHeap);
            var nsUtf8 = EncodeUtf8(namespaceUri, stackalloc byte[256], out var nsHeap);
            WriteStartElementUtf8(localUtf8, prefixUtf8, nsUtf8, empty, explicitNamespace);
            _ = localHeap;
            _ = prefixHeap;
            _ = nsHeap;
        }

        /// <summary>
        /// Writes <c>&lt;prefix:local</c> and opens the element without declaring any namespace.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix, or empty.</param>
        /// <remarks>
        /// The DOM replays an element's own xmlns declarations in document order and then calls
        /// <see cref="EnsureElementNamespace(ReadOnlySpan{byte}, ReadOnlySpan{byte}, object, int)"/>. Declaring up front, as <see cref="WriteStartElementUtf8(ReadOnlySpan{byte}, ReadOnlySpan{byte}, ReadOnlySpan{byte})"/>
        /// does, would drop declarations that are only referenced from content (<c>xsi:type="p:T"</c>).
        /// </remarks>
        internal void WriteStartElementDeferred(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix)
        {
            ThrowIfDisposed();
            ValidateNcName(local);
            if (!prefix.IsEmpty)
            {
                ValidateNcName(prefix);
                ValidateElementPrefix(prefix);
            }

            BeginStartElement();
            WriteTagOpen(prefix, local);
            PushFrame(local, prefix);
            _depth++;
            _seenRoot = true;
        }

        /// <summary>
        /// Writes a start tag from string names, keeping interned literals on the frame when there is no xmlns work.
        /// </summary>
        /// <param name="localName">The local name.</param>
        /// <param name="prefix">The prefix, or null.</param>
        /// <param name="namespaceUri">The namespace URI, or null.</param>
        /// <param name="empty">When true, writes <c>/&gt;</c> without pushing a frame.</param>
        internal void WriteStartElementLiteral(string localName, string? prefix, string? namespaceUri, bool empty)
        {
            // A null namespace says nothing about the namespace and the name is written as given. An empty
            // string says "no namespace", which needs xmlns="" when a default namespace is in scope.
            if (namespaceUri is not null && (namespaceUri.Length > 0 || LookupUri([]) is { Length: > 0 }))
            {
                WriteStartElementChars(localName, prefix.AsSpan(), namespaceUri.AsSpan(), empty, explicitNamespace: true);
                return;
            }

            if (string.IsNullOrEmpty(prefix) && TryStoreShortName(localName))
            {
                BeginStartElement();
                WriteTagOpen(localName);
                PushStoredFrame(localName.Length, empty);
            }
            else
            {
                WriteStartElementChars(localName, prefix.AsSpan(), default, empty, explicitNamespace: false);
            }

            if (namespaceUri is not null && _tagOpen)
            {
                // An empty string asked for no namespace, which needs no declaration here, but holds the element to it.
                MarkNoNamespaceElement();
            }
        }

        /// <summary>
        /// Writes a start tag from UTF-8 parts.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix, or empty.</param>
        /// <param name="ns">The namespace URI, or empty.</param>
        internal void WriteStartElementUtf8(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns)
        {
            WriteStartElementUtf8(local, prefix, ns, empty: false);
        }

        /// <summary>
        /// Writes a start tag from UTF-8 parts, optionally closing it as empty.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix, or empty.</param>
        /// <param name="ns">The namespace URI, or empty.</param>
        /// <param name="empty">When true, writes <c>/&gt;</c> and does not keep the name on the stack.</param>
        internal void WriteStartElementUtf8(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns, bool empty)
        {
            WriteStartElementUtf8(local, prefix, ns, empty, explicitNamespace: false);
        }

        /// <summary>
        /// Writes a start tag from UTF-8 parts in the namespace given, optionally closing it as empty.
        /// </summary>
        /// <param name="local">The local name.</param>
        /// <param name="prefix">The prefix, or empty.</param>
        /// <param name="ns">The namespace URI, or empty.</param>
        /// <param name="empty">When true, writes <c>/&gt;</c> and does not keep the name on the stack.</param>
        /// <param name="explicitNamespace">
        /// Whether the caller stated the namespace. An empty <paramref name="ns"/> then means no namespace, and
        /// <c>xmlns=""</c> is written when a default namespace is in scope. Otherwise an empty
        /// <paramref name="ns"/> says nothing: the name is written as given and inherits the default namespace.
        /// </param>
        /// <remarks>
        /// <para>
        /// A name with a prefix is written with that prefix, which is declared on the element unless it is
        /// already bound to <paramref name="ns"/>. Whether <paramref name="ns"/> has another prefix does not matter.
        /// </para>
        /// <para>
        /// A name with no prefix is written bare when <paramref name="ns"/> is the default namespace in scope,
        /// with a prefix that is bound to <paramref name="ns"/> when there is one, and otherwise bare with
        /// <paramref name="ns"/> declared as the default namespace on the element.
        /// </para>
        /// </remarks>
        internal void WriteStartElementUtf8(ReadOnlySpan<byte> local, ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> ns, bool empty, bool explicitNamespace)
        {
            ThrowIfDisposed();
            if (empty && _options.EmptyElementStyle is XmlEmptyElementStyle.StartAndEndTag)
            {
                // The end tag needs the name, so the element is started and ended as any other is.
                WriteStartElementUtf8(local, prefix, ns, empty: false, explicitNamespace);
                WriteEndElement();
                return;
            }

            ValidateNcName(local);
            if (!prefix.IsEmpty)
            {
                ValidateNcName(prefix);
                ValidateElementPrefix(prefix);
            }

            var nsUri = ns;
            if (!prefix.IsEmpty && nsUri.IsEmpty)
            {
                if (prefix.SequenceEqual("xml"u8))
                {
                    nsUri = XmlUtf8.Xml;
                }
                else if (prefix.SequenceEqual("xmlns"u8))
                {
                    nsUri = XmlUtf8.Xmlns;
                }
                else if (!_options.SkipValidation)
                {
                    throw XmlException.Create("Prefixed names require a namespace URI.");
                }
            }

            if (!_options.SkipValidation && nsUri.SequenceEqual(XmlUtf8.Xmlns))
            {
                // Namespaces in XML, section 3: no element is in the namespace that declarations are in.
                throw XmlException.Create("Element names must not be in the xmlns namespace.");
            }

            BeginStartElement();
            byte[]? autoPrefix = null;
            var declarePrefixed = false;
            var declareDefault = false;
            if (!prefix.IsEmpty)
            {
                declarePrefixed = !nsUri.IsEmpty && !nsUri.SequenceEqual(LookupUri(prefix));
            }
            else if (!nsUri.IsEmpty)
            {
                if (!nsUri.SequenceEqual(LookupUri([])))
                {
                    autoPrefix = LookupPrefixedPrefix(nsUri);
                    declareDefault = autoPrefix is null;
                }
            }
            else if (explicitNamespace)
            {
                // No namespace under a default namespace: only xmlns="" keeps the element out of it
                // (Namespaces in XML, section 6.2).
                declareDefault = LookupUri([]) is { Length: > 0 };
            }

            WriteTagOpen(autoPrefix is null ? prefix : autoPrefix, local);
            if (empty)
            {
                if (!declarePrefixed && !declareDefault)
                {
                    WriteSelfClose();
                    _seenRoot = true;
                    return;
                }

                PushFrame([], []);
                _depth++;
                _seenRoot = true;
                if (declarePrefixed)
                {
                    WriteNamespaceDeclaration(prefix, nsUri);
                }
                else
                {
                    WriteDefaultNamespace(nsUri);
                }

                WriteEndElement();
                return;
            }

            PushFrame(local, autoPrefix ?? prefix);
            _depth++;
            _seenRoot = true;
            if (declarePrefixed)
            {
                WriteNamespaceDeclaration(prefix, nsUri);
            }
            else if (declareDefault)
            {
                WriteDefaultNamespace(nsUri);
            }
            else if (!prefix.IsEmpty || autoPrefix is not null)
            {
                MarkBindingUsed(FindBinding(autoPrefix ?? prefix));
            }
            else if (!nsUri.IsEmpty)
            {
                MarkBindingUsed(FindBinding([]));
            }
            else if (explicitNamespace)
            {
                MarkNoNamespaceElement();
            }
        }

        /// <summary>
        /// Writes the end tag of <paramref name="frame"/>.
        /// </summary>
        /// <param name="frame">The element's frame.</param>
        /// <remarks>
        /// The tag is written with <c>&lt;/</c> and <c>&gt;</c> in one step, because each separate write
        /// looks up the output span again.
        /// </remarks>
        internal void WriteTagClose(in XmlWriterFrame frame)
        {
            var prefix = NameSpan(frame.Prefix);
            var local = NameSpan(frame.Local);
            var prefixed = prefix.Length > 0 ? prefix.Length + 1 : 0;
            Ensure(prefixed + local.Length + 3);
            var destination = _memory.Span[_buffered..];
            destination[0] = (byte)'<';
            destination[1] = (byte)'/';
            if (prefixed > 0)
            {
                prefix.CopyTo(destination[2..]);
                destination[prefixed + 1] = (byte)':';
            }

            local.CopyTo(destination[(prefixed + 2)..]);
            destination[prefixed + local.Length + 2] = (byte)'>';
            _buffered += prefixed + local.Length + 3;
        }

        /// <summary>
        /// Writes <c>&lt;</c> and a local name that is known to be ASCII, in one step.
        /// </summary>
        /// <param name="local">The local name, every character of which is ASCII.</param>
        internal void WriteTagOpen(ReadOnlySpan<char> local)
        {
            PrepareAttributeLayout(local.Length);
            Ensure(local.Length + 1);
            var destination = _memory.Span.Slice(_buffered, local.Length + 1);
            destination[0] = (byte)'<';
            for (var i = 0; i < local.Length; i++)
            {
                destination[i + 1] = (byte)local[i];
            }

            _buffered += destination.Length;
        }

        /// <summary>
        /// Writes <c>&lt;</c>, the prefix and its colon when there is one, and the local name, in one step.
        /// </summary>
        /// <param name="prefix">The prefix, or empty.</param>
        /// <param name="local">The local name.</param>
        internal void WriteTagOpen(ReadOnlySpan<byte> prefix, ReadOnlySpan<byte> local)
        {
            if (_attributesPerLine != 0)
            {
                PrepareAttributeLayout((prefix.Length > 0 ? Encoding.UTF8.GetCharCount(prefix) + 1 : 0) + Encoding.UTF8.GetCharCount(local));
            }

            var prefixed = prefix.Length > 0 ? prefix.Length + 1 : 0;
            Ensure(prefixed + local.Length + 1);
            var destination = _memory.Span[_buffered..];
            destination[0] = (byte)'<';
            if (prefixed > 0)
            {
                prefix.CopyTo(destination[1..]);
                destination[prefixed] = (byte)':';
            }

            local.CopyTo(destination[(prefixed + 1)..]);
            _buffered += prefixed + local.Length + 1;
        }

        /// <summary>
        /// Writes <paramref name="slice"/> or a numeric character reference when required.
        /// </summary>
        /// <param name="slice">The UTF-8 encoding of <paramref name="cp"/>.</param>
        /// <param name="cp">The Unicode code point.</param>
        internal void WriteValueSlice(ReadOnlySpan<byte> slice, int cp)
        {
            if (cp is 0)
            {
                throw XmlException.Create("Illegal character in XML value.");
            }

            if (_version is XmlVersion.Version11)
            {
                if (!XmlChars.IsXml11Char(cp))
                {
                    throw XmlException.Create("Illegal character in XML value.");
                }

                if (XmlChars.IsXml11RestrictedChar(cp) || cp is 0x85 or 0x2028)
                {
                    // RestrictedChar must be a reference. NEL and LS are legal literals but would be
                    // read back as LF (XML 1.1 section 2.11), so they are written as references too.
                    WriteNcr(cp);
                    return;
                }
            }
            else if (!XmlChars.IsXml10Char(cp))
            {
                throw XmlException.Create("Illegal character in XML value.");
            }

            WriteRaw(slice);
        }

        #endregion

    }

}
