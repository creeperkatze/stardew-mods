import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { allMods, commitScope, fail, mainPart, partsOf } from './lib.mjs';

// Usage: node scripts/release.mjs <patch|minor|major|x.y.z> <mod> [--dry-run]
const args = process.argv.slice(2);
const dryRun = args.includes('--dry-run');
const [bump, mod] = args.filter((argument) => !argument.startsWith('--'));

const git = (...values) => execFileSync('git', values, { encoding: 'utf8' }).trim();

if (!bump || !allMods.includes(mod)) {
	fail(
		`usage: pnpm release <patch|minor|major|x.y.z> <mod> [--dry-run]. Mods: ${allMods.join(', ')}`,
	);
}

// Every part of a mod has its version
const manifestPaths = partsOf(mod).map((part) => `${part}/manifest.json`);
const manifestPath = `${mainPart(mod)}/manifest.json`;
const changelogPath = `${mod}/CHANGELOG.md`;

const manifest = readFileSync(manifestPath, 'utf8');
const versionPattern = /("Version"\s*:\s*")([^"]*)"/;
const current = manifest.match(versionPattern)?.[2];
if (!current) fail(`Missing Version in ${manifestPath}`);

const [major, minor, patch] = current.split('.').map(Number);
const next =
	{
		major: `${major + 1}.0.0`,
		minor: `${major}.${minor + 1}.0`,
		patch: `${major}.${minor}.${patch + 1}`,
	}[bump] ?? bump;
if (!/^\d+\.\d+\.\d+$/.test(next)) fail(`Unknown version bump: ${bump}`);

// The manifest's own version can be released once, like the first version of a mod
const tag = `${mod}/v${next}`;
const released = () =>
	git('tag', '--list', tag) || git('ls-remote', '--tags', 'origin', `refs/tags/${tag}`);
if (next === current && released()) fail(`${tag} is already released`);
if (git('status', '--porcelain')) fail('Commit or stash your changes first');
if (git('branch', '--show-current') !== 'main') fail('Release from the main branch');

const changelog = readFileSync(changelogPath, 'utf8').replace(/\r\n/g, '\n');
const unreleased = changelog.split(/^## /m).find((section) => section.startsWith('[Unreleased]'));
const notes = unreleased?.slice('[Unreleased]'.length).trim();
if (!notes) fail(`Nothing under ## [Unreleased] in ${changelogPath}`);

console.log(`${mod}: ${current === next ? next : `${current} -> ${next}`}, tag ${tag}`);
if (dryRun) process.exit(0);

const date = new Date().toISOString().slice(0, 10);
writeFileSync(
	changelogPath,
	changelog.replace('## [Unreleased]', `## [Unreleased]\n\n## [${next}] - ${date}`),
);
for (const path of manifestPaths) {
	writeFileSync(path, readFileSync(path, 'utf8').replace(versionPattern, `$1${next}"`));
}
git('add', ...manifestPaths, changelogPath);
const message = `chore(${commitScope(mod)}): release ${next}`;
git('commit', '-m', message);
git('tag', '-a', tag, '-m', message);
git('push', '--atomic', 'origin', 'HEAD', `refs/tags/${tag}`);
console.log(`Pushed ${tag}`);
