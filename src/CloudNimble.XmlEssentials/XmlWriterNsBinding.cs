namespace CloudNimble.Text.Xml
{

    /// <summary>
    /// One xmlns declaration written by <see cref="Utf8XmlWriter"/>.
    /// </summary>
    internal readonly struct XmlWriterNsBinding
    {

        #region Public Properties

        /// <summary>
        /// Gets the element depth that owns this declaration.
        /// </summary>
        public int Depth { get; }

        /// <summary>
        /// Gets what the namespace URI of a name was last found equal to: an <see cref="XmlDocument"/> or a string, or
        /// <see langword="null"/>.
        /// </summary>
        /// <remarks>
        /// A name that comes with the same owner and <see cref="Token"/> has these bytes, so it is known to be in this
        /// namespace without reading them again. A document holds one copy of each URI that every element under a binding
        /// points to, and a tree of nodes holds one string, so a URI is compared once and not once for each name.
        /// </remarks>
        public object? Owner { get; }

        /// <summary>
        /// Gets the prefix, or empty for the default xmlns.
        /// </summary>
        public byte[] Prefix { get; }

        /// <summary>
        /// Gets where in <see cref="Owner"/> the URI is: the offset of a document's copy, or zero for a string.
        /// </summary>
        public int Token { get; }

        /// <summary>
        /// Gets the namespace URI, or empty when unbound.
        /// </summary>
        public byte[] Uri { get; }

        /// <summary>
        /// Gets the <see cref="XmlNameHash"/> of <see cref="Uri"/>, taken once when the binding is declared.
        /// </summary>
        public int UriHash { get; }

        #endregion

        #region Constructors

        /// <summary>
        /// Creates a writer namespace binding.
        /// </summary>
        /// <param name="depth">The owning element depth.</param>
        /// <param name="prefix">The prefix bytes.</param>
        /// <param name="uri">The URI bytes.</param>
        public XmlWriterNsBinding(int depth, byte[] prefix, byte[] uri)
            : this(depth, prefix, uri, XmlNameHash.Compute(uri), null, 0)
        {
        }

        /// <summary>
        /// Creates a writer namespace binding with everything it holds.
        /// </summary>
        /// <param name="depth">The owning element depth.</param>
        /// <param name="prefix">The prefix bytes.</param>
        /// <param name="uri">The URI bytes.</param>
        /// <param name="uriHash">The hash of <paramref name="uri"/>.</param>
        /// <param name="owner">What the URI was last found equal to, or <see langword="null"/>.</param>
        /// <param name="token">Where in <paramref name="owner"/> the URI is.</param>
        private XmlWriterNsBinding(int depth, byte[] prefix, byte[] uri, int uriHash, object? owner, int token)
        {
            Depth = depth;
            Owner = owner;
            Prefix = prefix;
            Token = token;
            Uri = uri;
            UriHash = uriHash;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Returns this binding, recording that its URI is the one <paramref name="owner"/> holds at <paramref name="token"/>.
        /// </summary>
        /// <param name="owner">An <see cref="XmlDocument"/> or a string.</param>
        /// <param name="token">Where in <paramref name="owner"/> the URI is.</param>
        /// <returns>The binding with the owner and token.</returns>
        public XmlWriterNsBinding WithOwner(object owner, int token)
        {
            return new XmlWriterNsBinding(Depth, Prefix, Uri, UriHash, owner, token);
        }

        #endregion

    }

}
