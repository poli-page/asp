import { defineConfig } from 'astro/config';
import { fileURLToPath } from 'node:url';
import mdx from '@astrojs/mdx';
import starlight from '@astrojs/starlight';
import { unified } from '@astrojs/markdown-remark';

import { withTheme } from './src/preset/theme/with-theme.js';
import { rehypeInlineCodeBreaks } from './src/preset/theme/inline-code-breaks.js';
import {
  polipagePreset,
  enforcePageShape,
  canonicalSlugs,
} from './src/preset/index.js';
import { PROFILES } from './src/preset/profiles.js';

// The preset lives at docs/src/preset/. It's vendored from the
// sdk-docs-preset reference repo; see docs/src/preset/README.md.
// The `@preset` alias is what every MDX file uses to import shared
// components (e.g. `@preset/components/ApiKeyCallout.astro`) and the
// shared CSS path (`@preset/styles/poli-page.css`).
const presetRoot = fileURLToPath(new URL('./src/preset', import.meta.url));

// The concept, getting started and production pages show C# from the example app,
// where the build compiles it: `@example-app/Snippets/<File>.cs?raw`, cut to a
// `#region` by src/region.js.
const exampleAppRoot = fileURLToPath(new URL('../example-app', import.meta.url));

// This site has no home page (`/` redirects to the Install page, see
// `redirects` below), but the vendored preset's integration profile lists
// `index.mdx` as a required page. The preset is never edited here, so the
// requirement is dropped from the profile in memory instead.
PROFILES.integration.requiredPages = PROFILES.integration.requiredPages.filter(
  (page) => page !== 'index.mdx',
);

// The page-set lint, with the integration profile. It goes in both places:
// `markdown.processor` lints `.md` pages, `mdx()` lints `.mdx` pages.
// The theme's inline-code break plugin goes on the processor only: `mdx()`
// inherits its rehype plugins, Starlight's and Expressive Code's included, and
// a `rehypePlugins` on `mdx()` would replace that whole list.
const lint = [enforcePageShape, [canonicalSlugs, { profile: 'integration' }]];

// Run `astro build` from this folder (`npm run build` in docs/): the preset
// and the lint read the pages from the working directory.
export default defineConfig({
  site: 'https://poli-page.github.io',
  base: '/asp',
  // The site has no home page: `/` opens the Install page.
  redirects: { '/': '/asp/getting-started/install/' },
  vite: {
    resolve: {
      alias: { '@preset': presetRoot, '@example-app': exampleAppRoot },
    },
  },
  markdown: {
    processor: unified({ remarkPlugins: lint, rehypePlugins: [rehypeInlineCodeBreaks] }),
  },
  integrations: [
    starlight(
      withTheme(
        polipagePreset({
          profile: 'integration',
          framework: 'ASP.NET Core',
          repo: 'poli-page/asp',
        }),
      ),
    ),
    // After starlight(), so Starlight uses this mdx() instead of its own.
    mdx({ optimize: true, gfm: true, remarkPlugins: lint }),
  ],
});
