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
- 💬 [Ask for help on Discord](https://discord.gg/Qds5QMrnDv)

## 📦 Mods

| Icon                                                        | Name                                         | Description                                                                                         | Links                                                                                                                                                                                                                                                                                                                | Requires                                                                  |
| ----------------------------------------------------------- | -------------------------------------------- | --------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------- |
| <img src="more-german-textures/media/icon.png" width="48" > | [More German Textures](more-german-textures) | Translates textures the game's German translation leaves out and improves existing translated ones. | <img src="https://images.nexusmods.com/favicons/ReskinOrange/favicon-32x32.png" width="16" alt="">&nbsp;[Nexus&nbsp;Mods](https://www.nexusmods.com/stardewvalley/mods/56488)<br><img src="https://cdn.simpleicons.org/curseforge" width="16" alt="">&nbsp;[CurseForge](https://www.curseforge.com/projects/1863744) | [Content&nbsp;Patcher](https://www.nexusmods.com/stardewvalley/mods/1915) |

## 🛠️ Development

Run `pnpm install` first. The scripts need Node.js 22.2 or newer. Without a mod name they run for every mod.

| Command                                    | What it does                                                                        |
| ------------------------------------------ | ----------------------------------------------------------------------------------- |
| `pnpm check [mod]`                         | Validate manifest.json, content.json and i18n                                       |
| `pnpm build [mod]`                         | Zip a mod into `dist/`                                                              |
| `pnpm dev [mod]`                           | Link a mod into the game's Mods folder and start SMAPI                              |
| `pnpm export [mod]`                        | Export the pack's PNGs from the Paint.NET documents in `pdn/` and delete stale ones |
| `pnpm release <patch\|minor\|major> <mod>` | Release a mod from `## [Unreleased]` in its changelog                               |
| `pnpm description [mod]`                   | Convert a mod's Nexus description to Markdown, e.g. for CurseForge                  |

Set `STARDEW_PATH` if the game isn't in the default Steam folder, and `PAINTDOTNET_DIR` if Paint.NET isn't in `C:\Program Files\paint.net`.
