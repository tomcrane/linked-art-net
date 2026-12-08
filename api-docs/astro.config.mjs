// @ts-check
import { defineConfig } from 'astro/config';
import starlight from '@astrojs/starlight';

// The documentation of the alignment back end's API. Where it is published is not decided yet: `site` and `base`
// below assume this repository's GitHub Pages and are the two lines to change.
export default defineConfig({
	site: 'https://tomcrane.github.io',
	base: '/linked-art-net',
	integrations: [
		starlight({
			title: 'Linked Art alignment API',
			social: [{ icon: 'github', label: 'GitHub', href: 'https://github.com/tomcrane/linked-art-net' }],
			sidebar: [
				{ label: 'Concepts', autogenerate: { directory: 'concepts' } },
				{ label: 'Guides', autogenerate: { directory: 'guides' } },
				{ label: 'Reference', autogenerate: { directory: 'reference' } },
			],
		}),
	],
});
