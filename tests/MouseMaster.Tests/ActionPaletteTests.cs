using MouseMaster.Core.Engine;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;
using Xunit;

namespace MouseMaster.Tests;

public class ActionPaletteTests
{
    public ActionPaletteTests()
    {
        L.SetLanguage(L.English);
        RecentActions.Clear();
    }

    private static string[] Names(string query, bool keyOnly = false)
        => ActionSearch.Search(query, keyOnly).Select(a => a.Name).ToArray();

    [Fact]
    public void Catalog_names_and_descriptions_are_all_translated_in_both_languages()
    {
        foreach (var lang in L.SupportedLanguages)
        {
            L.SetLanguage(lang);
            foreach (var item in ActionCatalog.All())
            {
                Assert.False(item.Name.StartsWith("act.", StringComparison.Ordinal), $"{lang}: {item.Id} name missing");
                Assert.False(item.Description.StartsWith("act.", StringComparison.Ordinal), $"{lang}: {item.Id} desc missing");
                Assert.True(item.Chip.Length > 0, $"{item.Id} has a chip");
            }
            Assert.False(ActionCatalog.GroupTitle("palette.group.common").StartsWith("palette.", StringComparison.Ordinal));
        }
        L.SetLanguage(L.English);
    }

    [Fact]
    public void Volume_query_lists_volume_actions_first()
    {
        var names = Names("vol");
        Assert.Equal(new[] { "Volume up", "Volume down", "Mute" }, names.Take(3).ToArray());
    }

    [Fact]
    public void Copy_query_lists_copy_paste_cut_first()
    {
        var names = Names("copy");
        Assert.Equal(new[] { "Copy", "Paste", "Cut" }, names.Take(3).ToArray());
    }

    [Fact]
    public void Lock_open_and_screenshot_queries_find_their_actions()
    {
        Assert.Equal("Lock PC", Names("lock")[0]);
        var open = Names("open");
        Assert.Contains("Open program", open);
        Assert.Contains("Open URL", open);
        Assert.True(Array.IndexOf(open, "Open program") < Array.IndexOf(open, "Open URL"));
        var shot = ActionSearch.Search("screenshot");
        Assert.Equal("Screenshot", shot[0].Name);
        Assert.Equal("PrintScreen", shot[0].Chip);
    }

    [Fact]
    public void Mute_media_and_back_queries_match()
    {
        Assert.Equal("Mute", Names("mute")[0]);
        var media = Names("media");
        foreach (var expected in new[] { "Play / pause", "Next track", "Previous track", "Stop media", "Mute", "Volume up", "Volume down" })
            Assert.Contains(expected, media);
        Assert.Contains("Browser back", Names("back"));
    }

    [Fact]
    public void Search_is_case_insensitive_and_accepts_a_leading_slash()
    {
        Assert.Equal(Names("vol"), Names("VOL"));
        Assert.Equal(Names("vol"), Names("/vol"));
        Assert.Equal(Names("vol"), Names("  /VOL  "));
        // "/" alone shows every action.
        Assert.Equal(ActionCatalog.All().Count, Names("/").Length);
    }

    [Fact]
    public void Fuzzy_search_matches_when_letters_are_spread_out()
    {
        Assert.Contains("Paste", Names("pste"));
        Assert.Contains("Select all", Names("slct"));
    }

    [Fact]
    public void Unknown_query_returns_nothing_but_a_valid_key_combo_becomes_a_custom_entry()
    {
        Assert.Empty(Names("zzzzzz"));
        Assert.Empty(Names("not-a-key"));

        var results = ActionSearch.Search("Ctrl+Alt+M");
        var custom = results[0];
        Assert.True(custom.IsCustom);
        Assert.Equal("Ctrl+Alt+M", custom.Chip);
        Assert.Contains("Ctrl+Alt+M", custom.Name);
        var action = custom.Build();
        Assert.Equal(ActionKind.Combo, action.Kind);
        Assert.Equal("Ctrl+Alt+M", action.Keys);
        Assert.True(custom.IsKeyStep);
    }

