#!/usr/bin/env node
// Removes from klyroo-stack.css every utility rule that klyroo.css already holds.
//
// Both sheets are compiled by Tailwind into `@layer utilities`, and an app loads klyroo.css first and klyroo-stack.css after it. A rule that both hold
// is declared twice in one layer, so the later copy wins over a rule of klyroo.css that sits between them: `.px-2.5` of the stack sheet came after the
// `.ps-9` of klyroo.css and took the start padding of the search field back, so the icon covered the placeholder. What the stack sheet has to carry is
// only what klyroo.css lacks.
//
//   node build/dedupe-stack-css.mjs [--check] [sheet]
//
// Reads ../klyroo-ui/src/Klyroo.UI/wwwroot/klyroo.css and src/Klyroo.Stack/wwwroot/klyroo-stack.css (siblings of this repository, like the projects).
// Rewrites the stack sheet, or with --check only exits 1 when it would change (what CI and the tests use). Give the path of another sheet that is
// loaded after klyroo.css to do the same to it: klyroo-agent/build/build-css.sh does, for klyroo-agent-chat.css.
import { readFileSync, writeFileSync } from 'node:fs';
import { basename, dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const uiPath = resolve(root, '../klyroo-ui/src/Klyroo.UI/wwwroot/klyroo.css');
const stackPath = resolve(root, 'src/Klyroo.Stack/wwwroot/klyroo-stack.css');

/** Splits CSS into its top-level statements: `a{...}` blocks and `@x ...;` statements, comments kept with the next one. */
export function statements(css) {
  const out = [];
  let depth = 0;
  let start = 0;
  let quote = null;
  for (let i = 0; i < css.length; i++) {
    const c = css[i];
    if (quote) {
      if (c === '\\') i++;
      else if (c === quote) quote = null;
      continue;
    }
    if (c === '"' || c === "'") quote = c;
    else if (c === '/' && css[i + 1] === '*') i = css.indexOf('*/', i + 2) + 1;
    else if (c === '{') depth++;
    else if (c === '}') {
      depth--;
      if (depth === 0) {
        out.push(css.slice(start, i + 1));
        start = i + 1;
      }
    } else if (c === ';' && depth === 0) {
      out.push(css.slice(start, i + 1));
      start = i + 1;
    }
  }
  if (css.slice(start).trim()) out.push(css.slice(start));
  return out;
}

const head = block => block.slice(0, block.indexOf('{')).trim();
const body = block => block.slice(block.indexOf('{') + 1, block.lastIndexOf('}'));

const isGroup = h => h.startsWith('@media') || h.startsWith('@supports') || h.startsWith('@container');

/** The selectors of a rule: `.a,.b:is(.c,.d)` is `.a` and `.b:is(.c,.d)`. A comma in brackets or after a backslash belongs to its selector. */
export function selectors(list) {
  const out = [];
  let depth = 0;
  let start = 0;
  for (let i = 0; i < list.length; i++) {
    const c = list[i];
    if (c === '\\') i++;
    else if (c === '(' || c === '[') depth++;
    else if (c === ')' || c === ']') depth--;
    else if (c === ',' && depth === 0) {
      out.push(list.slice(start, i).trim());
      start = i + 1;
    }
  }
  out.push(list.slice(start).trim());
  return out;
}

/**
 * The rules of every `@layer utilities` block, one per selector: the at-rules around it, the selector and the declarations. Tailwind merges the selectors that
 * share their declarations, and not the same ones in each sheet: `.bg-x,.bg-x\/10{...}` here is `.bg-x\/10{...}` there. Compared as a whole they differ, and the
 * opaque fallback of the translucent color stayed in the stack sheet without the `@supports` rule that follows it: every soft badge was drawn opaque.
 */
export function utilityRules(css) {
  const rules = [];
  const walk = (list, context) => {
    for (const block of list) {
      const h = head(block);
      if (isGroup(h)) walk(statements(body(block)), context + h + '|');
      else if (block.includes('{')) for (const selector of selectors(h)) rules.push({ key: `${context}${selector}{${body(block)}}`, block, context });
    }
  };
  for (const block of statements(css)) {
    if (head(block) === '@layer utilities') walk(statements(body(block)), '');
  }
  return rules;
}

/** The stack sheet without the utility rules that `ui` already holds. */
export function dedupe(stackCss, uiCss) {
  const known = new Set(utilityRules(uiCss).map(r => r.key));
  const prune = (list, context) => list
    .map(block => {
      const h = head(block);
      if (isGroup(h)) {
        const kept = prune(statements(body(block)), context + h + '|');
        return kept.length === 0 ? null : `${h}{${kept.join('')}}`;
      }
      if (!block.includes('{')) return block;
      const kept = selectors(h).filter(selector => !known.has(`${context}${selector}{${body(block)}}`));
      return kept.length === 0 ? null : `${kept.join(',')}{${body(block)}}`;
    })
    .filter(block => block !== null);

  return statements(stackCss)
    .map(block => (head(block) === '@layer utilities' ? `@layer utilities{${prune(statements(body(block)), '').join('')}}` : block))
    .join('');
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const sheetPath = resolve(process.argv.slice(2).find(argument => !argument.startsWith('--')) ?? stackPath);
  const name = basename(sheetPath);
  const stack = readFileSync(sheetPath, 'utf8');
  const result = dedupe(stack, readFileSync(uiPath, 'utf8'));
  if (process.argv.includes('--check')) {
    if (result !== stack) {
      console.error(`${name} repeats rules of klyroo.css: run its build script again.`);
      process.exit(1);
    }
    console.log(`${name} holds no rule of klyroo.css.`);
  } else {
    writeFileSync(sheetPath, result);
    console.log(`${name}: ${stack.length} -> ${result.length} bytes.`);
  }
}
