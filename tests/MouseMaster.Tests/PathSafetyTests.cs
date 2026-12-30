using MouseMaster.Core.Storage;
using Xunit;

namespace MouseMaster.Tests;

public class PathSafetyTests
{
    [Theory]
    [InlineData("..\\..\\evil", "evil")]
    [InlineData("dark-", "dark-")]
    [InlineData("../..", "")]
    [InlineData("a/b\\c:d e", "abcde")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void Safe_file_stem_removes_path_characters_and_traversal(string input, string expected)
    {
        Assert.Equal(expected, PathSafety.SafeFileStem(input));
    }

    [Fact]
    public void Safe_file_stem_keeps_the_result_inside_its_folder_and_limits_length()
    {
        var stem = PathSafety.SafeFileStem("..\\..\\Windows\\System32\\evil", 8);
        Assert.Equal("WindowsS", stem);
        var combined = Path.GetFullPath(Path.Combine("C:\\shots", stem + "buttons.png"));
        Assert.StartsWith("C:\\shots\\", combined, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("", PathSafety.SafeFileStem("...\\..\\"));
    }
}