    [Fact]
    public void Exact_catalog_chip_does_not_add_a_duplicate_custom_entry()
    {
        var results = ActionSearch.Search("Ctrl+Shift+T");
        Assert.False(results[0].IsCustom);
        Assert.Equal("Ctrl+Shift+T", results[0].Chip);
        Assert.Equal("Reopen closed tab", results[0].Name);
        Assert.Single(results, r => r.Chip == "Ctrl+Shift+T");
    }

    [Fact]
    public void Key_step_mode_only_returns_key_entries()
    {
        var all = ActionSearch.Search("", keyOnly: true);
        Assert.NotEmpty(all);
        Assert.All(all, a => Assert.True(a.IsKeyStep));
        Assert.DoesNotContain(all, a => a.Id is "openprogram" or "openurl" or "typetext" or "lockpc");
        // A free-form shortcut still works in step mode.
        Assert.True(ActionSearch.Search("Ctrl+Alt+Q", keyOnly: true)[0].IsCustom);
    }

    [Fact]
    public void Recent_picks_are_listed_first_for_an_empty_query()
    {
        RecentActions.Touch("copy");
        RecentActions.Touch("openurl");
        var results = ActionSearch.Search("");
        Assert.Equal("openurl", results[0].Id);
        Assert.Equal("copy", results[1].Id);
        Assert.Equal("palette.group.recent", results[0].GroupKey);
        Assert.Equal(2, results.Count(r => r.GroupKey == "palette.group.recent"));
        // A search ignores recents and only returns matches.
        Assert.DoesNotContain(ActionSearch.Search("lock"), r => r.GroupKey == "palette.group.recent");
    }

    [Fact]
    public void Recent_list_is_capped_and_deduplicated()
    {
        foreach (var id in new[] { "copy", "paste", "cut", "undo", "redo", "save", "find" })
            RecentActions.Touch(id);
        Assert.Equal(RecentActions.MaxItems, RecentActions.Ids.Count);
        Assert.Equal("find", RecentActions.Ids[0]);
        RecentActions.Touch("copy");
        Assert.Equal("copy", RecentActions.Ids[0]);
        Assert.Equal(RecentActions.Ids.Distinct().Count(), RecentActions.Ids.Count);
    }

    [Fact]
    public void First_visible_window_is_eight_and_the_rest_are_counted()
    {
        var results = ActionSearch.Search("");
        Assert.Equal(ActionSearch.VisibleLimit, 8);
        Assert.True(results.Count > ActionSearch.VisibleLimit);
    }

    [Fact]
    public void Catalog_builds_every_engine_action_kind()
    {
        var kinds = ActionCatalog.All().Select(a =>
        {
            var action = a.Build();
            return action.Kind;
        }).ToHashSet();

        Assert.Contains(ActionKind.Combo, kinds);
        Assert.Contains(ActionKind.Sequence, kinds);
        Assert.Contains(ActionKind.Macro, kinds);
        Assert.Contains(ActionKind.Disabled, kinds);
        Assert.Contains(ActionKind.None, kinds);
        Assert.Contains(ActionKind.TypeText, kinds);
        Assert.Contains(ActionKind.OpenProgram, kinds);
        Assert.Contains(ActionKind.OpenFolder, kinds);
        Assert.Contains(ActionKind.OpenUrl, kinds);
        Assert.Contains(ActionKind.LockPc, kinds);
    }

