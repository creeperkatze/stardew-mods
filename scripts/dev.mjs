import { spawn, spawnSync } from 'node:child_process';
import { existsSync, lstatSync, readFileSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { basename, dirname, resolve } from 'node:path';
import { allMods, codeMods, csprojOf, fail, packDir, readJson } from './lib.mjs';

// Usage: node scripts/dev.mjs [mod...] [--no-launch] [--remove]
const args = process.argv.slice(2);
const remove = args.includes('--remove');
const launch = !remove && !args.includes('--no-launch');
const game =
	process.env.STARDEW_PATH ?? 'C:/Program Files (x86)/Steam/steamapps/common/Stardew Valley';
if (!existsSync(`${game}/Mods`)) {
	fail(`No Mods folder in ${game}. Set STARDEW_PATH to the game folder.`);
}

const names = args.filter((argument) => !argument.startsWith('--'));
for (const mod of names) {
	if (!allMods.includes(mod) && !codeMods.includes(mod)) {
		fail(`No mod named ${mod}. Mods: ${[...allMods, ...codeMods].join(', ')}`);
	}
}
const mods = names.length ? names : [...allMods, ...codeMods];

for (const mod of mods.filter((mod) => allMods.includes(mod))) {
	const pack = packDir(mod);
	const link = `${game}/Mods/${basename(pack)}`;
	const existing = lstatSync(link, { throwIfNoEntry: false });
	if (existing && !existing.isSymbolicLink()) {
		fail(`${link} is an installed copy. Remove it first.`);
	}
	if (existing) rmSync(link);
	if (!remove) symlinkSync(resolve(pack), link, 'junction');
	console.log(`${mod}: ${remove ? 'removed' : 'linked'} ${link}`);
}

// ModBuildConfig copies a C# mod into the Mods folder when it builds
for (const mod of mods.filter((mod) => codeMods.includes(mod))) {
	const csproj = csprojOf(mod);
	if (remove) {
		const folderName =
			readFileSync(csproj, 'utf8').match(/<ModFolderName>(.*?)<\/ModFolderName>/)?.[1] ??
			basename(csproj, '.csproj');
		rmSync(`${game}/Mods/${folderName}`, { recursive: true, force: true });
		console.log(`${mod}: removed ${game}/Mods/${folderName}`);
		continue;
	}
	const build = spawnSync(
		'dotnet',
		['build', csproj, '--nologo', '-v', 'quiet', `-p:GamePath=${game}`, '-p:EnableModZip=false'],
		{ stdio: 'inherit' },
	);
	if (build.status !== 0) fail(`${mod}: build failed. Close the game if it's running.`);
	console.log(`${mod}: built into ${game}/Mods`);
}

// C# mods log their details while they're worked on, set in SMAPI's own override file
const ids = mods
	.filter((mod) => codeMods.includes(mod))
	.map((mod) => readJson(`${dirname(csprojOf(mod))}/manifest.json`).UniqueID);
if (ids.length) {
	const file = `${game}/smapi-internal/config.user.json`;
	const config = existsSync(file) ? readJson(file) : {};
	const verbose = new Set(config.VerboseLogging ?? []);
	for (const id of ids) {
		if (remove) verbose.delete(id);
		else verbose.add(id);
	}
	config.VerboseLogging = [...verbose];
	writeFileSync(file, `${JSON.stringify(config, null, '\t')}\n`);
	console.log(`${remove ? 'Turned off' : 'Turned on'} verbose logging for ${ids.join(', ')}`);
}

if (launch) {
	const smapi = `${game}/StardewModdingAPI.exe`;
	if (!existsSync(smapi)) fail(`SMAPI isn't installed in ${game}`);
	// start opens SMAPI in its own console window
	spawn('cmd.exe', ['/c', 'start', '"SMAPI"', `"${smapi}"`], {
		cwd: game,
		windowsVerbatimArguments: true,
		stdio: 'ignore',
	});
	console.log('Started SMAPI');
}
