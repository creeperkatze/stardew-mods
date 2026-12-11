import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import html from '@bbob/html';
import presetHTML5 from '@bbob/preset-html5';
import TurndownService from 'turndown';
import { fail, modsFrom } from './lib.mjs';

// Usage: node scripts/description.mjs [mod...]
// Writes <mod>/media/description.md and description.html from description.bbcode, e.g. for CurseForge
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

// HTML for CurseForge's editor, which only keeps some tags, styles and classes
const SIZES = { 1: 10, 2: 13, 3: 16, 4: 18, 5: 24, 6: 32, 7: 40 };
const htmlPreset = presetHTML5.extend((tags) => ({
	...tags,
	b: (node) => ({ tag: 'strong', content: node.content }),
	i: (node) => ({ tag: 'em', content: node.content }),
	size: (node) => ({
		tag: 'span',
		attrs: { style: `font-size: ${SIZES[Object.keys(node.attrs)[0]] ?? 16}px;` },
		content: node.content,
	}),
	center: (node) => ({
		tag: 'div',
		attrs: { style: 'text-align: center;' },
		content: node.content,
	}),
	spoiler: (node) => ({ tag: 'div', attrs: { class: 'spoiler' }, content: node.content }),
}));

// Nexus shows every line break, so each one becomes a <br>, except one right next to a block
const toHtml = (bbcode) =>
	`<!-- Generated from description.bbcode by pnpm description. Don't edit it by hand. -->\n${html(
		bbcode.replaceAll('\r\n', '\n').trim(),
		htmlPreset(),
	)
		.replace(/\n?(<\/?div[^>]*>)\n?/g, '$1')
		.replaceAll('\n', '<br>\n')
		.replace(/(<\/?div[^>]*>)/g, '\n$1\n')
		.replace(/\n{2,}/g, '\n')
		.trim()}\n`;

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
	writeFileSync(`${mod}/media/description.html`, toHtml(bbcode));
	console.log(`${mod}/media/description.md`);
	console.log(`${mod}/media/description.html`);
}
