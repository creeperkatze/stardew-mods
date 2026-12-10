import { spawnSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { basename, join, relative } from 'node:path';

export const fail = (message) => {
	console.error(`error: ${message}`);
	process.exit(1);
};

// Content Patcher allows comments and trailing commas
export const readJson = (path) =>
	JSON.parse(
		readFileSync(path, 'utf8')
			.replace(/^\uFEFF/, '')
			.replace(/("(?:\\.|[^"\\])*")|\/\/.*|\/\*[\s\S]*?\*\//g, '$1')
			.replace(/,(\s*[}\]])/g, '$1'),
	);

export const contentPatcher = 'Pathoschild.ContentPatcher';

const folders = (dir) =>
	readdirSync(dir, { withFileTypes: true })
		.filter((entry) => entry.isDirectory() && !entry.name.startsWith('.'))
		.map((entry) => entry.name);

// The .csproj of a C# SMAPI mod, which sits directly in its mod folder
export const csprojOf = (mod) => {
	const file = readdirSync(mod).find((name) => name.endsWith('.csproj'));
	return file ? `${mod}/${file}` : undefined;
};

// A property set in a .csproj, or its default
export const csprojProperty = (mod, name, fallback) =>
	readFileSync(csprojOf(mod), 'utf8').match(new RegExp(`<${name}>(.*?)</${name}>`))?.[1] ??
	fallback;

// The content packs in a mod's subfolders, for any framework
export const packsOf = (mod) =>
	folders(mod)
		.filter((folder) => !['bin', 'obj'].includes(folder))
		.filter((folder) => existsSync(`${mod}/${folder}/manifest.json`))
		.map((folder) => `${mod}/${folder}`);

// Every folder in a mod with a manifest.json: its C# mod first, then its content packs
export const partsOf = (mod) => [
	...(csprojOf(mod) && existsSync(`${mod}/manifest.json`) ? [mod] : []),
	...packsOf(mod),
];

export const isContentPatcherPack = (part) =>
	readJson(`${part}/manifest.json`).ContentPackFor?.UniqueID === contentPatcher;

// The part a mod's name and version come from: its C# mod, its only pack or its only Content Patcher pack
export const mainPart = (mod) => {
	if (csprojOf(mod)) return mod;
	const packs = packsOf(mod);
	if (packs.length === 1) return packs[0];
	const candidates = packs.filter(isContentPatcherPack);
	if (candidates.length !== 1) {
		fail(`${mod} has several content packs but not exactly one Content Patcher pack to name it`);
	}
	return candidates[0];
};

export const allMods = folders('.').filter(
	(mod) => mod !== 'node_modules' && partsOf(mod).length > 0,
);

export const manifestOf = (mod) => readJson(`${mainPart(mod)}/manifest.json`);

// A mod's commit scope is its folder name's initials, e.g. mgt for MoreGermanTextures
export const commitScope = (mod) =>
	mod
		.match(/[A-Z0-9]/g)
		.join('')
		.toLowerCase();

// A mod's folder in the Mods folder and its zip. Several parts go in one folder named after the mod.
export const modFolderName = (mod) => {
	const parts = partsOf(mod);
	if (parts.length > 1) return manifestOf(mod).Name;
	return csprojOf(mod)
		? csprojProperty(mod, 'ModFolderName', basename(csprojOf(mod), '.csproj'))
		: basename(parts[0]);
};

// The mods named in args, or all of them
export const modsFrom = (args) => {
	for (const mod of args) {
		if (!allMods.includes(mod)) fail(`No mod named ${mod}. Mods: ${allMods.join(', ')}`);
	}
	return args.length ? args : allMods;
};

export const filesIn = (dir) =>
	readdirSync(dir, { recursive: true, withFileTypes: true })
		.filter((entry) => entry.isFile())
		.map((entry) => relative(dir, join(entry.parentPath, entry.name)).replaceAll('\\', '/'))
		.sort();

const steam = 'C:/Program Files (x86)/Steam/steamapps/common/Stardew Valley';
export const gamePath = process.env.STARDEW_PATH || (existsSync(steam) ? steam : undefined);

// Without a game path, ModBuildConfig looks for the game itself
export const dotnetBuild = (mod, ...options) => {
	const game = gamePath ? [`-p:GamePath=${gamePath}`] : [];
	const { status } = spawnSync(
		'dotnet',
		['build', csprojOf(mod), '--nologo', '-v', 'quiet', ...game, ...options],
		{ stdio: 'inherit' },
	);
	if (status !== 0) fail(`${mod}: build failed. Close the game if it's running.`);
};
