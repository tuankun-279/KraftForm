# Store listing templates

Copy this folder to `StoreListing/` in the game repo. `Tools/PlayUpload/upload_play.py` reads
`StoreListing/release_notes.txt`, so keep that path and name.

| File | What |
|---|---|
| `listing-en.md` | Title (max 30 characters), short description (max 80), full description (max 4000), with placeholders and a length check list |
| `release_notes.txt` | Release notes per language in `<en-US>...</en-US>` blocks, 500 characters at most each. Add a `<vi-VN>` block (or any other Play language code) the same way |

Graphics (made per game, not templates). Circuit Cube kept them in its `StoreListing/` folder next to the text:

| File | Size | Notes |
|---|---|---|
| `icon_512.png` | 512 x 512 | Play app icon; also needed for the Play Games project properties |
| `feature_1024x500.png` | 1024 x 500 | Feature graphic; also needed for the Play Games project properties |
| `screen_<n>_<name>.png` | Phone screenshots | Play needs at least 2 for a phone listing. Assumption: check Play Console's current size rules when you upload |

## Steps

1. Fill `listing-en.md`. Count the characters of the three text fields.
2. Write `release_notes.txt` for each upload; the script refuses a block over 500 characters.
3. Take screenshots from a phone or the PC game view at a portrait size, and make the icon and feature graphic.
4. Paste into Play Console > Grow users > Store presence > Main store listing. The owner approves before saving.
5. Add other languages as `listing-<code>.md` and a matching release-notes block.
6. Play Games Services > Properties needs description, category, icon and feature graphic before its first publish.
