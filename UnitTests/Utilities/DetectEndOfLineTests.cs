using System.Text;
using Utilities;

namespace UnitTests.Utilities
{
    // TODO: Test for explicit encodings, e.g. Unicode, ASCII, UTF8
    public class DetectEndOfLineTests
    {
        /// <summary>
        /// Represents a memory stream that is intended to be read-only.
        /// </summary>
        /// <remarks>
        /// This class is designed to restrict read operations on the underlying memory buffer.
        /// It overrides the CanRead property to indicate that reading is not supported.
        /// Attempting to read from this stream may result in an exception.
        /// </remarks>
        private class ReadOnlyStream : MemoryStream
        {
            public override bool CanRead { get; } = false;
            public ReadOnlyStream(byte[] buffer, bool writable)
            {
                new MemoryStream(buffer, writable);
            }
        }

        public class NoEndOfLinerTests
        {
            [Fact]
            public void CannotReadFileStream_ReturnNull()
            {
                var data = new byte[] { 0, 1, 2, 3, 6, 5, 4 };
                using (var stream = new ReadOnlyStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Null(result);
                }
            }

            [Fact]
            public void EmptyStream_ReturnNull()
            {
                var data = new byte[] { };
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Null(result);
                }
            }

            [Fact]
            public void DataWithoutEndOfLine_ReturnNull()
            {
                var data = Encoding.UTF8.GetBytes("abcdef");
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Null(result);
                }
            }

            /// <summary>
            /// "Long data" refers to a scenario where the input data is significantly larger than the buffer size used for reading.
            /// </summary>
            [Fact]
            public void LongDataWithoutEndOfFile_ReturnNull()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuvwxyz");
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream, bufferSize: 20);
                    Assert.Null(result);
                }
            }

            [Fact]
            public void DataWithCRInTheMiddleAndNoOtherEndOfLine_ReturnNull()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghij" + FileUtilities.CR + "klmnopqrstuvwxyz");
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Null(result);
                }
            }

            [Fact]
            public void DataWithCRAtTheEnd_ReturnNull()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuvwxyz" + FileUtilities.CR);
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Null(result);
                }
            }

            [Fact]
            public void DataWithCRAtTheBufferEnd_ReturnNull()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuvwxyz" + FileUtilities.CR);
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream, bufferSize: data.Length);
                    Assert.Null(result);
                }
            }
        }

        public class EndOfLineIsLFTests
        {
            [Fact]
            public void DataWithLFInTheMiddle_ReturnLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopq" + FileUtilities.LF + "rstuvwxyz");
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Equal(FileUtilities.LF, result);
                }
            }

            [Fact]
            public void DataWithLFAtTheEnd_ReturnLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuvwxyz" + FileUtilities.LF);
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Equal(FileUtilities.LF, result);
                }
            }

            [Fact]
            public void DataWithLFAtTheBufferEndAndCRBeforeLFButNotRightBeforeIt_ReturnLF()
            {
                var data = Encoding.UTF8.GetBytes("a" + FileUtilities.CR + "bcdefghijklmnopqrstuvwxyz" + FileUtilities.LF);
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream, bufferSize: data.Length);
                    Assert.Equal(FileUtilities.LF, result);
                }
            }

            [Fact]
            public void DataWithLFInTheMiddleAndCRBeforeLFButNotRightBeforeIt_ReturnLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghi" + FileUtilities.CR + "jklmnopq" + FileUtilities.LF + "rstuvwxyz");
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Equal(FileUtilities.LF, result);
                }
            }

            [Fact]
            public void DataWithLFAtTheEndAndCRBeforeLFButNotRightBeforeIt_ReturnLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuv" + FileUtilities.CR + "wxyz" + FileUtilities.LF);
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Equal(FileUtilities.LF, result);
                }
            }

            [Fact]
            public void DataWithLFInTheMiddleAndCRAfterLF_ReturnLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopq" + FileUtilities.LF + "rstuvw" + FileUtilities.CR + "xyz");
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Equal(FileUtilities.LF, result);
                }
            }

            [Fact]
            public void DataWithLFAtTheBufferEnd_ReturnLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuvwxyz" + FileUtilities.LF);
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream, bufferSize: data.Length);
                    Assert.Equal(FileUtilities.LF, result);
                }
            }
        }

        public class EndOfLineIsCRLFTests
        {
            [Fact]
            public void DataWithCRLFInTheMiddle_ReturnCRLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopq" + FileUtilities.CRLF + "rstuvwxyz");
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Equal(FileUtilities.CRLF, result);
                }
            }

            [Fact]
            public void DataWithCRLFAtTheEnd_ReturnCRLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuvwxyz" + FileUtilities.CRLF);
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream);
                    Assert.Equal(FileUtilities.CRLF, result);
                }
            }

            [Fact]
            public void DataWithCRLFAtTheBufferEnd_ReturnCRLF()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuvwxyz" + FileUtilities.CRLF);
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream, bufferSize: data.Length);
                    Assert.Equal(FileUtilities.CRLF, result);
                }
            }

            [Fact]
            public void DataWithSplitCRLF_ReturnCRLF()
            {
                // UTF-8 encoding uses 2 bytes per character, so the CRLF sequence will be split across two buffer
                // reads when the buffer size is set to 40 bytes (20 characters).
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrs" + FileUtilities.CRLF + "tuvwxyz");
                using (var stream = new MemoryStream(data, false))
                {
                    string? result = FileUtilities.DetectEndOfLine(stream, bufferSize: 40);
                    Assert.Equal(FileUtilities.CRLF, result);
                }
            }
        }

        public class OtherTests
        {
            [Fact]
            public void StreamPositionReturnsToOriginalPosition()
            {
                var data = Encoding.UTF8.GetBytes("abcdefghijklmnopqrstuvwxyz" + FileUtilities.CRLF);
                using (var stream = new MemoryStream(data, false))
                {
                    var originalPosition = stream.Position;
                    FileUtilities.DetectEndOfLine(stream);
                    Assert.Equal(originalPosition, stream.Position);
                }
            }
        }
    }
}
