namespace CloudNimble.XmlEssentials.SourceGeneration
{

    /// <summary>
    /// The names of the pipeline steps of <see cref="SerializerGenerator"/> that feed an output.
    /// </summary>
    /// <remarks>
    /// Each output is fed by one named step, so a run with step tracking on says, by name, whether each output ran
    /// again or was taken from the cache.
    /// </remarks>
    internal static class TrackingNames
    {

        #region Fields

        /// <summary>
        /// The diagnostics found while the contexts were built, which the diagnostics output reports.
        /// </summary>
        internal const string ContextDiagnostics = "ContextDiagnostics";

        /// <summary>
        /// The specs of the contexts, which the source output writes.
        /// </summary>
        internal const string ContextSpecs = "ContextSpecs";

        /// <summary>
        /// The call sites, the specs of the contexts, and whether interceptors are on, which the interceptor output writes.
        /// </summary>
        internal const string InterceptorInputs = "InterceptorInputs";

        #endregion

    }

}
