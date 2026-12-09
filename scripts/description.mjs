import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import html from '@bbob/html';
import presetHTML5 from '@bbob/preset-html5';
import TurndownService from 'turndown';
import { fail, modsFrom } from './lib.mjs';

// Usage: node scripts/description.mjs [mod...]
// Writes <mod>/media/description.md from description.bbcode, e.g. for CurseForge
const content = (node) => node.content;
const preset = presetHTML5.extend((tags) => ({
	...tags,
	b: (node) => ({ tag: 'strong', content: node.content }),
	i: (node) => ({ tag: 'em', content: node.content }),
	// Markdown has no colours, sizes, centering or spoilers
	color: content,
	size: content,
	center: content,
	spoiler: content,
}));

const turndown = new TurndownService({ headingStyle: 'atx', emDelimiter: '_' });

const toMarkdown = (bbcode) => {
	const paragraphs = html(bbcode.replaceAll('\r\n', '\n'), preset())
		.split(/\n{2,}/)
		.map((block) => block.trim())
		.filter(Boolean)
		.map((block) => `<p>${block.replaceAll('\n', '<br>')}</p>`);
	return `${turndown
		.turndown(paragraphs.join(''))
		// The description's coloured "+" and "1." lines are lists
		.replace(/^\*\*\+\*\* /gm, '- ')
		.replace(/^\*\*(\d+)\\?\.\*\* /gm, '$1. ')
		.replace(/ {2}$/gm, '')
		// One image per paragraph, like on Nexus
		.replace(/^(!\[.*\)\n)(?=!\[)/gm, '$1\n')}\n`;
};

const mods = modsFrom(process.argv.slice(2)).filter((mod) =>
	existsSync(`${mod}/media/description.bbcode`),
);
if (!mods.length) fail('No mod with media/description.bbcode');
for (const mod of mods) {
	const bbcode = readFileSync(`${mod}/media/description.bbcode`, 'utf8');
	writeFileSync(`${mod}/media/description.md`, toMarkdown(bbcode));
	console.log(`${mod}/media/description.md`);
}
