using CVSpp;
using System.Diagnostics;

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
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithOnlySpaces_NotValid()
            {
                var headerLine = new string(' ', 20);
                var header = new Header(headerLine);
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithTwoRepetitionsForSameFieldAndNoDelimiter_NotValid()
            {
                var header = new Header("name[][]");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithTwoRepetitionsForSameFieldFirstWithExplicitDelimiter_NotValid()
            {
                var header = new Header("name[|][]");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithTwoRepetitionsForSameFieldSecondWithDelimiter_NotValid()
            {
                var header = new Header("name[][|]");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithTwoRepetitionsForSameFieldBothWithDelimiters_NotValid()
            {
                var header = new Header("name[|][|]");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithTwoRepetitionsForSameFieldWithDifferentDelimiters_NotValid()
            {
                var header = new Header("name[|][%]");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithDelimiterAsLastCharacter_NotValid()
            {
                var header = new Header("name,");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithMultipleFieldsAndDelimiterAsLastCharacter_NotValid()
            {
                var header = new Header("name,address[],city,");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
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
                Assert.Equal(expected: "name", actual: header.Fields.First().Name);
                Assert.False(header.Fields.First().IsRepeatable);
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
                Assert.Equal(expected: delimiter, actual: header.Delimiter);
                Assert.Equal(expected: fields.Length, actual: header.Fields.Count());
                Assert.Equal(expected: fields, actual: header.Fields.Select(f => f.Name));
                foreach (var field in header.Fields)
                {
                    Assert.False(field.IsRepeatable);
                }
            }

            [Theory]
            // space before field name
            [InlineData(Header.Comma, new string[] { "name", " address" })]
            // space before and after field name
            [InlineData(Header.Tab, new string[] { "name", "address ", " city " })]
            // space after field name and space between field names
            [InlineData(Header.Pipe, new string[] { "name  ", "address", "city   state" })]
            // space between field names and multiple spaces between field names
            [InlineData(Header.Semicolon, new string[] { "name", "address city      state", "country" })]
            public void HeaderWithFieldsWithSpaces_ValidDelimiterIsCorrectHeaderHasFieldsInOrderAndSpacesPreserved(char delimiter, string[] fields)
            {
                var headerLine = string.Join(delimiter, fields);
                var header = new Header(headerLine);
                Assert.True(header.IsValid);
                Assert.Equal(expected: delimiter, actual: header.Delimiter);
                Assert.Equal(expected: fields.Length, actual: header.Fields.Count());
                Assert.Equal(expected: fields, actual: header.Fields.Select(f => f.Name));
                foreach (var field in header.Fields)
                {
                    Assert.False(field.IsRepeatable);
                }
            }

            [Theory]
            // valid comma delimiter but second field contains a tab character (delimiter not chosen)
            [InlineData(Header.Comma, "name,address\tcity", new string[] { "name", "address\tcity" })]
            // valid comma delimiter (most frequent candidate), but first field contains a tab character (delimiter not chosen)
            [InlineData(Header.Comma, "name\taddress,city,state", new string[] { "name\taddress", "city", "state" })]
            // valid comma delimiter (most frequent candidate), but multiple other delimiter candidates are present
            [InlineData(Header.Comma, "name\taddress,city|state,country", new string[] { "name\taddress", "city|state", "country" })]
            // valid tab delimiter (most frequent candidate appearing first), but multiple other delimiter candidates are present
            [InlineData(Header.Tab, "name\taddress,city|state,county;country\tzip", new string[] { "name", "address,city|state,county;country", "zip" })]
            public void HeaderWithManyFieldsAndDelimiters_ValidDelimiterIsFirstCorrectHeaderHasFieldWithDelimiterNotChosen(char delimiter, string headerLine, string[] fields)
            {
                var header = new Header(headerLine);
                Assert.True(header.IsValid);
                Assert.Equal(expected: delimiter, actual: header.Delimiter);
                Assert.Equal(expected: fields.Length, actual: header.Fields.Count());
                Assert.Equal(expected: fields, actual: header.Fields.Select(f => f.Name));
                foreach (var field in header.Fields)
                {
                    Assert.False(field.IsRepeatable);
                }
            }
        }

        public class HeaderWithRepetitionFields
        {
            [Fact]
            public void HeaderWithOneRepetitionFieldWithDefaultDelimiter_NoFieldDelimiterRepetitionDelimiterIsDefaultFieldIsRepeatable()
            {
                var header = new Header("name[]");
                Assert.True(header.IsValid, "Header is not valid");
                Assert.Null(header.Delimiter);
                Assert.Single(header.Fields);
                Assert.Equal(expected: "name", actual: header.Fields.First().Name);
                Assert.True(header.Fields.First().IsRepeatable, "Only field is not repeatable");
                Assert.Equal(expected: IField.DefaultRepetitionDelimiter, actual: (header.Fields.First() as Field)!.RepetitionDelimiter);
            }

            [Fact]
            public void HeaderWithOneRepetitionFieldWithExplicitDelimiter_NoFieldDelimiterFoundRepetitionDelimiterFieldIsRepeatable()
            {
                var header = new Header("name[|]");
                Assert.True(header.IsValid, "Header is not valid");
                Assert.Null(header.Delimiter);
                Assert.Single(header.Fields);
                Assert.Equal(expected: "name", actual: header.Fields.First().Name);
                Assert.True(header.Fields.First().IsRepeatable, "Only field is not repeatable");
                Assert.Equal(expected: '|', actual: (header.Fields.First() as Field)!.RepetitionDelimiter);
            }

            [Fact]
            public void HeaderWithOneRepetitionFieldAndOneNoRepetition_ValidCorrectDelimitersRepetitionAndNames()
            {
                var header = new Header("name[|],address");
                Assert.True(header.IsValid, "Header is not valid");
                Assert.Equal(expected: ',', actual: header.Delimiter);
                Assert.Equal(expected: 2, actual: header.Fields.Count());
                
                var first = header.Fields[0];
                Assert.Equal(expected: "name", actual: first.Name);
                Assert.True(first.IsRepeatable, "first field (name) is parsed as non-repeatable");
                Assert.Equal(expected: '|', (first as Field)!.RepetitionDelimiter);

                var second = header.Fields[1];
                Assert.Equal(expected: "address", actual: second.Name);
                Assert.False(second.IsRepeatable, "second field (address) is parsed as repeatable");
            }

            [Fact]
            public void HeaderWithOneNoRepetitionFieldAndOneRepetition_ValidCorrectDelimitersRepetitionAndNames()
            {
                var header = new Header("name,address[%]");
                Assert.True(header.IsValid, "Header is not valid");
                Assert.Equal(expected: ',', actual: header.Delimiter);
                Assert.Equal(expected: 2, actual: header.Fields.Count());
                
                var first = header.Fields[0];
                Assert.Equal(expected: "name", actual: first.Name);
                Assert.False(first.IsRepeatable, "first field (name) is parsed as repeatable");

                var second = header.Fields[1];
                Assert.Equal(expected: "address", actual: second.Name);
                Assert.True(second.IsRepeatable, "second field (address) is parsed as non-repeatable");
                Assert.Equal(expected: '%', (second as Field)!.RepetitionDelimiter);
            }

            [Fact]
            public void HeaderWithTwoRepetitionFieldsAndSameDelimiter_ValidCorrectDelimitersRepetitionAndNames()
            {
                var header = new Header("name[!],address[!]");
                Assert.True(header.IsValid, "Header is not valid");
                Assert.Equal(expected: ',', actual: header.Delimiter);
                Assert.Equal(expected: 2, actual: header.Fields.Count());
                
                var first = header.Fields[0];
                Assert.Equal(expected: "name", actual: first.Name);
                Assert.True(first.IsRepeatable, "first field (name) is parsed as non-repeatable");
                Assert.Equal(expected: '!', (first as Field)!.RepetitionDelimiter);

                var second = header.Fields[1];
                Assert.Equal(expected: "address", actual: second.Name);
                Assert.True(second.IsRepeatable, "second field (address) is parsed as non-repeatable");
                Assert.Equal(expected: '!', (second as Field)!.RepetitionDelimiter);
            }

            [Fact]
            public void HeaderWithTwoRepetitionFieldsAndDifferentDelimiter_ValidCorrectDelimitersRepetitionAndNames()
            {
                var header = new Header("name[!],address[#]");
                Assert.True(header.IsValid, "Header is not valid");
                Assert.Equal(expected: ',', actual: header.Delimiter);
                Assert.Equal(expected: 2, actual: header.Fields.Count());
                
                var first = header.Fields[0];
                Assert.Equal(expected: "name", actual: first.Name);
                Assert.True(first.IsRepeatable, "first field (name) is parsed as non-repeatable");
                Assert.Equal(expected: '!', (first as Field)!.RepetitionDelimiter);

                var second = header.Fields[1];
                Assert.Equal(expected: "address", actual: second.Name);
                Assert.True(second.IsRepeatable, "second field (address) is parsed as non-repeatable");
                Assert.Equal(expected: '#', (second as Field)!.RepetitionDelimiter);
            }

            [Fact]
            public void HeaderWithAMixOfRepetitionFieldsAndDelimiter_ValidCorrectDelimitersRepetitionAndNames()
            {
                var header = new Header("name[!],address,city,state[*],county,country[-]");
                Assert.True(header.IsValid, "Header is not valid");
                Assert.Equal(expected: ',', actual: header.Delimiter);
                Assert.Equal(expected: 6, actual: header.Fields.Count());
                
                var first = header.Fields[0];
                Assert.Equal(expected: "name", actual: first.Name);
                Assert.True(first.IsRepeatable, "first field (name) is parsed as non-repeatable");
                Assert.Equal(expected: '!', (first as Field)!.RepetitionDelimiter);

                var second = header.Fields[1];
                Assert.Equal(expected: "address", actual: second.Name);
                Assert.False(second.IsRepeatable, "second field (address) is parsed as repeatable");

                var third = header.Fields[2];
                Assert.Equal(expected: "city", actual: third.Name);
                Assert.False(third.IsRepeatable, "third field (city) is parsed as repeatable");

                var fourth = header.Fields[3];
                Assert.Equal(expected: "state", actual: fourth.Name);
                Assert.True(fourth.IsRepeatable, "fourth field (state) is parsed as non-repeatable");
                Assert.Equal(expected: '*', (fourth as Field)!.RepetitionDelimiter);

                var fifth = header.Fields[4];
                Assert.Equal(expected: "county", actual: fifth.Name);
                Assert.False(fifth.IsRepeatable, "fifth field (county) is parsed as repeatable");

                var sixth = header.Fields[5];
                Assert.Equal(expected: "country", actual: sixth.Name);
                Assert.True(sixth.IsRepeatable, "sixth field (country) is parsed as non-repeatable");
                Assert.Equal(expected: '-', (sixth as Field)!.RepetitionDelimiter);
            }
        }
    }
}
