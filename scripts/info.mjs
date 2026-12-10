import { allMods, fail, manifestOf } from './lib.mjs';

// Usage: node scripts/info.mjs <mod> <field>
// Prints a field of the manifest a mod's name and version come from, for the release workflow
const [mod, field] = process.argv.slice(2);
if (!allMods.includes(mod)) fail(`No mod named ${mod}`);
console.log(manifestOf(mod)[field] ?? '');
