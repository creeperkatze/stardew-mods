# Stardew Valley Mods

All my Stardew Valley mods in one place.

![GitHub Branch Check Runs](https://img.shields.io/github/check-runs/creeperkatze/stardew-mods/main)
![GitHub Issues](https://img.shields.io/github/issues/creeperkatze/stardew-mods)
![GitHub Pull Requests](https://img.shields.io/github/issues-pr/creeperkatze/stardew-mods)
![GitHub Repo stars](https://img.shields.io/github/stars/creeperkatze/stardew-mods?style=flat)

[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/creeperkatze)

## 🔗 Quick links

- 🐛 [Report a bug](https://github.com/creeperkatze/stardew-mods/issues/new?template=1-bug_report.yml)
- 💡 [Suggest a feature](https://github.com/creeperkatze/stardew-mods/issues/new?template=2-feature_request.yml)

## 📦 Mods

<table>
  <tr>
    <th>Icon</th>
    <th>Name</th>
    <th>Description</th>
    <th>Links</th>
    <th>Requires</th>
  </tr>
  <tr>
    <td><img src="MoreGermanTextures/media/icon.png" width="48"></td>
    <td><a href="MoreGermanTextures">More German Textures</a></td>
    <td>Translates textures the game's German translation leaves out and improves existing translated ones.</td>
    <td nowrap>
      <a href="https://www.nexusmods.com/stardewvalley/mods/56488"><img src="https://images.nexusmods.com/favicons/ReskinOrange/favicon-32x32.png" width="16" alt=""> Nexus Mods</a><br>
      <a href="https://www.curseforge.com/projects/1863744"><img src="https://cdn.simpleicons.org/curseforge" width="16" alt=""> CurseForge</a>
    </td>
    <td nowrap><a href="https://www.nexusmods.com/stardewvalley/mods/1915">Content Patcher</a></td>
  </tr>
  <tr>
    <td><img src="GermanRSVTextures/media/icon.png" width="48"></td>
    <td><a href="GermanRSVTextures">German RSV Textures</a></td>
    <td>Translates Ridgeside Village's textures into German.</td>
    <td nowrap>
      <a href="https://www.nexusmods.com/stardewvalley/mods/57608"><img src="https://images.nexusmods.com/favicons/ReskinOrange/favicon-32x32.png" width="16" alt=""> Nexus Mods</a><br>
      <a href="https://www.curseforge.com/projects/1898469"><img src="https://cdn.simpleicons.org/curseforge" width="16" alt=""> CurseForge</a>
    </td>
    <td nowrap>
      <a href="https://www.nexusmods.com/stardewvalley/mods/1915">Content Patcher</a><br>
      <a href="https://www.nexusmods.com/stardewvalley/mods/7286">Ridgeside Village</a>
    </td>
  </tr>
  <tr>
    <td><img src="GermanSVETextures/media/icon.png" width="48"></td>
    <td><a href="GermanSVETextures">German SVE Textures</a></td>
    <td>Translates Stardew Valley Expanded's textures into German.</td>
    <td nowrap>
      <a href="https://www.nexusmods.com/stardewvalley/mods/57610"><img src="https://images.nexusmods.com/favicons/ReskinOrange/favicon-32x32.png" width="16" alt=""> Nexus Mods</a><br>
      <a href="https://www.curseforge.com/projects/1901624"><img src="https://cdn.simpleicons.org/curseforge" width="16" alt=""> CurseForge</a>
    </td>
    <td nowrap>
      <a href="https://www.nexusmods.com/stardewvalley/mods/1915">Content Patcher</a><br>
      <a href="https://www.nexusmods.com/stardewvalley/mods/28284">Cross-Mod Compatibility Tokens</a><br>
      <a href="https://www.nexusmods.com/stardewvalley/mods/3753">Stardew Valley Expanded</a>
    </td>
  </tr>
  <tr>
    <td><img src="YetAnotherModMenu/media/icon.png" width="48"></td>
    <td><a href="YetAnotherModMenu">Yet Another Mod Menu</a></td>
    <td>All your mods in one menu. View their details and links, configure them and find out which ones have updates available.</td>
    <td nowrap>
      <a href="https://www.nexusmods.com/stardewvalley/mods/56735"><img src="https://images.nexusmods.com/favicons/ReskinOrange/favicon-32x32.png" width="16" alt=""> Nexus Mods</a><br>
      <a href="https://www.curseforge.com/projects/1865759"><img src="https://cdn.simpleicons.org/curseforge" width="16" alt=""> CurseForge</a>
    </td>
    <td></td>
  </tr>
</table>

## 🛠️ Development

Run `pnpm install` first. The scripts need Node.js 22.2 or newer. Without a mod name they run for every mod.

| Command                                    | What it does                                                                        |
| ------------------------------------------ | ----------------------------------------------------------------------------------- |
| `pnpm check [mod]`                         | Validate manifest.json, content.json and i18n                                       |
| `pnpm build [mod]`                         | Zip a mod into `dist/`                                                              |
| `pnpm dev [mod]`                           | Build a mod if needed, link it into the game's Mods folder and start SMAPI          |
| `pnpm export [mod]`                        | Export the pack's PNGs from the Paint.NET documents in `pdn/` and delete stale ones |
| `pnpm release <patch\|minor\|major> <mod>` | Release a mod from `## [Unreleased]` in its changelog                               |
| `pnpm description [mod]`                   | Convert a mod's Nexus description to HTML, e.g. for CurseForge                      |

Set `STARDEW_PATH` if the game isn't in the default Steam folder, and `PAINTDOTNET_DIR` if Paint.NET isn't in `C:\Program Files\paint.net`.
