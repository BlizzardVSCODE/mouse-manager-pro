# Blind critic results

Each round used a fresh critic agent with no part in the build. The critic saw only screenshots and named the winner against Linear, Raycast, Microsoft PowerToys and Windows 11 Settings.

## Round 4 (colour pass, 27 Dec 2026)

Two fresh blind critics with no part in the build saw the previous shots (`mm_prev_shots`, the old Bench palette) and the new shots (`docs/design/after/`, round 4) as two unlabeled sets, in opposite order.

| Critic | Old set | New set | Verdict |
| --- | --- | --- | --- |
| Critic 1 | 6.5 / 10 | 8.5 / 10 | New set is calmer and more premium. Old set came closest to an AI template: saturated amber fills repeated on Settings segments, toggles, nav bar and palette bar over pure-white cards. New set does not look AI-generated; warm neutral + muted copper is consistent, if slightly safe. |
| Critic 2 | 6 / 10 | 8.5 / 10 | New set reads as one family: surfaces step softly, text is warm off-white, copper sits inside the palette. Old set looked like two skins (near-black + pure white + lamp amber). |

Both critics named the same real problem in the new set: in the light theme the keycap chips and secondary-button outlines were a little heavy. One iteration later, light `StrongBorder` moved from `#858077` to `#8D887F` (bg 3.01, surface 3.29, surface2 3.09 - still >= 3:1), which softens the chips on paper. No other token changed. Critics also noted the light Profiles selected row fill is close to the panel and the copper bar carries the state; the row also keeps Semibold title and a soft badge, so selection is not colour-only.

Scores before the iteration: old 6-6.5, new 8.5. No critic found a contrast failure, muddiness or a second accent in the new set.

## Round 3 (final, 26 Dec 2026, after the layout fix)

Screenshots: docs/design/after/dark-*.png and light-*.png.

| Screen | Closest reference | Winner blind |
| --- | --- | --- |
| Buttons dark | Linear settings pane | TIE |
| Buttons light | Windows 11 Settings | OURS |
| Profiles dark | Linear | TIE |
| Profiles light | Windows 11 Settings | OURS |
| Settings dark | Windows 11 Settings | OURS |
| Settings light | Windows 11 Settings | TIE |
| Test | PowerToys | OURS |
| About | Linear about page | OURS |

Scores: Buttons 8.5 / 8.5, Profiles 8 / 8, Settings 8 / 8.5, Test 8 / 8, About 8.5 / 8.5 (dark / light).

No screen goes to the reference products. The critic confirmed the empty middle is gone: the Buttons editor ends at the Reset and Ctrl+Enter Apply bar, the Profiles detail panel ends after its tip and Export footer, and the Ctrl+Enter hint is visible.

Remaining gap, small and named: pages are top-anchored, so a tall window has calm empty background below the panels. Smaller notes: two middle dots in the profile summary (built by Core), "In use now" appears in the list and the detail header, the Use as default button still shows on the default profile, and the Test "Keys sent" panel has empty lower space.

Verdict: ours wins or ties everywhere; the gap to Linear and Windows 11 Settings is small and named.

## Earlier rounds

- Round 1: 7-7.5 / 10. Named gaps: dead space in tall panels, Settings segmented control clipped "Follow Windows", Pause button showed a focus ring at rest, copy issues in docs. All fixed.
- Round 2: 7-8.5 / 10. Named gap: oversized fixed-height panels (Buttons editor, Profiles detail). Fixed in the layout commit.

## Round 5 - Mica UI (WinUI 3, v2.0.0)

Two blind critics reviewed the WinUI 3 build (light and dark, English and German, tall and narrow windows) against one question: "Does this look like an official, first-party Microsoft Store Windows 11 app?"

Scores: 7.5 / 10 and 8 / 10. Both agreed it reads as native WinUI 3 Fluent (real Mica, NavigationView, Fluent controls, Segoe UI Variable, Windows accent, ContentDialog palette) and that the German UI is complete.

Defects named and fixed:
- About card overflowed the default window: links and credits were below the fold. Fixed: tighter card spacing, smaller brand block, removed the duplicate Version fact row.
- Profiles action bar (Import / Export all) fell below the fold. Fixed: actions moved into the left card below the list; the list is capped in height.
- Heavy focus box on the pane toggle at rest. Fixed: focus moves to the page after navigation.
- Two badges on the profile row (In use now + Default). Fixed: one badge per row.
- Faint card edges and dividers in light mode. Fixed: stronger light card fill and stroke.
- Buttons editor footer floated mid-card. Fixed: Reset / Apply / Ctrl+Enter hint anchored to the bottom of the card.
- Same generic icon for every palette row. Fixed: icon per group.
- Settings Data section hidden at default height. Fixed: tighter row padding; Settings and About are vertically centred in tall windows.
- German left-list heading was hardcoded English. Fixed: localized.

Left as is: Test lower cards have calm empty space until events arrive (same as Windows empty states), and the 16 px title icon comes from the 256 px app icon file.
