using System;
using System.IO;
using CloudNimble.XmlEssentials.Samples;

namespace CloudNimble.XmlEssentials.Tests.Samples
{

    /// <summary>
    /// Gives a test a folder of its own for the files a sample writes, and deletes it afterwards.
    /// </summary>
    /// <remarks>
    /// A sample that writes or edits a file gets a path in this folder, never a path in <c>artifacts</c>, so the artifacts stay
    /// as they are checked in.
    /// </remarks>
    internal sealed class SampleFolder : IDisposable
    {

        #region Properties

        /// <summary>
        /// Gets the full path of the folder.
        /// </summary>
        public string FullPath { get; } = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"xmlessentials-samples-{Guid.NewGuid():N}")).FullName;

        #endregion

        #region Public Methods

        /// <summary>
        /// Copies an artifact into the folder.
        /// </summary>
        /// <param name="relativePath">The path of the artifact under <c>artifacts</c>.</param>
        /// <returns>The full path of the copy.</returns>
        public string Copy(string relativePath)
        {
            var destination = GetPath(Path.GetFileName(relativePath));
            File.Copy(SampleArtifacts.GetPath(relativePath), destination);
            return destination;
        }

        /// <summary>
        /// Deletes the folder and everything in it.
        /// </summary>
        public void Dispose()
        {
            Directory.Delete(FullPath, recursive: true);
        }

        /// <summary>
        /// Gets the full path of a file in the folder.
        /// </summary>
        /// <param name="fileName">The name of the file.</param>
        /// <returns>The full path of the file.</returns>
        public string GetPath(string fileName)
        {
            return Path.Combine(FullPath, fileName);
        }

        /// <summary>
        /// Reads a file in the folder as UTF-8 text.
        /// </summary>
        /// <param name="fileName">The name of the file.</param>
        /// <returns>The text of the file.</returns>
        public string ReadAllText(string fileName)
        {
            return File.ReadAllText(GetPath(fileName));
        }

        #endregion

    }

}
