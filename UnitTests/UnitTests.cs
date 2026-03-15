using CVSpp;

#if false

namespace UnitTests
{
    public class CvsppDataTests
    {
        public class LoadStringTests
        {
            public class EmptyDataTests
            {
                [Fact]
                public void LoadString_EmptyData_InvalidData()
                {
                    var data = new CVSpp.CvsppFile();
                    var result = data.Load(data: string.Empty);

                    Assert.False(result);
                    Assert.False(data.IsValid);
                }

                [Fact]
                public void LoadString_EmptyDataAndHasHeader_InvalidData()
                {
                    var data = new CVSpp.CvsppFile();
                    var result = data.Load(data: string.Empty, hasHeader: true);

                    Assert.False(result);
                    Assert.False(data.IsValid);
                }

                [Fact]
                public void LoadString_EmptyDataAndDoesntHaveHeader_InvalidData()
                {
                    var data = new CVSpp.CvsppFile();
                    var result = data.Load(data: string.Empty, hasHeader: false);

                    Assert.False(result);
                    Assert.False(data.IsValid);
                }
            }

            public class MalformedDataTests
            {
                private const string OneLineOnlySpaces = "               ";
                private const string OneLineUnmatchedQuotes = "\"This is a line with unmatched quotes, it should be considered as invalid";
                private const string OneLineMatchedAndUnmatchedQuotes = "\"This is a line with matched and unmatched quotes\",\" it should be considered as invalid";
                private const string TwoLinesUnmatchedQuotes = """
                    This is a multiline string with "unmatched quotes, even
                    in the next line, it should be considered as invalid
                    """;
                private const string TwoLinesMatchedAndUnmatchedQuotes = """
                    This is a multiline string with "matched" and "unmatched quotes, even
                    in the next line, it should be considered as invalid
                    """;
                private const string TwoLinesUnmatchedQuotesSomeInSecondLine = """
                    This is a multiline string with "unmatched quotes, even
                    in the next line, it "should" be considered as invalid
                    """;
                private const string TwoLinesMatchedAndUnmatchedQuotesSomeInSecondLine = """
                    This is a multiline string with "matched" and "unmatched quotes, even
                    in the next line, it "should" be considered as invalid
                    """;
                private const string MultipleLinesMatchedAndUnmatchedQuotes = """
                    This is a multiline string with "matched" and "unmatched" quotes, even
                    in the "next line";
                    The "unmatched quote is in this line;
                    it "should" be considered as invalid
                    """;

                [Theory]
                [InlineData(OneLineOnlySpaces)]
                [InlineData(OneLineUnmatchedQuotes)]
                [InlineData(OneLineMatchedAndUnmatchedQuotes)]
                [InlineData(TwoLinesUnmatchedQuotes)]
                [InlineData(TwoLinesMatchedAndUnmatchedQuotes)]
                [InlineData(TwoLinesUnmatchedQuotesSomeInSecondLine)]
                [InlineData(TwoLinesMatchedAndUnmatchedQuotesSomeInSecondLine)]
                [InlineData(MultipleLinesMatchedAndUnmatchedQuotes)]
                public void LoadString_MalformedData_InvalidData(string data)
                {
                    var cvsppData = new CVSpp.CvsppFile();
                    var result = cvsppData.Load(data: data);
                    Assert.False(result);
                    Assert.False(cvsppData.IsValid);
                }

                [Theory]
                [InlineData(OneLineOnlySpaces, true)]
                [InlineData(OneLineUnmatchedQuotes, true)]
                [InlineData(OneLineMatchedAndUnmatchedQuotes, true)]
                [InlineData(TwoLinesUnmatchedQuotes, true)]
                [InlineData(TwoLinesMatchedAndUnmatchedQuotes, true)]
                [InlineData(TwoLinesUnmatchedQuotesSomeInSecondLine, true)]
                [InlineData(TwoLinesMatchedAndUnmatchedQuotesSomeInSecondLine, true)]
                [InlineData(MultipleLinesMatchedAndUnmatchedQuotes, true)]

                [InlineData(OneLineOnlySpaces, false)]
                [InlineData(OneLineUnmatchedQuotes, false)]
                [InlineData(OneLineMatchedAndUnmatchedQuotes, false)]
                [InlineData(TwoLinesUnmatchedQuotes, false)]
                [InlineData(TwoLinesMatchedAndUnmatchedQuotes, false)]
                [InlineData(TwoLinesUnmatchedQuotesSomeInSecondLine, false)]
                [InlineData(TwoLinesMatchedAndUnmatchedQuotesSomeInSecondLine, false)]
                [InlineData(MultipleLinesMatchedAndUnmatchedQuotes, false)]
                public void LoadString_MalformedDataHeaderStated_InvalidData(string data, bool hasHeader)
                {
                    var cvsppData = new CVSpp.CvsppFile();
                    var result = cvsppData.Load(data: data, hasHeader: hasHeader);
                    Assert.False(result);
                    Assert.False(cvsppData.IsValid);
                }
            }

            public class WellformedDataTests
            {
                private const string OneLineValidData = "This is a valid line with no quotes";
                private const string OneLineValidDataWithQuotes = "\"This is a valid line with matched quotes\"";
                private const string OneLineValidDataWithMultiplePairsOfQuotes = "\"This\" is a \"valid\" line with \"matched\" \"quotes\"";
                private const string TwoLinesValidDataWithQuotes = """
                    This is a multiline string with "matched" quotes, with "this one
                    being matched" in the next line, it should be considered as valid
                    """;
                private const string MultipleLinesValidDataWithQuotesClosingOnDifferentLines = """
                    This is a multiline string where all lines have "matched" quotes, and one last "quote
                    is matched in the next line, here". Another "quote 
                    is matched "here, and "another
                    "here. It "should" be considered as valid
                    """;
                [Theory]
                //[InlineData(OneLineValidData)]
                //[InlineData(OneLineValidDataWithQuotes)]
                //[InlineData(OneLineValidDataWithMultiplePairsOfQuotes)]
                [InlineData(TwoLinesValidDataWithQuotes)]
                [InlineData(MultipleLinesValidDataWithQuotesClosingOnDifferentLines)]
                public void LoadString_WellformedData_Valid(string data)
                {
                    var cvsppData = new CVSpp.CvsppFile();
                    var result = cvsppData.Load(data: data);
                    Assert.True(result);
                    Assert.True(cvsppData.IsValid);
                }
            }
        }
    }
}
#endif