    [Fact]
    public void New_actions_validate_and_summarize()
    {
        Assert.True(ActionValidator.IsValid(ButtonAction.TypeText("hello")));
        Assert.False(ActionValidator.IsValid(ButtonAction.TypeText("")));
        Assert.Equal("Type: hello", ButtonAction.TypeText("hello").Summarize());

        Assert.True(ActionValidator.IsValid(ButtonAction.OpenProgram(@"C:\Windows\notepad.exe")));
        Assert.True(ActionValidator.IsValid(ButtonAction.OpenProgram(@"C:\Windows\notepad.exe", "file.txt")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenProgram("")));
        Assert.Equal(@"Open: C:\Windows\notepad.exe file.txt", ButtonAction.OpenProgram(@"C:\Windows\notepad.exe", "file.txt").Summarize());

        Assert.True(ActionValidator.IsValid(ButtonAction.OpenFolder(@"C:\Users")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenFolder(" ")));

        Assert.True(ActionValidator.IsValid(ButtonAction.OpenUrl("https://example.com")));
        Assert.True(ActionValidator.IsValid(ButtonAction.OpenUrl("http://example.com/path")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenUrl("example.com")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenUrl("ftp://example.com")));
        Assert.False(ActionValidator.IsValid(ButtonAction.OpenUrl("")));
        Assert.Equal("URL: https://example.com", ButtonAction.OpenUrl("https://example.com").Summarize());

        Assert.True(ActionValidator.IsValid(ButtonAction.LockPc()));
        Assert.Equal("Lock PC", ButtonAction.LockPc().Summarize());
        Assert.False(ActionValidator.IsValid(ButtonAction.TypeText(new string('a', ActionValidator.MaxTextLength + 1))));
    }

    [Fact]
    public void Clone_copies_target_and_arguments()
    {
        var action = ButtonAction.OpenProgram(@"C:\Tools\app.exe", "--start");
        var clone = action.Clone();
        clone.Target = "other.exe";
        clone.Arguments = "";
        Assert.Equal(@"C:\Tools\app.exe", action.Target);
        Assert.Equal("--start", action.Arguments);
    }

    private sealed class RecordingLauncher : IActionLauncher
    {
        public List<string> Calls { get; } = new();
        public void TypeText(string text) { lock (Calls) Calls.Add("type:" + text); }
        public void OpenProgram(string path, string arguments) { lock (Calls) Calls.Add("program:" + path + "|" + arguments); }
        public void OpenFolder(string path) { lock (Calls) Calls.Add("folder:" + path); }
        public void OpenUrl(string url) { lock (Calls) Calls.Add("url:" + url); }
        public void LockPc() { lock (Calls) Calls.Add("lock"); }
    }

    [Fact]
    public void Engine_runs_new_action_kinds_through_the_launcher()
    {
        var sender = new RecordingInputSender();
        var launcher = new RecordingLauncher();
        var profile = new Profile { Id = "p", Name = "P" };
        profile.SetAction(4, ButtonAction.TypeText("hello"));
        profile.SetAction(5, ButtonAction.OpenProgram(@"C:\Tools\app.exe", "--start"));
        profile.SetAction(6, ButtonAction.OpenFolder(@"C:\Users"));
        profile.SetAction(7, ButtonAction.OpenUrl("https://example.com"));
        profile.SetAction(8, ButtonAction.LockPc());
        var engine = new MouseMasterEngine(sender, () => profile, launcher: launcher);

        foreach (var button in new[] { 4, 5, 6, 7, 8 })
        {
            Assert.True(engine.ProcessButton(button, true, MouseEventSource.Hook));
            Assert.True(engine.ProcessButton(button, false, MouseEventSource.Hook));
        }

        var deadline = Environment.TickCount64 + 2000;
        while (launcher.Calls.Count < 5 && Environment.TickCount64 < deadline) Thread.Sleep(10);

        Assert.Equal(5, launcher.Calls.Count);
        Assert.Contains("type:hello", launcher.Calls);
        Assert.Contains(@"program:C:\Tools\app.exe|--start", launcher.Calls);
        Assert.Contains(@"folder:C:\Users", launcher.Calls);
        Assert.Contains("url:https://example.com", launcher.Calls);
        Assert.Contains("lock", launcher.Calls);
        Assert.Empty(sender.Events); // these actions send no key combo
    }

    [Fact]
    public void Engine_passes_through_an_invalid_new_action()
    {
        var sender = new RecordingInputSender();
        var launcher = new RecordingLauncher();
        var profile = new Profile { Id = "p", Name = "P" };
        profile.SetAction(4, ButtonAction.OpenUrl("not a url"));
        var engine = new MouseMasterEngine(sender, () => profile, launcher: launcher);
        Assert.False(engine.ProcessButton(4, true, MouseEventSource.Hook));
        Assert.False(engine.ProcessButton(4, false, MouseEventSource.Hook));
        Thread.Sleep(40);
        Assert.Empty(launcher.Calls);
    }
}
