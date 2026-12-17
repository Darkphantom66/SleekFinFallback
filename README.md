# SleekFin Fallback

A companion plugin for [SleekFin](https://github.com/varunaditya-plus/SleekFin). On devices whose browser can't run SleekFin, it switches SleekFin off and shows a CSS theme instead ([JellyThemes](https://github.com/kingchenc/JellyThemes) by default). Devices that can run SleekFin are not touched.

Built for TVs like the LG C9 (webOS 4.5, Chromium 53), where SleekFin's layout breaks.

## How it works

The plugin adds a small script at the very top of Jellyfin Web's `index.html` (through the File Transformation plugin), ahead of everything SleekFin adds.

- The script asks the browser whether it supports the CSS `:has()` selector, which SleekFin depends on. Chrome 105+, Safari 15.4+ and Firefox 121+ pass.
- If it passes, the script does nothing.
- If it fails, it watches the page while it loads and disables every element SleekFin adds (all marked `data-sleekfin-asset` or `data-sleekfin-boot`) before they load or run. It then adds the fallback theme and your Fallback CSS as the last stylesheet in `<head>`, the same way Jellyfin applies Custom CSS.

The script is plain ES5 so it runs on old TV browsers. SleekFin itself is not modified, so SleekFin updates keep working.

Pages that get the fallback have `data-sleekfin-fallback` on `<html>` (`unsupported` or `forced`), so your own CSS can target them.

## Requirements

- Jellyfin 12
- File Transformation plugin
- SleekFin (without it, the plugin just applies the fallback theme on old devices)

## Settings (SleekFin Fallback in the dashboard sidebar)

- **Enable fallback**: when off, every device gets SleekFin.
- **Fallback theme**: one of the six JellyThemes, a custom stylesheet URL, or none. With none, you can paste any theme's install snippet (its `@import` lines) at the top of Fallback CSS.
- **Theme options** (JellyThemes only): switches and sliders for the same settings as the JellyThemes preview page: effects, top bar, logo and server name, accent colour, cards, item pages, footer and jellyfish, and the login page. They're saved as JellyThemes CSS variables. The recommended starting point uses Jellyfin's logo with the server name, hides the My Media labels and the footer, and lightens effects in TV mode.
- **Fallback CSS**: free-form CSS applied after the theme options, so it wins over them.

On fallback devices the CSS order is: Jellyfin's own styles, your Branding Custom CSS, the device's own custom CSS, then the plugin's theme, theme options and Fallback CSS, kept last on the page. Later layers win ties, but `!important` or a more specific selector in an earlier layer still beats them.

## Testing on a computer

Add `?sleekfin=off` to the address (for example `http://192.168.5.70:8096/web/?sleekfin=off`) to see the fallback in a modern browser. `?sleekfin=auto` goes back to automatic detection, and `?sleekfin=on` forces SleekFin. The choice is stored per browser.

Jellyfin's web client is cached heavily. After installing or changing settings, reload with DevTools open and **Disable cache** ticked.

## Building and installing

The GitHub Actions workflow builds the plugin and publishes a plugin repository, so you don't need .NET installed.

1. Create a **public** GitHub repository and push this folder to it.
2. In the repository, open **Actions → Release → Run workflow**, and enter a version such as `1.0.0.0`.
3. When it finishes, add this repository URL in Jellyfin under **Dashboard → Plugins → Repositories**:
   `https://raw.githubusercontent.com/<your-user>/<your-repo>/main/manifest.json`
4. Install **SleekFin Fallback** from the catalog and restart Jellyfin.

To build locally instead (needs the .NET 10 SDK):

```
dotnet build src/Jellyfin.Plugin.SleekFinFallback/Jellyfin.Plugin.SleekFinFallback.csproj -c Release
```

Then copy `Jellyfin.Plugin.SleekFinFallback.dll` from `bin/Release/net10.0/` into a new folder under your Jellyfin `config/data/plugins/` and restart.

## Checking it on the TV

After a restart, the Jellyfin log should show `SleekFin Fallback registered its Jellyfin Web transformation.` On the TV, the Jellyfin app may still use its cached copy of the page. If the TV still shows the broken SleekFin layout, clear the app's data or reinstall the app.
