using System;
using System.Buffers;
using System.IO;
using System.IO.Pipelines;
using System.Threading.Tasks;
using CloudNimble.Text.Xml;

namespace CloudNimble.XmlEssentials.Samples
{

    /// <summary>
    /// Sample 22: reads a file block by block, and a request body as it arrives, with <see cref="Utf8XmlReader"/>, without
    /// holding the whole document in memory.
    /// </summary>
    public static class ReadFromSequencesAndStreams
    {

        #region Public Methods

        /// <summary>
        /// Lists the titles in a feed by reading the file in 4 KB blocks, carrying the reader's state from one block to the next.
        /// </summary>
        /// <param name="path">The path of an RSS feed, such as <c>artifacts/feeds/engineering-blog.rss</c>.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <exception cref="XmlException">The feed is not well formed, for example because it was cut off.</exception>
        public static void Run(string path, TextWriter output)
        {
            using FileStream file = File.OpenRead(path);
            byte[] buffer = new byte[4096];
            Span<byte> scratch = stackalloc byte[1024];
            int buffered = 0;
            bool isFinalBlock = false;
            var state = new XmlReaderState();

            // What the application knows about its place in the document. A token and the one after it can arrive in different blocks.
            bool inTitle = false;

            while (!isFinalBlock)
            {
                int read = file.Read(buffer, buffered, buffer.Length - buffered);
                buffered += read;
                isFinalBlock = read == 0;

                var reader = new Utf8XmlReader(buffer.AsSpan(0, buffered), scratch, isFinalBlock, state);
                while (reader.Read())
                {
                    switch (reader.TokenType)
                    {
                        case XmlTokenType.StartElement:
                            inTitle = reader.LocalNameEquals("title"u8);
                            break;

                        case XmlTokenType.EndElement:
                            inTitle = false;
                            break;

                        case XmlTokenType.Text when inTitle:
                            output.WriteLine(reader.GetString());
                            break;
                    }
                }

                // Keep the bytes the reader did not consume. They are the start of a token that has not arrived in full.
                state = reader.CurrentState;
                int consumed = (int)reader.BytesConsumed;
                buffer.AsSpan(consumed, buffered - consumed).CopyTo(buffer);
                buffered -= consumed;

                // A full buffer with nothing consumed means the next token is larger than the buffer.
                if (buffered == buffer.Length)
                {
                    Array.Resize(ref buffer, buffer.Length * 2);
                }
            }

            output.WriteLine($"Largest buffer needed: {buffer.Length} bytes");
        }

        /// <summary>
        /// Counts the readings in an HTTP request body from its <see cref="PipeReader"/>, the way an ASP.NET Core endpoint
        /// receives it, reading each block as it arrives.
        /// </summary>
        /// <param name="body">The request body.</param>
        /// <param name="output">The writer that receives what the sample prints.</param>
        /// <returns>A task that completes when the body has been read.</returns>
        /// <exception cref="XmlException">The body is not well formed, for example because the client disconnected.</exception>
        public static async Task ReadRequestBody(PipeReader body, TextWriter output)
        {
            var state = new XmlReaderState();
            int readings = 0;

            while (true)
            {
                ReadResult result = await body.ReadAsync();
                SequencePosition consumed = CountReadings(result.Buffer, result.IsCompleted, ref state, ref readings);
                body.AdvanceTo(consumed, result.Buffer.End);

                if (result.IsCompleted)
                {
                    break;
                }
            }

            await body.CompleteAsync();
            output.WriteLine($"Received {readings} readings");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Counts the readings that are complete in one block of a request body.
        /// </summary>
        /// <param name="block">The bytes the body holds so far.</param>
        /// <param name="isFinalBlock"><see langword="true"/> when the body has ended.</param>
        /// <param name="state">The reader state from the previous block, replaced with the state after this one.</param>
        /// <param name="readings">The number of readings so far.</param>
        /// <returns>The position up to which the reader is done with the block.</returns>
        private static SequencePosition CountReadings(ReadOnlySequence<byte> block, bool isFinalBlock, ref XmlReaderState state, ref int readings)
        {
            var reader = new Utf8XmlReader(block, isFinalBlock, state);
            while (reader.Read())
            {
                if (reader.TokenType is XmlTokenType.StartElement && reader.LocalNameEquals("Reading"u8))
                {
                    readings++;
                }
            }

            state = reader.CurrentState;
            return reader.Position;
        }

        #endregion

    }

}
