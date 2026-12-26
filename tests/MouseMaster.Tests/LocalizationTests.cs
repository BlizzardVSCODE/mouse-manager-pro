using MouseMaster.Core.Localization;
using Xunit;

namespace MouseMaster.Tests;

public class LocalizationTests
{
    [Fact]
    public void English_and_German_have_exactly_the_same_keys()
    {
        var en = L.EnglishStrings.Keys.OrderBy(k => k).ToArray();
        var de = L.GermanStrings.Keys.OrderBy(k => k).ToArray();
        Assert.Equal(en, de);
    }

    [Fact]
    public void No_translation_is_empty_and_placeholders_match()
    {
        foreach (var (key, en) in L.EnglishStrings)
        {
            Assert.False(string.IsNullOrWhiteSpace(en), key);
            var de = L.GermanStrings[key];
            Assert.False(string.IsNullOrWhiteSpace(de), key);
            Assert.Equal(CountPlaceholders(en), CountPlaceholders(de));
        }
    }

    [Fact]
    public void Switching_language_changes_lookup_and_falls_back_to_english()
    {
        L.SetLanguage("de");
        Assert.Equal("Tasten", L.T("nav.buttons"));
        Assert.Equal("missing.key", L.T("missing.key"));
        L.SetLanguage("fr");
        Assert.Equal("Buttons", L.T("nav.buttons"));
        L.SetLanguage("en");
    }

    [Fact]
    public void Format_replaces_placeholders()
    {
        L.SetLanguage("en");
        Assert.Equal("Extra button 6", L.F("btn.raw", 6));
        Assert.Equal("no.such.key", L.T("no.such.key"));
        L.SetLanguage("de");
        Assert.Equal("Zusatztaste 6", L.F("btn.raw", 6));
        L.SetLanguage("en");
    }

    private static int CountPlaceholders(string text)
    {
        var count = 0;
        for (var i = 0; i < text.Length - 1; i++)
            if (text[i] == '{' && char.IsDigit(text[i + 1])) count++;
        return count;
    }
}
