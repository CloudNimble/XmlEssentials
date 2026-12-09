using System;
using System.IO;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Finds the documents in the <c>artifacts</c> folder that the samples read.
    /// </summary>
    /// <remarks>
    /// The build copies the <c>artifacts</c> folder next to the assembly, so a sample, a test, or your own copy of a sample
    /// finds the same file wherever it runs.
    /// </remarks>
    public static class SampleArtifacts
    {

        #region Public Methods

        /// <summary>
        /// Gets the full path of an artifact.
        /// </summary>
        /// <param name="relativePath">The path of the file under <c>artifacts</c>, with forward slashes, such as <c>orders/purchase-order.xml</c>.</param>
        /// <returns>The full path of the file in the output folder.</returns>
        /// <exception cref="ArgumentException"><paramref name="relativePath"/> is <see langword="null"/>, empty, or white space.</exception>
        public static string GetPath(string relativePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

            return Path.Combine(AppContext.BaseDirectory, "artifacts", relativePath);
        }

        #endregion

    }

}
