using CVSpp;
using CVSpp.Interfaces;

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
            public void HeaderWithTwoRepetitionsForSameFieldLastWithDelimiter_NotValid()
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
            public void HeaderWithEmptyName_NotValid()
            {
                var header = new Header("name,,city");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Fact]
            public void HeaderWithNameHavingOnlySpaces_NotValid()
            {
                var header = new Header("name,   ,city");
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

            [Fact]
            public void HeaderWithMultipleFieldsAndMissingDelimiter_NotValid()
            {
                var header = new Header("name,address[]city,");
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }
        }

        public class ValidHeadersTests
        {
            public class HeaderWithoutRepetitionOrGroupsTests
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
                    Assert.Null(header.Fields.First().Repetition);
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
                        Assert.Null(field.Repetition);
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
                        Assert.Null(field.Repetition);
                    }
                }

                [Theory]
                // valid comma delimiter but last field contains a tab character (delimiter not chosen)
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
                        Assert.Null(field.Repetition);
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
                    Assert.NotNull(header.Fields.First().Repetition);
                    Assert.Equal(expected: IRepetition.DefaultRepetitionDelimiter, actual: (header.Fields.First() as Field)!.Repetition!.RepetitionDelimiter);
                }

                [Fact]
                public void HeaderWithOneRepetitionFieldWithExplicitDelimiter_NoFieldDelimiterFoundRepetitionDelimiterFieldIsRepeatable()
                {
                    var header = new Header("name[|]");
                    Assert.True(header.IsValid, "Header is not valid");
                    Assert.Null(header.Delimiter);
                    Assert.Single(header.Fields);
                    Assert.Equal(expected: "name", actual: header.Fields.First().Name);
                    Assert.NotNull(header.Fields.First().Repetition);
                    Assert.Equal(expected: '|', actual: (header.Fields.First() as Field)!.Repetition!.RepetitionDelimiter);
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
                    Assert.NotNull(first.Repetition);
                    Assert.Equal(expected: '|', (first as Field)!.Repetition!.RepetitionDelimiter);

                    var last = header.Fields[1];
                    Assert.Equal(expected: "address", actual: last.Name);
                    Assert.Null(last.Repetition);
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
                    Assert.Null(first.Repetition);

                    var last = header.Fields[1];
                    Assert.Equal(expected: "address", actual: last.Name);
                    Assert.NotNull(last.Repetition);
                    Assert.Equal(expected: '%', (last as Field)!.Repetition!.RepetitionDelimiter);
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
                    Assert.NotNull(first.Repetition);
                    Assert.Equal(expected: '!', (first as Field)!.Repetition!.RepetitionDelimiter);

                    var last = header.Fields[1];
                    Assert.Equal(expected: "address", actual: last.Name);
                    Assert.NotNull(last.Repetition);
                    Assert.Equal(expected: '!', (last as Field)!.Repetition!.RepetitionDelimiter);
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
                    Assert.NotNull(first.Repetition);
                    Assert.Equal(expected: '!', (first as Field)!.Repetition!.RepetitionDelimiter);

                    var last = header.Fields[1];
                    Assert.Equal(expected: "address", actual: last.Name);
                    Assert.NotNull(last.Repetition);
                    Assert.Equal(expected: '#', (last as Field)!.Repetition!.RepetitionDelimiter);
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
                    Assert.NotNull(first.Repetition);
                    Assert.Equal(expected: '!', (first as Field)!.Repetition!.RepetitionDelimiter);

                    var last = header.Fields[1];
                    Assert.Equal(expected: "address", actual: last.Name);
                    Assert.Null(last.Repetition);

                    var third = header.Fields[2];
                    Assert.Equal(expected: "city", actual: third.Name);
                    Assert.Null(third.Repetition);

                    var fourth = header.Fields[3];
                    Assert.Equal(expected: "state", actual: fourth.Name);
                    Assert.NotNull(fourth.Repetition);
                    Assert.Equal(expected: '*', (fourth as Field)!.Repetition!.RepetitionDelimiter);

                    var fifth = header.Fields[4];
                    Assert.Equal(expected: "county", actual: fifth.Name);
                    Assert.Null(fifth.Repetition);

                    var sixth = header.Fields[5];
                    Assert.Equal(expected: "country", actual: sixth.Name);
                    Assert.NotNull(sixth.Repetition);
                    Assert.Equal(expected: '-', (sixth as Field)!.Repetition!.RepetitionDelimiter);
                }
            }

            public class HeaderWithGroupFields
            {
                [Fact]
                public void HeaderWithSimpleGroupField_DefaultDelimiterCorrectNames()
                {
                    var header = new Header("name(first^last)");
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
                    Assert.Null(header.Delimiter);
                    Assert.Single(header.Fields);
                    Assert.Equal(expected: "name", actual: header.Fields.First().Name);
                    Assert.Null(header.Fields.First().Repetition);
                    Assert.Equal(expected: IComposition.DefaultComponentDelimiter, actual: header.Fields.First().Components!.Delimiter);
                }
            }
            public class HeaderWithRepetitionAndGroupFields
            {
                [Fact(Skip = "AI generated. Needs review.")]
                public void HeaderWithGroupFieldWithRepetition_DefaultDelimiterCorrectNames()
                {
                    var header = new Header("name[|](first^last)");
                    Assert.True(header.IsValid, "Header is not valid");
                    Assert.Null(header.Delimiter);
                    Assert.Single(header.Fields);
                    Assert.Equal(expected: "name", actual: header.Fields.First().Name);

                    var repetition = header.Fields.First().Repetition;
                    Assert.NotNull(repetition);
                    Assert.Equal(expected: '|', actual: repetition!.RepetitionDelimiter);
                }
            }
        }

        public class DetectDelimiterTests
        {
            public class SyntaxErrorInRepetitionOrGroupTests
            {
            }
            public class NoRepetitionOrGroupFieldsTests
            {
                [Fact]
                public void HeaderWithOneField_NoDelimiter()
                {
                    var detectedDelimiter = Header.DetectDelimiter("name");
                    Assert.Null(detectedDelimiter);
                }

                [Theory]
                [InlineData("name,address,city", ',')]
                [InlineData("name\taddress\tcity", '\t')]
                [InlineData("name|address|city", '|')]
                [InlineData("name;address;city", ';')]
                public void HeaderWithManyFields_ValidDelimiterIsCorrect(string headerLine, char delimiter)
                {
                    var detectedDelimiter = Header.DetectDelimiter(headerLine);
                    Assert.Equal(expected: delimiter, actual: detectedDelimiter);
                }

                [Theory]
                [InlineData("name\\,address\tcity", '\t')]
                [InlineData("name,address\\|city", ',')]
                [InlineData("name\\,address\\|city;state", ';')]
                [InlineData("name\\,address\\|city;state,country", ';')]
                [InlineData("name\\,address\\|city;state,county|country|zip", '|')]
                public void HeaderWithManyFieldsAndEscapedAndRegularDelimiter_ValidDelimiterIsCorrect(string headerLine, char delimiter)
                {
                    var detectedDelimiter = Header.DetectDelimiter(headerLine);
                    Assert.Equal(expected: delimiter, actual: detectedDelimiter);
                }
            }

            public class RepetitionFieldsWithoutGroupTests
            {
                [Theory]
                [InlineData("name[]", null)]
                [InlineData("name[],address,city", ',')]
                [InlineData("name[|],address,city", ',')]
                [InlineData("name[],address[|],city", ',')]
                [InlineData("name[],address,city[|]", ',')]
                [InlineData("name[|],address[|],city", ',')]
                [InlineData("name[|],address,city[|]", ',')]
                [InlineData("name[],address[|],city[|]", ',')]
                [InlineData("name[],address[|],city[!]", ',')]
                [InlineData("name[],a", ',')] // Check off-by-one error
                [InlineData("name[!],a", ',')]
                [InlineData("name[]\taddress\tcity", '\t')]
                [InlineData("name[|]\taddress\tcity", '\t')]
                [InlineData("name[]\taddress[|]\tcity", '\t')]
                [InlineData("name[]\taddress\tcity[|]", '\t')]
                [InlineData("name[|]\taddress[|]\tcity", '\t')]
                [InlineData("name[|]\taddress\tcity[|]", '\t')]
                [InlineData("name[]\taddress[|]\tcity[|]", '\t')]
                [InlineData("name[]\taddress[|]\tcity[!]", '\t')]
                [InlineData("name[]\ta", '\t')]
                [InlineData("name[;]\ta", '\t')]
                [InlineData("name[];address;city", ';')]
                [InlineData("name[|];address;city", ';')]
                [InlineData("name[];address[|];city", ';')]
                [InlineData("name[];address;city[|]", ';')]
                [InlineData("name[|];address[|];city", ';')]
                [InlineData("name[|];address;city[|]", ';')]
                [InlineData("name[];address[|];city[|]", ';')]
                [InlineData("name[];address[|];city[!]", ';')]
                [InlineData("name[];a", ';')]
                [InlineData("name[,];a", ';')]
                [InlineData("name[]|address|city", '|')]
                [InlineData("name[~]|address|city", '|')]
                [InlineData("name[]|address[~]|city", '|')]
                [InlineData("name[]|address|city[~]", '|')]
                [InlineData("name[~]|address[~]|city", '|')]
                [InlineData("name[~]|address|city[~]", '|')]
                [InlineData("name[]|address[~]|city[~]", '|')]
                [InlineData("name[]|address[~]|city[%]", '|')]
                [InlineData("name[]|a", '|')]
                [InlineData("name[,]|a", '|')]

                public void HeaderWithRepetitionFields_ValidDelimiterIsCorrect(string headerLine, char? delimiter)
                {
                    var detectedDelimiter = Header.DetectDelimiter(headerLine);
                    Assert.Equal(expected: delimiter, actual: detectedDelimiter);
                }
            }

            public class GroupFieldsWithoutRepetitionTests
            {
                [Theory]
                [InlineData("name(first^last),address,city", ',')]
                [InlineData("name(first^last)\taddress\tcity", '\t')]
                [InlineData("name(first^last)|address|city", '|')]
                [InlineData("name(first^last);address;city", ';')]
                [InlineData("name^(first^last),address,city", ',')]
                [InlineData("name^(first^last)\taddress\tcity", '\t')]
                [InlineData("name^(first^last)|address|city", '|')]
                [InlineData("name^(first^last);address;city", ';')]
                [InlineData("name$(first$last),address,city", ',')]
                [InlineData("name$(first$last)\taddress\tcity", '\t')]
                [InlineData("name$(first$last)|address|city", '|')]
                [InlineData("name$(first$last);address;city", ';')]
                [InlineData("name%(first%last),address,city", ',')]
                [InlineData("name%(first%last)\taddress\tcity", '\t')]
                [InlineData("name%(first%last)|address|city", '|')]
                [InlineData("name%(first%last);address;city", ';')]
                public void HeaderWithGroupField_ValidDelimiterIsCorrect(string headerLine, char delimiter)
                {
                    var detectedDelimiter = Header.DetectDelimiter(headerLine);
                    Assert.Equal(expected: delimiter, actual: detectedDelimiter);
                }
            }

            public class RepetitionFieldsWithGroupTests
            {
                [Theory]
                [InlineData("name[](first^last),address,city", ',')]
                [InlineData("name[](first^last)\taddress\tcity", '\t')]
                [InlineData("name[](first^last)|address|city", '|')]
                [InlineData("name[](first^last);address;city", ';')]
                [InlineData("name[|](first^last),address,city", ',')]
                [InlineData("name[|](first^last)\taddress\tcity", '\t')]
                [InlineData("name[|](first^last)|address|city", '|')]
                [InlineData("name[|](first^last);address;city", ';')]
                [InlineData("name[]^(first^last),address,city", ',')]
                [InlineData("name[]^(first^last)\taddress\tcity", '\t')]
                [InlineData("name[]^(first^last)|address|city", '|')]
                [InlineData("name[]^(first^last);address;city", ';')]
                [InlineData("name[|]^(first^last),address,city", ',')]
                [InlineData("name[|]^(first^last)\taddress\tcity", '\t')]
                [InlineData("name[|]^(first^last)|address|city", '|')]
                [InlineData("name[|]^(first^last);address;city", ';')]
                [InlineData("name[]$(first$last),address,city", ',')]
                [InlineData("name[]$(first$last)\taddress\tcity", '\t')]
                [InlineData("name[]$(first$last)|address|city", '|')]
                [InlineData("name[]$(first$last);address;city", ';')]
                [InlineData("name[|]$(first$last),address,city", ',')]
                [InlineData("name[|]$(first$last)\taddress\tcity", '\t')]
                [InlineData("name[|]$(first$last)|address|city", '|')]
                [InlineData("name[|]$(first$last);address;city", ';')]
                [InlineData("name[]%(first%last),address,city", ',')]
                [InlineData("name[]%(first%last)\taddress\tcity", '\t')]
                [InlineData("name[]%(first%last)|address|city", '|')]
                [InlineData("name[]%(first%last);address;city", ';')]
                [InlineData("name[|]%(first%last),address,city", ',')]
                [InlineData("name[|]%(first%last)\taddress\tcity", '\t')]
                [InlineData("name[|]%(first%last)|address|city", '|')]
                [InlineData("name[|]%(first%last);address;city", ';')]
                public void HeaderWithRepetitionAndGroupField_ValidDelimiterIsCorrect(string headerLine, char delimiter)
                {
                    var detectedDelimiter = Header.DetectDelimiter(headerLine);
                    Assert.Equal(expected: delimiter, actual: detectedDelimiter);
                }
            }

            public class RepetitionFieldsWithCompositeGroupTests
            {
                [Theory]
                [InlineData("name[](first+(original+american)+(original+american)^last),address,city", ',')]
                [InlineData("name[](first+(original+american)^last)\taddress\tcity", '\t')]
                [InlineData("name[](first+(original+american)^last)|address|city", '|')]
                [InlineData("name[](first+(original+american)^last);address;city", ';')]
                [InlineData("name[|](first+(original+american)^last),address,city", ',')]
                [InlineData("name[|](first+(original+american)^last)\taddress\tcity", '\t')]
                [InlineData("name[|](first+(original+american)^last)|address|city", '|')]
                [InlineData("name[|](first+(original+american)^last);address;city", ';')]
                [InlineData("name[]^(first+(original+american)^last),address,city", ',')]
                [InlineData("name[]^(first+(original+american)^last)\taddress\tcity", '\t')]
                [InlineData("name[]^(first+(original+american)^last)|address|city", '|')]
                [InlineData("name[]^(first+(original+american)^last);address;city", ';')]
                [InlineData("name[|]^(first+(original+american)^last),address,city", ',')]
                [InlineData("name[|]^(first+(original+american)^last)\taddress\tcity", '\t')]
                [InlineData("name[|]^(first+(original+american)^last)|address|city", '|')]
                [InlineData("name[|]^(first+(original+american)^last);address;city", ';')]
                [InlineData("name[]$(first+(original+american)$last),address,city", ',')]
                [InlineData("name[]$(first+(original+american)$last)\taddress\tcity", '\t')]
                [InlineData("name[]$(first+(original+american)$last)|address|city", '|')]
                [InlineData("name[]$(first+(original+american)$last);address;city", ';')]
                [InlineData("name[|]$(first+(original+american)$last),address,city", ',')]
                [InlineData("name[|]$(first+(original+american)$last)\taddress\tcity", '\t')]
                [InlineData("name[|]$(first+(original+american)$last)|address|city", '|')]
                [InlineData("name[|]$(first+(original+american)$last);address;city", ';')]
                [InlineData("name[]%(first+(original+american)%last),address,city", ',')]
                [InlineData("name[]%(first+(original+american)%last)\taddress\tcity", '\t')]
                [InlineData("name[]%(first+(original+american)%last)|address|city", '|')]
                [InlineData("name[]%(first+(original+american)%last);address;city", ';')]
                [InlineData("name[|]%(first+(original+american)%last),address,city", ',')]
                [InlineData("name[|]%(first+(original+american)%last)\taddress\tcity", '\t')]
                [InlineData("name[|]%(first+(original+american)%last)|address|city", '|')]
                [InlineData("name[|]%(first+(original+american)%last);address;city", ';')]
                [InlineData("name[](first+(original[#]+american)^last),address,city", ',')]
                [InlineData("name[](first+(original[#]+american)^last)\taddress\tcity", '\t')]
                [InlineData("name[](first+(original[#]+american)^last)|address|city", '|')]
                [InlineData("name[](first+(original[#]+american)^last);address;city", ';')]
                [InlineData("name[|](first+(original[#]+american)^last),address,city", ',')]
                [InlineData("name[|](first+(original[#]+american)^last)\taddress\tcity", '\t')]
                [InlineData("name[|](first+(original[#]+american)^last)|address|city", '|')]
                [InlineData("name[|](first+(original[#]+american)^last);address;city", ';')]
                [InlineData("name[]^(first+(original[#]+american)^last),address,city", ',')]
                [InlineData("name[]^(first+(original[#]+american)^last)\taddress\tcity", '\t')]
                [InlineData("name[]^(first+(original[#]+american)^last)|address|city", '|')]
                [InlineData("name[]^(first+(original[#]+american)^last);address;city", ';')]
                [InlineData("name[|]^(first+(original[#]+american)^last),address,city", ',')]
                [InlineData("name[|]^(first+(original[#]+american)^last)\taddress\tcity", '\t')]
                [InlineData("name[|]^(first+(original[#]+american)^last)|address|city", '|')]
                [InlineData("name[|]^(first+(original[#]+american)^last);address;city", ';')]
                [InlineData("name[]$(first+(original[#]+american)$last),address,city", ',')]
                [InlineData("name[]$(first+(original[#]+american)$last)\taddress\tcity", '\t')]
                [InlineData("name[]$(first+(original[#]+american)$last)|address|city", '|')]
                [InlineData("name[]$(first+(original[#]+american)$last);address;city", ';')]
                [InlineData("name[|]$(first+(original[#]+american)$last),address,city", ',')]
                [InlineData("name[|]$(first+(original[#]+american)$last)\taddress\tcity", '\t')]
                [InlineData("name[|]$(first+(original[#]+american)$last)|address|city", '|')]
                [InlineData("name[|]$(first+(original[#]+american)$last);address;city", ';')]
                [InlineData("name[]%(first+(original[#]+american)%last),address,city", ',')]
                [InlineData("name[]%(first+(original[#]+american)%last)\taddress\tcity", '\t')]
                [InlineData("name[]%(first+(original[#]+american)%last)|address|city", '|')]
                [InlineData("name[]%(first+(original[#]+american)%last);address;city", ';')]
                [InlineData("name[|]%(first+(original[#]+american)%last),address,city", ',')]
                [InlineData("name[|]%(first+(original[#]+american)%last)\taddress\tcity", '\t')]
                [InlineData("name[|]%(first+(original[#]+american)%last)|address|city", '|')]
                [InlineData("name[|]%(first+(original[#]+american)%last);address;city", ';')]
                public void HeaderWithRepetitionAndGroupField_ValidDelimiterIsCorrect(string headerLine, char delimiter)
                {
                    var detectedDelimiter = Header.DetectDelimiter(headerLine);
                    Assert.Equal(expected: delimiter, actual: detectedDelimiter);
                }
            }
        }
    }
}
