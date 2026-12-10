import { existsSync } from 'node:fs';
import { basename } from 'node:path';
import {
	contentPatcher,
	csprojOf,
	csprojProperty,
	filesIn,
	mainPart,
	modsFrom,
	partsOf,
	readJson,
} from './lib.mjs';

// Usage: node scripts/check.mjs [mod...]
// The mod or, in a mod with several parts, the part being checked
let scope;
let errors = 0;
const error = (message) => {
	errors++;
	console.error(`${scope}: error: ${message}`);
};
const warn = (message) => console.warn(`${scope}: warning: ${message}`);

const parse = (path) => {
	try {
		return readJson(path);
	} catch (exception) {
		error(`${path}: ${exception.message}`);
	}
};

const list = (text) =>
	String(text ?? '')
		.split(',')
		.map((value) => value.trim())
		.filter(Boolean);

const checkManifest = (manifest, mod, part) => {
	for (const field of ['Name', 'Author', 'Version', 'Description', 'UniqueID']) {
		if (!manifest[field]) error(`manifest.json has no ${field}`);
	}
	if (!/^\d+\.\d+\.\d+$/.test(manifest.Version)) {
		error(`manifest.json Version ${manifest.Version} is not x.y.z`);
	}
	if (manifest.UpdateKeys?.some((key) => key.includes('?'))) {
		warn(`manifest.json has a placeholder update key: ${manifest.UpdateKeys}`);
	}
	if (part === mod) {
		const assembly = csprojProperty(mod, 'AssemblyName', basename(csprojOf(mod), '.csproj'));
		if (manifest.EntryDll !== `${assembly}.dll`) {
			error(`manifest.json EntryDll should be ${assembly}.dll`);
		}
		if (csprojProperty(mod, 'ModFolderName', assembly) !== manifest.Name) {
			error(
				`the .csproj should set <ModFolderName>${manifest.Name}</ModFolderName> after its manifest`,
			);
		}
		return;
	}
	if (!manifest.ContentPackFor?.UniqueID) error('manifest.json has no ContentPackFor');
	const prefix = manifest.ContentPackFor?.UniqueID === contentPatcher ? '[CP]' : '[...]';
	const folder = basename(part);
	if (
		prefix === '[CP]'
			? folder !== `[CP] ${manifest.Name}`
			: !/^\[[^\]]+\] /.test(folder) || !folder.endsWith(`] ${manifest.Name}`)
	) {
		error(`the pack folder should be named "${prefix} ${manifest.Name}" after its manifest`);
	}
};

// Every value each token can take
const tokenValues = (content) => {
	const config = content.ConfigSchema ?? {};
	const tokens = { season: ['spring', 'summer', 'fall', 'winter'] };
	for (const [field, schema] of Object.entries(config)) {
		tokens[field.toLowerCase()] = list(schema.AllowValues);
	}
	const dynamic = {};
	for (const { Name, Value, When = {} } of content.DynamicTokens ?? []) {
		const values = (dynamic[Name.toLowerCase()] ??= new Set());
		const field = String(Value).match(/^\{\{\s*(\w+)\s*\}\}$/)?.[1];
		if (!String(Value).includes('{{')) {
			values.add(String(Value));
		} else if (config[field]) {
			// Values ruled out by a condition like "Field |contains=automatic": false
			const excluded = Object.entries(When)
				.filter(([, condition]) => String(condition).toLowerCase() === 'false')
				.flatMap(([key]) => list(key.match(/\|\s*contains\s*=(.+)$/i)?.[1]));
			for (const value of tokens[field.toLowerCase()]) {
				if (!excluded.includes(value)) values.add(value);
			}
		} else {
			error(`can't work out the values of dynamic token ${Name}: ${Value}`);
		}
	}
	for (const [name, values] of Object.entries(dynamic)) tokens[name] = [...values];
	return tokens;
};

