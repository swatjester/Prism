# Prism

Give your DragonRealms equipment its own colors in [Genie 5](https://github.com/GenieClient/Genie5). Pick an item from Inventory View or enter its description, choose a solid color or gradient, and preview it in Game, Room and Inventory.

## Install and update

Choose either method once a stable release is available.

**Genie menu** — Open **Help → Check for Updates… → Plugins → Add Source…** and paste `https://github.com/swatjester/Prism`. Select Prism to install or update it.

**Genie command line** — Run these commands one at a time.

```text
#plugin add swatjester/Prism
#plugin update Prism
```

Once you add the source, check the Help menu for future updates. Keep only one copy of Prism installed. If you previously installed a review build manually, back up your settings and clear its highlights before switching.

## First highlight

1. Enter `/prism edit`. Select an item or choose **New rule** and type a phrase such as `a silver longsword`.
2. Choose a gradient and the windows where it should appear. Include **Game** for inventory commands printed in the main window.
3. Click **Add rule** and **Save**. Choose `GeniePrism.json` in your Windows user folder. If the browser blocks that folder, use **Download JSON** and move the file there using Explorer.
4. Run `/prism check`, then `/prism apply`. Look for the item in fresh output.

To apply automatically, enable **Auto-apply** under Startup and save. Prism checks this setting once at the first game prompt after loading. Use manual apply after switching profiles.

| Command | Purpose |
| --- | --- |
| `/prism edit` | Open the local editor with saved rules and any available catalog. |
| `/prism auto` | Read the saved auto-apply preference and path. Add `on` or `off` to change it offline. |
| `/prism check` | Validate the saved configuration and count generated highlights. |
| `/prism apply` | Replace this session’s Prism highlights with the saved rules. |
| `/prism clear` | Remove session highlights and cancel pending auto-apply. |
| `/prism baseline` | Inspect highlight counts, presets and class states. |
| `/prism help` | Show the command guide. |

## Getting the look right

- **Brief names.** Paste brief and rummage lists from the same container in the same order. Review each pair. For a single item, enter an exact brief name including its article. Identical brief descriptions share the same color.
- **Gradients.** Click a template to copy its colors. Edit or create a template to change the color stops and background. Existing rules keep their copies. Try a light background for black lettering.
- **Catalog.** The editor previews saved and committed draft rules. Category filters estimate item types from names and nesting. A scan can include duplicate items. The Inventory View tree and hand strip keep their native styling.
- **Performance.** One item can generate many highlights. Lower gradient quality if scrolling slows. The default apply limit is 2,048. Saving a larger draft is allowed.

## Privacy and recovery

Keep `%USERPROFILE%\GeniePrism.json` and `%LOCALAPPDATA%\GeniePrism\Editor.html` private. The generated page can contain your character inventory and settings. Rules are shared across characters using the same Windows configuration.

Prism uses Genie’s internal highlight engine. Client updates may affect compatibility. Back up your configuration before upgrades. Run `/prism clear` before unloading or updating, then compare `/prism baseline` with your original counts. Avoid saving native highlight settings while Prism is applied. Clear cannot reverse settings already saved by Genie.

For bug reports, include the Genie and Prism versions, the window, and a short invented example that reproduces the issue.

[Build and release instructions](BUILD.md)
