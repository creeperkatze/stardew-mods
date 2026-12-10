import { spawn } from 'node:child_process';
import { existsSync, lstatSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { basename, resolve } from 'node:path';
import {
	csprojOf,
	csprojProperty,
	dotnetBuild,
	fail,
	gamePath,
	manifestOf,
	modsFrom,
	packsOf,
	readJson,
} from './lib.mjs';

// Usage: node scripts/dev.mjs [mod...] [--no-launch] [--remove]
const args = process.argv.slice(2);
const remove = args.includes('--remove');
const launch = !remove && !args.includes('--no-launch');
if (!gamePath || !existsSync(`${gamePath}/Mods`)) {
	fail(
		`No Mods folder in ${gamePath ?? 'the default Steam folder'}. Set STARDEW_PATH to the game folder.`,
	);
}
const mods = modsFrom(args.filter((argument) => !argument.startsWith('--')));
const codeMods = mods.filter(csprojOf);

for (const mod of mods) {
	const csproj = csprojOf(mod);
	// Directory.Build.props makes ModBuildConfig put a C# mod in its bin/Mods folder
	const code = csproj
		? [`${mod}/bin/Mods/${csprojProperty(mod, 'ModFolderName', basename(csproj, '.csproj'))}`]
		: [];
	const links = [...code, ...packsOf(mod)].map((folder) => ({
		folder,
		link: `${gamePath}/Mods/${basename(folder)}`,
	}));
	for (const { link } of links) {
		const existing = lstatSync(link, { throwIfNoEntry: false });
		if (existing && !existing.isSymbolicLink()) {
			fail(`${link} is an installed copy. Remove it first.`);
		}
	}
	if (!remove && csproj) {
		dotnetBuild(mod);
		if (!existsSync(code[0])) fail(`${mod}: the build didn't create ${code[0]}`);
	}
	for (const { folder, link } of links) {
		if (lstatSync(link, { throwIfNoEntry: false })) rmSync(link);
		if (!remove) symlinkSync(resolve(folder), link, 'junction');
		console.log(`${mod}: ${remove ? 'removed' : 'linked'} ${link}`);
	}
}

// C# mods log their details while they're worked on, set in SMAPI's own override file
if (codeMods.length) {
	const ids = codeMods.map((mod) => manifestOf(mod).UniqueID);
	const file = `${gamePath}/smapi-internal/config.user.json`;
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
	const smapi = `${gamePath}/StardewModdingAPI.exe`;
	if (!existsSync(smapi)) fail(`SMAPI isn't installed in ${gamePath}`);
	// start opens SMAPI in its own console window
	spawn('cmd.exe', ['/c', 'start', '"SMAPI"', `"${smapi}"`], {
		cwd: gamePath,
		windowsVerbatimArguments: true,
		stdio: 'ignore',
	});
	console.log('Started SMAPI');
}