// A path for every combination of its tokens' values
const expand = (path, tokens) => {
	const match = path.match(/\{\{\s*([^}|:\s]+)\s*\}\}/);
	if (!match) return [path];
	const values = tokens[match[1].toLowerCase()];
	if (!values) return (error(`unknown token ${match[0]} in ${path}`), []);
	return values.flatMap((value) => expand(path.replace(match[0], value), tokens));
};

const checkPatches = (pack, changes, tokens) => {
	const used = new Set();
	for (const { Action, Target, FromFile, When = {} } of changes) {
		if (!FromFile) continue;
		const optional = Object.entries(When).some(
			([key, value]) =>
				/^hasfile\s*:\s*\{\{\s*fromfile\s*\}\}$/i.test(key) && String(value) === 'true',
		);
		for (const file of expand(FromFile.replace(/\/{2,}/g, '/'), tokens)) {
			used.add(file);
			if (!optional && !existsSync(`${pack}/${file}`)) {
				error(`missing ${file} (${Action} ${Target})`);
			}
		}
	}
	if (existsSync(`${pack}/assets`)) {
		for (const file of filesIn(`${pack}/assets`)) {
			// Files starting with a dot aren't released
			if (file.split('/').some((part) => part.startsWith('.'))) continue;
			if (!used.has(`assets/${file}`)) warn(`assets/${file} isn't used by any patch`);
		}
	}
	return used;
};

const checkTranslations = (pack, config) => {
	if (!existsSync(`${pack}/i18n`)) return;
	const languages = filesIn(`${pack}/i18n`);
	if (!languages.includes('default.json')) return error('i18n has no default.json');
	const fallback = parse(`${pack}/i18n/default.json`) ?? {};
	for (const [field, schema] of Object.entries(config)) {
		const values = list(schema.AllowValues);
		const keys = [`config.${field}.name`, `config.${field}.description`];
		if (values.join() !== 'true,false') {
			keys.push(...values.map((value) => `config.${field}.values.${value}`));
		}
		for (const key of keys) if (!(key in fallback)) warn(`i18n/default.json has no ${key}`);
	}
	for (const language of languages.filter((file) => file !== 'default.json')) {
		const translation = parse(`${pack}/i18n/${language}`) ?? {};
		for (const key in fallback) if (!(key in translation)) warn(`i18n/${language} has no ${key}`);
		for (const key in translation) {
			if (!(key in fallback)) error(`i18n/${language} has ${key}, which default.json doesn't`);
		}
	}
};

const checkPart = (mod, part) => {
	const manifest = parse(`${part}/manifest.json`);
	if (!manifest) return;
	checkManifest(manifest, mod, part);
	if (manifest.ContentPackFor?.UniqueID !== contentPatcher) {
		checkTranslations(part, {});
		console.log(`${scope}: checked the manifest and i18n`);
		return manifest;
	}
	const content = parse(`${part}/content.json`);
	if (!content) return manifest;
	const used = checkPatches(part, content.Changes ?? [], tokenValues(content));
	checkTranslations(part, content.ConfigSchema ?? {});
	console.log(`${scope}: checked ${used.size} asset paths`);
	return manifest;
};

for (const mod of modsFrom(process.argv.slice(2))) {
	const parts = partsOf(mod);
	if (csprojOf(mod) && parts[0] !== mod) {
		scope = mod;
		error('a C# mod needs a manifest.json next to its .csproj');
	}
	const manifests = parts.map((part) => {
		scope = parts.length > 1 ? part : mod;
		return checkPart(mod, part);
	});
	scope = mod;
	const { Version } = manifests[parts.indexOf(mainPart(mod))] ?? {};
	const ids = new Set();
	manifests.forEach((manifest, index) => {
		if (!manifest) return;
		if (manifest.Version !== Version) {
			error(
				`${parts[index]} has version ${manifest.Version}, not ${Version} like ${mainPart(mod)}`,
			);
		}
		if (ids.has(manifest.UniqueID))
			error(`more than one part has the UniqueID ${manifest.UniqueID}`);
		ids.add(manifest.UniqueID);
	});
}

if (errors) process.exit(1);
