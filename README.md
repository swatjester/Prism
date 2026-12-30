# Prism

Color your equipment in **Genie 5** for DragonRealms. Pick an item from Inventory View or type its description, give it a solid color or a per-letter gradient, and choose where it appears.

[Latest stable release](https://github.com/swatjester/Prism/releases/latest) · [Editor guide](#using-the-editor) · [Commands](#commands) · [Troubleshooting](#troubleshooting)

Upgrading with a highlight conflict? [Recover the previous session](#recover-after-an-update) before reopening the editor.

## Install and update

Choose either method in Genie 5.

**From the menu**

1. Open **Help → Check for Updates… → Plugins → Add Source…**.
2. Paste `https://github.com/swatjester/Prism` and select Prism to install or update it.

**From the Genie command line**

Run these lines separately.

```text
#plugin add swatjester/Prism
#plugin update Prism
```

Once the source is registered, Genie checks for updates at startup. Look for updates on the Help menu or run `#plugin update Prism` again. If you previously installed a review build, keep only one copy of `Prism.dll` in Plugins. Back up your settings and run `/prism clear` before replacing a loaded copy.

## Your first highlight

1. Enter `/prism edit`. The editor opens locally in your browser.
2. Select an item in **Catalog lookup**, or click **New rule** and enter its description under **Match text**. You can start without scanning your inventory.
3. Pick a gradient and choose the windows. Include **Game** for inventory commands that print in the main window.
4. Click **Add rule**, then **Copy Path** and **Save**. Paste the full path into **File name** with Ctrl+V and confirm. The path includes `GeniePrism.json`. If you already saved a configuration elsewhere, start with **Import JSON** to keep your rules.

5. In Genie, run `/prism check`. **Look for a line starting with `[Prism] check OK`.** Your rule counts will vary.

   ```text
   [Prism] check OK (12 rules) · Validated only. Scope counts (not hits): Game 12, Room 0, Inventory 12.
   ```

   **Validated only** means the saved rules passed the check. No colors have been applied yet. If you see an error instead of `check OK`, fix it and run the check again.

6. Run `/prism apply`. Look for `[Prism] apply OK`, then check fresh text containing the item in a window you selected.

To load your saved colors automatically, close the editor and enter `/prism auto on`. Confirm the saved setting with `/prism auto`. You can change it while disconnected. Auto-apply is off by default.

## Using the editor

![Prism 0.9.6 editor showing the Metals category and three suggested materials for a spear](docs/editor.png)

### People & alerts


Open **Friends & Enemies** while Prism is loaded, then open a fresh `/prism edit`. Prism reads names and demeanor labels from the last recognized dialog for this character. Review a demeanor and choose **Add names** in the intended group. A relationship supplies names only. Prism uses the group's colors. Imports append names. Later changes in the game do not remove entries. You can also type names or literal phrases, one per line. The local editor snapshot can contain names even before you choose to save. Treat it as private.

Enable the group and choose a gradient or a solid color. Set a prefix or suffix, or clear both to use only color. Choose windows and save. Run `/prism check`, compare the ID and run `/prism apply`. Test on fresh output. Use `/prism baseline` to inspect the display hook and its decoration count. Clear with `/prism clear`. Old lines may retain decorations.

- All groups start disabled. Saved groups apply across characters. The first enabled group wins for an identical entry. Use **Individual overrides** for exceptions. These are whole-word text matches, including in quoted speech. A staff title can bracket a following capitalized name. Only the matched title gets its gradient unless the full phrase is entered. An alert cannot verify staff identity or detect arbitrary script checks.
- People colors precede ordinary string highlights. Genie Names and MonsterBold have higher priority. Prism leaves them untouched. Identical conflicting highlight patterns can block apply. Room supports colors only. Emoji support depends on the client and fonts. Use ASCII or stars as a fallback.
- Decorations operate on display copies in Game, Combat and Thoughts. Echoes and images are skipped. A marker that would split a link is skipped. No script input, commands or game relationships are changed. No automatic targeting or creature-state tracking.
- Back up the JSON before upgrading. An older editor can drop People settings on save. If rolling back, clear with the new plugin loaded, close the editor, unload Prism, restore the previous DLL and matching JSON, then check and apply. If a reload leaves unowned rules in separate blocks, recovery may refuse them. Do not delete unrelated rules.

### Find and edit items

**Catalog lookup** reads your Inventory View scan. If the list is empty, use **Load XML** to select `InventoryView.xml` from your Genie data folder. Search by description or container. Filter by character, Weapons, Armor, Ammo, Containers or Color suggestions. Categories are estimated from item names and nesting. Try **All items** if an item is missing.

**New rule windows** sets the default for Catalog lookup and **New rule**. It starts at **Game + Room + Inventory**. Choose another combination and click **Save** to remember it. For a one-off exception, change the windows on the individual rule. Existing rules keep their windows.

To change several rules, click **Edit windows…**. Choose their current windows and the replacement, then filter by full or brief name. Check individual items or select all visible results. Changing the filter clears the selection. Click **Update** to change the selected rules together. **Undo** reverses the entire batch. Save, run `/prism check`, then `/prism apply` after a successful check.

![Three of four Inventory rules selected for Game, Room and Inventory](docs/windows.png)

Duplicate rows can represent different characters or containers. The character filter only narrows the list. Rules match text across characters. Colored entries reflect your draft. **Suggested** means a palette is available for that item.

### Material suggestions

Select a new catalog item to preview the first recognized material in its description. For example, a **tyrium-tipped gloomwood spear inlaid with stalwart black penhetite** opens in Tyrium. Click Gloomwood or Penhetite under **Color sample** to try either alternative.

![The three suggested materials for a tyrium-tipped gloomwood spear](docs/suggestions.png)

Typing **Match text** also shows suggestions. Click one to try it. Material names take priority over generic color words, so a black watersilk bag with a cambrinth medallion offers Watersilk and Cambrinth. Prism recognizes hyphenated names, straight and curly apostrophes in Ka’hurst, and plural gems such as shadow emeralds.

Suggestions never create rules by themselves. **Add rule** or **Update rule** commits a choice to your draft. Opening an existing rule keeps its colors. If you already have a custom template with the same name as a new preset, suggestions prefer your version.

Click an existing rule in **Draft** to edit it. Use **Update rule** after a change, then **Save** and `/prism apply`. **Remove rule** follows the same save and apply process.

### Choose where colors appear

| Window | What to expect |
| --- | --- |
| Game | Main output, including container lists and rummage results |
| Room | Matching text in the Room window |
| Inventory | The standard Inventory pane, which may omit held items |
| All highlight-enabled windows | Matching text anywhere Genie supports string highlights |

You can combine Game, Room and Inventory. Paste a sentence into **Example line** to preview each window. The Inventory View tree and hand strip use their own styling.

### Match short descriptions

Suppose rummaging shows **a silver longsword with an amber pommel**, but looking in the bag shows **a silver longsword**. Select the long rule, enter `a silver longsword` under **Exact brief entry**, and click **Update rule**. For a generic entry like `a whistle`, use **Allow a shorter name for this item only**. Identical short entries will share a color.

For several items, paste the brief and rummage outputs from the same container into **Brief item names**. Keep the lists in the same order, click **Review pairs**, and confirm each match. Prism pairs existing full-description rules. It skips ambiguous matches.

### Make a gradient

![Cookies & Cream template with Sharp transitions enabled](docs/template.png)

Under **Selected rule**, click the gradient picker and type part of a name. Choose a swatch with the mouse or use ↑ and ↓ followed by Enter. Escape restores the previous selection. Select **Add rule** or **Update rule**, then **Save**.

![Searching for gold in the gradient picker](docs/picker.png)

Search **Draft** by full or brief item name. The search under **Gradient templates** respects the category filter. The picker always searches all available templates.
### Managing a large draft

![Favorite templates, compact rules and the sticky edit status](docs/workflow.png)

- **Favorites and Recent**. Click ☆ beside the picker to pin a named gradient. Open the picker without typing to see favorites first, then recent choices. The template category menu includes Favorites and Recent. Recent tracks the last eight distinct picks.
- **Compact view**. Toggle this beside Draft to show one line per rule. Hover for full text and details. Search still includes brief names.
- **Duplicate rule**. Copy the selected colors, matching options and window, then enter a unique phrase. The brief name clears to prevent a collision. Choose Add rule to commit the copy.
- **Duplicate template**. Choose Edit beside a template, then Duplicate. Adjust the proposed name and stops and choose Save template. The original remains available.
- **Save status**. Pending means the current item still needs Add rule or Update rule. Unsaved changes means the draft differs from the last loaded or verified save. Downloading JSON does not mark it saved.
- **Undo and Redo**. Up to 50 changes are available in this tab. Use the buttons or Ctrl/Cmd+Z and Ctrl/Cmd+Shift+Z outside text fields and menus. In a template dialog, save the template into the draft first or cancel. Undo never rewrites a file. Save again to persist the restored draft.

Favorites, recent template IDs and compact view are local browser preferences, independent of the configuration and undo history. They may last only for this tab if local file storage is unavailable. Opening another browser or moving Editor.html can reset them.


Expand **Gradient templates**. Click a colored name to copy its palette into the selected rule. Choose **New template** or **Edit** to name a gradient, change its color stops or add a background. Try a light background for black text. Click **Save template**, then **Save** in the main editor.

Check **Sharp transitions** to switch directly between color stops. Leave it off for smooth blends. You can also change this setting on a single item. **Cookies & Cream** uses sharp transitions and a gray background to keep the black and white letters readable. **Cocoa & Cream** blends warm browns into ivory on your usual background.

Prism includes **123 built-in templates**. Choose **All templates**, a material category, or **Custom** to narrow the list. The category filter leaves your inventory and selected rule unchanged.

![Sample item gradients for metals, stones, fabrics, woods and colors](docs/Prism-0.9.10.png)

[Preview the original 49 material gradients on sample items](docs/materials.png)

| Category | Templates |
| --- | --- |
| Runestones | Albredine, Asketine, Avaes, Axinite, Azurite, Calavarite, Celestite, Elbaite, Electrum, Erythrite, Hafaltu, Iheaneu'a, Ilmenite, Imnera, Indakar, Ithridu, Lemicule, Malachite, Obsidian, Quartz, Rhodonite, Scheelite, Selenite, Sraeth, Sunstone, Topaz, Xibaryl, Zengalmi |
| Effects | Flames, Lightning, Ice, Blood |
| Colors | Ivory, Mist Grey, Katamba-black, Xibar-blue, Yavash-red |
| Metals | Audrualm, Blackened Steel, Blued Steel, Brass, Bronze, Cambrinth, Copper, Damite, Darkstone, Diacan, Glaes, Gold, Haralun, Icesteel, Ilmenite, Indurium, Ithridu, Ka'hurst, Kertig, Lumium, Moonsilver, Niniam, Orichalcum, Palladium, Platinum, Rose Gold, Silver, Silversteel, Songsteel, Telothian, Tyrium, Vardite, White Gold |
| Woods | Bloodwood, Ebonwood, Gloomwood, Ironwood, Mistwood, Osage, Silverwillow, Spiritwood |
| Gems | Albredine, Amethyst, Black Diamond, Emerald, Fire Opal, Grazhite, Howlite, Jadeite, Katambite, Kyanite, Lightning Amethyst, Moonstone, Obsidian, Pearl, Penhetite, Ruby, Shadow Emerald, Star Sapphire, Sunstone, Xibarite, Xibaryl, Yavasite |
| Fabrics | Dergatine, Dreamweave, Elven Wool, Faeweave, Farandine, Firesilk, Lotusweave, Nightsilk, Silverweave, Spidersilk, Steelsilk, Watersilk |

The Runestones filter covers the [25 common minerals](https://elanthipedia.play.net/Runestones) plus Ithridu, Albredine and Obsidian. When a description says runestone, its mineral takes priority over color cues.

![Runestone samples](docs/Prism-runestones.png)

Flames recognizes flame and flames. Ice recognizes ice and icy. Lightning Amethyst keeps its own gem palette. Mist Grey matches mist or misty with grey or gray. The three moon colors, White Gold and Rose Gold accept spaces or hyphens. Plain Gold appears separately when another gold detail is mentioned. Xibaryl is a banded stone grouped with Gems for browsing. Xibarite has its own blue-to-white gradient. The palettes are artistic interpretations, especially Songsteel, Silverwillow and dyed fabrics. Colors stay fixed as game conditions change.

Editing or deleting a template leaves existing item colors intact. Select the updated template again to change an existing rule. **Restore missing presets** brings back deleted built-ins.

### Save or export your configuration

![Editor toolbar with Export JSON open, showing Save As and Download JSON](docs/export.png)

| Control | What it does |
| --- | --- |
| **Import JSON** | Load a configuration into the draft. The file on disk stays unchanged until you save. |
| **Export JSON → Save As…** | Choose a destination for `GeniePrism.json`. Subsequent saves in this tab use that file. |
| **Export JSON → Download JSON** | Download a copy without changing your save destination or revert point. |
| **Save** | Choose a file the first time, then write to it again while this tab stays open. |
| **Revert to Last Save** | Confirm to discard draft changes and return to the last successful Save or Save As, or the configuration loaded at startup. |

The editor shows the exact path Genie uses. If clipboard access is blocked, **Copy Path** selects the path for you to copy with Ctrl+C. Supported browsers may remember the last folder for **Save** separately from **Save As**. The first folder can vary. Within a tab, **Save** keeps writing to the last file you selected, including a **Save As** destination.

**File saved** means the editor read back the file it wrote. After **Save** or **Save As**, compare the 12-character Config ID in the editor with the one printed by `/prism check`. Matching IDs mean Genie read the same configuration text. A different ID can indicate another copy or a later edit. Check the path and UTC modification time shown by Genie. The browser cannot confirm the parent folder. Use `/prism apply` to update the live highlights.

If the browser blocks your user folder, choose **Export JSON → Download JSON**. Move the download to `%USERPROFILE%` with Explorer and check that the filename is `GeniePrism.json`. Your browser may have added a number.

In v0.9.3, **Save As…** and **Download JSON** are separate buttons, and **Revert to Last Save** is called **Reset to saved**.

### Tune performance

- A gradient can generate several Genie highlights. **Performance**, **Balanced** and **High** cap each matched phrase at 8, 16 and 32 shades. **Ultra** calculates each letter individually. Sharp transitions use only the selected stops. Short names or lower quality settings may skip some stops. Reduce quality if scrolling slows.
- The default apply limit is 2,048 generated highlights. You can save larger drafts and adjust quality before applying. Scope counts from `/prism check` count rules, not visible hits.

### Combat damage

In `/prism edit`, expand **Combat damage** and enable **Color damage in Game and Combat**. Choose a palette, adjust the six color stops, and optionally enable **Show damage level**. Choose one of the following scopes.

| Scope | Colored text |
| --- | --- |
| **Damage Result** (default) | Genie's gold hit result, including flavor text and injuries |
| **Damage Phrase** | The severity phrase and optional number |
| **Damage Phrase + Location** | The severity phrase, optional number and recognized body parts |

**Per-letter gradient** is optional and starts off. It cycles through seven shades of the hit's severity color. Solid combat colors use 24 highlights. Gradients use 168. Check the editor estimate before saving.

Existing configurations default to Damage Result and retain the previous enable, numbering and palette choices. The new controls apply to new hits in Game and Combat. No community settings package or changes to Genie are required.

Save to your active JSON. Prism colors the displayed copy of a hit. Script and trigger input stays unchanged. Missing or ambiguous gold spans fall back to the phrase. The location option recognizes common English body parts and may miss unusual wording.

**Upgrade from 0.9.7** — While idle, run `/prism clear` before `#plugin update Prism` so the old version can remove its own substitutes. Existing saved combat and equipment choices carry forward. If unexpected PrismEquip01 substitutes remain, stop and inspect the baseline. Do not delete unfamiliar rules.

**Verify** — Run `/prism check`, `/prism apply`, then `/prism baseline`. Look for **combat display ready** and compare Game and Combat counts before and after a new successful hit. Counts reset on apply and track displayed matches per window. A block or miss does not count. Visibility depends on your existing stream routing.

**Limits** — This uses internal Genie UI collections. The synthetic suite uses simulated windows and checks all 24 ranks including powerful (10), overwhelming (19) and annihilating (21). Earlier colors can win, and clickable damage phrases are skipped. A line may briefly show its original color. Displayed text can appear in scrollback and copied text. Clear stops new changes, but existing lines can retain numbers or changed formatting.

To keep equipment colors alone, uncheck combat, save and reapply. For an empty draft use `/prism clear`.

## Commands

| Command | Purpose |
| --- | --- |
| `/prism edit` | Open the local editor with your saved configuration and available catalog. |
| `/prism check` | Validate saved rules and check live pattern conflicts without applying them. |
| `/prism apply` | Replace this session’s Prism highlights with the saved rules. |
| `/prism auto` | Show the saved startup preference, configuration path and startup status. |
| `/prism auto on` or `/prism auto off` | Change the preference and back up the previous configuration when it changes. |
| `/prism clear` | Remove session highlights and cancel a pending startup attempt. |
| `/prism recover` | Preview replacement of verified legacy rules. The displayed confirmation command applies the saved configuration. |
| `/prism baseline` | Inspect highlight counts, presets and class states. |
| `/prism help` | Show the command guide. |

## Recover after an update

Older versions could leave highlights behind when Genie reloaded the DLL. An arrow conflict can be the first sign. Starting with 0.9.5, Prism attempts to remove its own unchanged rules on unload. Automatic apply never takes ownership of unknown rules.

1. Before opening `/prism edit`, run `/prism baseline`. Look for zero session rules and existing highlights in `PrismEquip01`. Back up your current `GeniePrism.json` locally.
2. Run `/prism recover`. This previews the old and new counts and the number of other highlights to preserve. Different old and new counts are fine if you saved edits.
3. Only if every listed `PrismEquip01` highlight is yours from Prism, enter the exact confirmation command shown within five minutes. If anyone used that class manually or the counts are unexpected, stop. An identical manually created rule is indistinguishable from a legacy rule.
4. Look for `recover OK`, then run `/prism baseline` and `/prism check`. The session count should match the saved count. Recovery already applies the new set. It keeps the inherited class, so a false cleanup claim is expected.

Recovery requires one contiguous block in the active character class. It checks patterns, colors, backgrounds, windows, scope, enabled state, matching options and sound/speech settings. It accepts an exact configuration or complete item groups in order at one quality level, including a gradient. For changed or removed items, it can compare against the configuration embedded in the last local editor page. Opening the editor regenerates that page.

If verification fails and you have the previous configuration, place a copy at `%USERPROFILE%\GeniePrism.json.recovery` and retry the preview. This optional file takes priority over the editor snapshot. Remove the extra copy after recovery. Keep your current JSON in place. If the match is still uncertain, leave the rules alone. A failed replacement rolls back the runtime snapshot when the host context stays stable. After a successful recovery, clear removes the new rules and does not recreate the old set.

## Troubleshooting

**Colors missing?** Check the saved path with `/prism auto`, verify the window scope and compare the exact displayed text. Earlier highlights, disabled classes or a line break can change what appears. Look at newly received text after applying.

**Auto-apply did not run?** Prism tries once at the first game prompt after the plugin loads. Manual apply or clear cancels that attempt. After switching profiles, use `/prism apply`. Reopen the editor after changing the preference in Genie so an older tab cannot overwrite it.

**Need to roll back?** Run `/prism clear` before unloading and compare `/prism baseline` with your original counts. Back up the DLL and configuration before upgrades. Avoid saving native highlight settings while Prism is applied. Clear cannot undo changes already saved by Genie.

## Privacy and support

The generated `%LOCALAPPDATA%\GeniePrism\Editor.html` can contain your inventory and saved settings. Keep that file, your XML, JSON and backups private. For [bug reports](https://github.com/swatjester/Prism/issues), include the Genie and Prism versions, the window and a fictional example.

Prism relies on Genie’s internal highlight engine. Client changes can affect compatibility. [Build instructions](BUILD.md) · [License](LICENSE)
