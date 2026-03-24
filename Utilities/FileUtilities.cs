using System.Text;

namespace Utilities
{
    static public class FileUtilities
    {
        public const string CRLF = "\r\n";
        public const string CR = "\r";
        public const string LF = "\n";

        static public int BufferSize { get; set; }

        // TODO: Support for other explicit encodings besides UTF-8, e.g. ASCII, Unicode
        /// <summary>
        /// Detects the end-of-line sequence used in the provided stream and returns it as a string.
        /// </summary>
        /// <param name="stream">The stream to analyze for end-of-line sequences. Must be readable.</param>
        /// <param name="encoding">The encoding used in the stream. UTF-8 is the default.</param>
        /// <param name="bufferSize">Size of the buffer used to read the stream. Default is 1024.</param>
        /// <returns>
        /// A string representing the detected end-of-line sequence (such as "\r\n" or "\n").
        /// Returns null if no end-of-line sequence is found or if the stream is not readable.
        /// </returns>
        /// <remarks>
        /// The method reads from the current position of the stream and searches for common
        /// end-of-line sequences. It supports detection of CRLF ("\r\n") and LF ("\n").
        /// The stream's position may be advanced during the operation.
        /// IMPORTANT: Only UTF-8 is currently supported
        /// </remarks>
        public static string? DetectEndOfLine(this Stream stream, Encoding? encoding = null, int bufferSize = 1024)
        {
            var buffer = new byte[bufferSize];
            string data;

            if (encoding != null && encoding != Encoding.UTF8)
            {
                throw new ArgumentException(nameof(encoding), $"{encoding} is not currently supported, only UTF-8");
            }

            encoding ??= Encoding.UTF8;

            // stream must be readable
            if (!stream.CanRead)
            {
                return null;
            }

            var originalPosition = stream.Position;
            stream.Position = 0;

            try
            {
                while (true)
                {
                    long bytesToRead = Math.Min(stream.Length - stream.Position, bufferSize);

                    // Read the stream until the end or until finding an end of line sequence
                    int bytesRead = stream.Read(buffer, 0, (int)bytesToRead);
                    if (bytesRead == 0)
                    {
                        return null;
                    }

                    data = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    if (data.Contains(CRLF))
                    {
                        return CRLF;
                    }

                    if (data.Contains(LF))
                    {
                        return LF;
                    }

                    if (data.Contains(CR))
                    {
                        int dataSize = data.Length;
                        if (data.IndexOf(CR, 0, dataSize) < dataSize - 1)
                        {
                            return null; // CR not followed by LF is not a valid End-of-Line sequence.
                        }

                        // Edge case.
                        // CR is the last character in the buffer.
                        // Try to read the next character in the file.
                        // If it doesn't exist, the file ended with a CR, which is an error.
                        // If it exists and it is not a LF, it is an error.
                        // If it is LF, then the separator is CRLF, and it split when we read the buffer
                        var nextChar = new byte[1];
                        int bytesReadHere = stream.Read(nextChar, 0, 1);
                        if (bytesReadHere == 0 || nextChar[0] != CRLF[1])
                        {
                            return null; // CR not followed by LF is not a valid End-of-Line sequence.
                        }
                        else
                        {
                            return CRLF;
                        }
                    }

                    // It was a very long line. Keep searching.
                }
            }
            finally
            {
                stream.Position = originalPosition;
            }

        }
        public static string? ReadLine(this Stream stream, string endOfLine)
        {
            return null;
        }
    }
}
