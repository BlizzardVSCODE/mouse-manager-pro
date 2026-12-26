# Blind critic results

Each round used a fresh critic agent with no part in the build. The critic saw only screenshots and named the winner against Linear, Raycast, Microsoft PowerToys and Windows 11 Settings.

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
