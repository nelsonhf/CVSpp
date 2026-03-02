using CVSpp;

namespace UnitTests.Cvspp
{
    public class HeaderTests
    {
        public class MalformedHeaderTests
        {
            [Fact]
            public void EmptyHeader_NotValid()
            {
                string headerLine = string.Empty;
                var header = new Header(headerLine);
                Assert.False(header.IsValid);
            }

            [Fact]
            public void HeaderWithOnlySpaces_NotValid()
            {
                var headerLine = new string(' ', 20);
                var header = new Header(headerLine);
                Assert.False(header.IsValid);
            }
        }

        public class ValidHeaderTests
        {
            [Fact]
            public void HeaderWithOneField_ValidNoDelimiterHeaderHasField()
            {
                var headerLine = new string("name");
                var header = new Header(headerLine);
                Assert.True(header.IsValid);
                Assert.Null(header.Delimiter);
                Assert.Single(header.Fields);
                Assert.Equal("name", header.Fields.First().Name);
            }

            [Theory]
            [InlineData(Header.Comma, new string[] { "name", "address" })]
            [InlineData(Header.Tab, new string[] { "name", "address", "city" })]
            [InlineData(Header.Pipe, new string[] { "name", "address", "city", "state" })]
            [InlineData(Header.Semicolon, new string[] { "name", "address", "city", "state", "country" })]
            public void HeaderWithManyFields_ValidDelimiterIsCorrectHeaderHasFieldsInOrder(char delimiter, string[] fields)
            {
                var headerLine = string.Join(delimiter, fields);
                var header = new Header(headerLine);
                Assert.True(header.IsValid);
                Assert.Equal(expected:delimiter, actual:header.Delimiter);
                Assert.Equal(expected:fields.Length, actual:header.Fields.Count());
                Assert.Equal(expected:fields, actual: header.Fields.Select(f => f.Name));
            }
        }
    }
}
