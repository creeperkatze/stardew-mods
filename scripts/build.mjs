import {
	mkdirSync,
	mkdtempSync,
	readdirSync,
	readFileSync,
	renameSync,
	rmSync,
	writeFileSync,
} from 'node:fs';
import { basename, join, resolve } from 'node:path';
import { zipSync } from 'fflate';
import {
	csprojOf,
	dotnetBuild,
	filesIn,
	manifestOf,
	modFolderName,
	modsFrom,
	packsOf,
} from './lib.mjs';

// Usage: node scripts/build.mjs [mod...]
const zipPacks = (mod, zip) => {
	const packs = packsOf(mod);
	const root = packs.length > 1 ? `${modFolderName(mod)}/` : '';
	const entries = packs.flatMap((pack) =>
		filesIn(pack)
			// SMAPI writes config.json while testing
			.filter(
				(file) => file !== 'config.json' && !file.split('/').some((part) => part.startsWith('.')),
			)
			.map((file) => [`${root}${basename(pack)}/${file}`, readFileSync(`${pack}/${file}`)]),
	);
	writeFileSync(zip, zipSync(Object.fromEntries(entries), { level: 9 }));
	return entries.length;
};

// ModBuildConfig zips a C# mod and its content packs as "<ModFolderName> <Version>.zip"
const zipCodeMod = (mod, zip) => {
	const out = mkdtempSync(join('dist', '.build-'));
	try {
		dotnetBuild(
			mod,
			'-c',
			'Release',
			'-p:EnableModDeploy=false',
			'-p:EnableModZip=true',
			'-p:BundleContentPacks=true',
			`-p:ModZipPath=${resolve(out)}`,
		);
		renameSync(join(out, readdirSync(out)[0]), zip);
	} finally {
		rmSync(out, { recursive: true, force: true });
	}
};

mkdirSync('dist', { recursive: true });
for (const mod of modsFrom(process.argv.slice(2))) {
	const zip = `dist/${mod}-${manifestOf(mod).Version}.zip`;
	if (csprojOf(mod)) {
		zipCodeMod(mod, zip);
		console.log(zip);
	} else {
		console.log(`${zip}: ${zipPacks(mod, zip)} files`);
	}
}
