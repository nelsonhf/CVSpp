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

            [Theory]
            [InlineData(" name,address,city")]
            [InlineData("name ,address,city")]
            [InlineData("my name,address,city")]
            [InlineData("name, address,city")]
            [InlineData("name,address ,city")]
            [InlineData("name,my address,city")]
            [InlineData("name,address, city")]
            [InlineData("name,address,city ")]
            [InlineData("name,address,my city")]
            public void HeaderWithFieldNameContainingSpaces_NotValid(string headerLine)
            {
                var header = new Header(headerLine);
                Assert.False(header.IsValid, "Header incorrectly parsed as valid");
            }

            [Theory]
            [InlineData("|name,address,city")]
            [InlineData("name|,address,city")]
            [InlineData("my|name,address,city")]
            [InlineData("name,|address,city")]
            [InlineData("name,address|,city")]
            [InlineData("name,my|address,city")]
            [InlineData("name,address,|city")]
            [InlineData("name,address,city|")]
            [InlineData("name,address,my|city")]
            public void HeaderWithFieldNameContainingPossibleDelimiter_NotValid(string headerLine)
            {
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
                public void HeaderWithManyFields_ValidDelimiterIsCorrectHeaderHasFieldsInOrder(char delimiter, string[] names)
                {
                    var headerLine = string.Join(delimiter, names);
                    var header = new Header(headerLine);
                    Assert.True(header.IsValid);
                    Assert.Equal(expected: delimiter, actual: header.Delimiter);
                    Assert.Equal(expected: names.Length, actual: header.Fields.Count);
                    Assert.Equal(expected: names, actual: header.Fields.Select(f => f.Name));
                    foreach (var field in header.Fields)
                    {
                        Assert.Null(field.Repetition);
                    }
                }

                [Theory]
                [InlineData(Header.Comma, new string[] { "NAME", "ADDRESS" })]
                [InlineData(Header.Tab, new string[] { "NAME", "ADDRESS", "CITY" })]
                [InlineData(Header.Pipe, new string[] { "NAME", "ADDRESS", "CITY", "STATE" })]
                [InlineData(Header.Semicolon, new string[] { "NAME", "ADDRESS", "CITY", "STATE", "COUNTRY" })]
                public void HeaderWithManyFieldsNamesAreUppercase_ValidDelimiterIsCorrectHeaderHasFieldsInOrder(char delimiter, string[] names)
                {
                    var headerLine = string.Join(delimiter, names);
                    var header = new Header(headerLine);
                    Assert.True(header.IsValid);
                    Assert.Equal(expected: delimiter, actual: header.Delimiter);
                    Assert.Equal(expected: names.Length, actual: header.Fields.Count);
                    Assert.Equal(expected: names, actual: header.Fields.Select(f => f.Name));
                    foreach (var field in header.Fields)
                    {
                        Assert.Null(field.Repetition);
                    }
                }

                [Theory]
                [InlineData(Header.Comma, new string[] { "nAME", "AddRESS" })]
                [InlineData(Header.Tab, new string[] { "NaME", "AdDrEsS", "CIty" })]
                [InlineData(Header.Pipe, new string[] { "NAmE", "ADdREsS", "cITy", "stAte" })]
                [InlineData(Header.Semicolon, new string[] { "NAMe", "aDDrESs", "CitY", "State", "cOUNTRY" })]
                public void HeaderWithManyFieldsNamesAreMixedCase_ValidDelimiterIsCorrectHeaderHasFieldsInOrder(char delimiter, string[] names)
                {
                    var headerLine = string.Join(delimiter, names);
                    var header = new Header(headerLine);
                    Assert.True(header.IsValid);
                    Assert.Equal(expected: delimiter, actual: header.Delimiter);
                    Assert.Equal(expected: names.Length, actual: header.Fields.Count);
                    Assert.Equal(expected: names, actual: header.Fields.Select(f => f.Name));
                    foreach (var field in header.Fields)
                    {
                        Assert.Null(field.Repetition);
                    }
                }

                [Theory]
                [InlineData(Header.Comma, new string[] { "1nAME", "22AddRESS" })]
                [InlineData(Header.Tab, new string[] { "Na3ME", "Ad4DrE5sS", "C1ty" })]
                [InlineData(Header.Pipe, new string[] { "NAm3", "ADdREs5", "cIT4", "stAt3" })]
                [InlineData(Header.Semicolon, new string[] { "1NAMe1", "a2DDrES3s", "Ci45tY", "S6789", "999" })]
                public void HeaderWithManyFieldsNamesHaveNumbers_ValidDelimiterIsCorrectHeaderHasFieldsInOrder(char delimiter, string[] names)
                {
                    var headerLine = string.Join(delimiter, names);
                    var header = new Header(headerLine);
                    Assert.True(header.IsValid);
                    Assert.Equal(expected: delimiter, actual: header.Delimiter);
                    Assert.Equal(expected: names.Length, actual: header.Fields.Count);
                    Assert.Equal(expected: names, actual: header.Fields.Select(f => f.Name));
                    foreach (var field in header.Fields)
                    {
                        Assert.Null(field.Repetition);
                    }
                }

                [Theory]
                [InlineData(Header.Comma, new string[] { "_nAME", "--AddRESS" })]
                [InlineData(Header.Tab, new string[] { "Na_ME", "Ad-DrE-sS", "C_1-ty" })]
                [InlineData(Header.Pipe, new string[] { "NAm3_", "ADdREs5-_", "cIT_", "stAt-" })]
                [InlineData(Header.Semicolon, new string[] { "1_NAMe1_", "a2-DDrES-3s", "Ci_-45-_tY", "S67-89", "9_9_9" })]
                public void HeaderWithManyFieldsNamesHaveDashesAndUnderscore_ValidDelimiterIsCorrectHeaderHasFieldsInOrder(char delimiter, string[] names)
                {
                    var headerLine = string.Join(delimiter, names);
                    var header = new Header(headerLine);
                    Assert.True(header.IsValid);
                    Assert.Equal(expected: delimiter, actual: header.Delimiter);
                    Assert.Equal(expected: names.Length, actual: header.Fields.Count);
                    Assert.Equal(expected: names, actual: header.Fields.Select(f => f.Name));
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
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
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
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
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
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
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
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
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
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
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
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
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
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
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

                    var components = header.Fields.First().Components;
                    Assert.NotNull(components);
                    Assert.Equal(components!.Delimiter, IComposition.DefaultComponentDelimiter);
                    Assert.Equal(expected: 2, actual: components!.Fields.Count);
                    Assert.Equal(expected: "first", actual: components!.Fields[0].Name);
                    Assert.Equal(expected: "last", actual: components!.Fields[1].Name);
                }
            }

            public class HeaderWithRepetitionAndGroupFields
            {
                [Fact]
                public void HeaderWithGroupFieldWithRepetitionBothWithImplicitDelimiters_DefaultDelimitersAndCorrectNames()
                {
                    var header = new Header("name[](first^last)");
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
                    Assert.Null(header.Delimiter);
                    Assert.Single(header.Fields);
                    Assert.Equal(expected: "name", actual: header.Fields.First().Name);

                    var repetition = header.Fields.First().Repetition;
                    Assert.NotNull(repetition);
                    Assert.Equal(expected: IRepetition.DefaultRepetitionDelimiter, actual: repetition.RepetitionDelimiter);

                    var components = header.Fields.First().Components;
                    Assert.NotNull(components);
                    Assert.Equal(expected: IComposition.DefaultComponentDelimiter, actual: components!.Delimiter);
                    Assert.Equal(expected: 2, actual: components!.Fields.Count);
                    Assert.Equal(expected: "first", actual: components!.Fields[0].Name);
                    Assert.Equal(expected: "last", actual: components!.Fields[1].Name);
                }

                [Fact]
                public void HeaderWithGroupFieldWithRepetitionAndExplicitRepetitionDelimiter_CorrectDelimitersAndCorrectNames()
                {
                    var header = new Header("name[|](first^last)");
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
                    Assert.Null(header.Delimiter);
                    Assert.Single(header.Fields);
                    Assert.Equal(expected: "name", actual: header.Fields.First().Name);

                    var repetition = header.Fields.First().Repetition;
                    Assert.NotNull(repetition);
                    Assert.Equal(expected: '|', actual: repetition.RepetitionDelimiter);

                    var components = header.Fields.First().Components;
                    Assert.NotNull(components);
                    Assert.Equal(expected: IComposition.DefaultComponentDelimiter, actual: components!.Delimiter);
                    Assert.Equal(expected: 2, actual: components!.Fields.Count);
                    Assert.Equal(expected: "first", actual: components!.Fields[0].Name);
                    Assert.Equal(expected: "last", actual: components!.Fields[1].Name);
                }

                [Fact]
                public void HeaderWithGroupFieldWithExplicitDelimiterAndRepetition_CorrectDelimitersAndCorrectNames()
                {
                    var header = new Header("name[]#(first#last)");
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
                    Assert.Null(header.Delimiter);
                    Assert.Single(header.Fields);
                    Assert.Equal(expected: "name", actual: header.Fields.First().Name);

                    var repetition = header.Fields.First().Repetition;
                    Assert.NotNull(repetition);
                    Assert.Equal(expected: IRepetition.DefaultRepetitionDelimiter, actual: repetition.RepetitionDelimiter);

                    var components = header.Fields.First().Components;
                    Assert.NotNull(components);
                    Assert.Equal(expected: '#', actual: components!.Delimiter);
                    Assert.Equal(expected: 2, actual: components!.Fields.Count);
                    Assert.Equal(expected: "first", actual: components!.Fields[0].Name);
                    Assert.Equal(expected: "last", actual: components!.Fields[1].Name);
                }

                [Fact]
                public void HeaderWithGroupFieldWithRepetitionBothWithExplicitDelimiter_CorrectDelimitersAndCorrectNames()
                {
                    var header = new Header("name[|]!(first!last)");
                    Assert.True(header.IsValid, "Header incorrectly parsed as not valid");
                    Assert.Null(header.Delimiter);
                    Assert.Single(header.Fields);
                    Assert.Equal(expected: "name", actual: header.Fields.First().Name);

                    var repetition = header.Fields.First().Repetition;
                    Assert.NotNull(repetition);
                    Assert.Equal(expected: '|', actual: repetition.RepetitionDelimiter);

                    var components = header.Fields.First().Components;
                    Assert.NotNull(components);
                    Assert.Equal(expected: '!', actual: components!.Delimiter);
                    Assert.Equal(expected: 2, actual: components!.Fields.Count);
                    Assert.Equal(expected: "first", actual: components!.Fields[0].Name);
                    Assert.Equal(expected: "last", actual: components!.Fields[1].Name);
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
