// Runs one part of the browser tests (tests/Klyroo.Stack.E2E, already built) and runs a failed test a second time.
//   node build/run-browser-tests.mjs [--shard 2/4] [--threads 4] [--list] [--class Klyroo.Stack.E2E.InputTests]
// A test that fails twice fails the run. One that passes the second time does not, but it is reported as unstable (a warning on the run and a table in
// its summary) with its first failure: the cause still has to be found, it is a race in the test or a rare defect of a component.
// More than MAX_RETRIED failures are not run again: that many are no accident.
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { appendFileSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const MAX_RETRIED = 10;
// Classes that start something of their own (a generated app to build, another docs host): kept on one shard each, or every shard would start it.
const WHOLE = ['SaasAppTests', 'AdminAppTests', 'PathBaseTests', 'TemplatesPathBaseTests'];

const option = (name, fallback) => {
  const index = process.argv.indexOf(`--${name}`);
  return index < 0 ? fallback : process.argv[index + 1];
};
const [shard, shards] = option('shard', '1/1').split('/').map(Number);
if (!(Number.isInteger(shard) && Number.isInteger(shards) && shard >= 1 && shard <= shards)) throw new Error('--shard takes a part and a count, like 2/4');
const threads = option('threads', '6');
const onlyClass = option('class', null);

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const program = join(root, 'tests', 'Klyroo.Stack.E2E', 'bin', 'Release', 'net11.0', 'Klyroo.Stack.E2E');
const work = mkdtempSync(join(tmpdir(), 'klyroo-browser-tests-'));
process.on('exit', () => rmSync(work, { recursive: true, force: true }));

/** Every test, one entry per row of a theory. */
function listTests() {
  const { stdout, stderr, status, error } = spawnSync(program, ['-list', 'full/json', '-preEnumerateTheories', '-noColor'], { encoding: 'utf8', maxBuffer: 1 << 28 });
  if (error || status !== 0) throw new Error(`The tests could not be listed: ${error ?? stderr}`);
  const tests = JSON.parse(stdout.slice(stdout.indexOf('[{'), stdout.lastIndexOf('}]') + 2)).filter((test) => !test.Explicit);
  if (new Set(tests.map((test) => test.DisplayName)).size !== tests.length) throw new Error('Two tests have the same display name: their results could not be told apart.');
  return tests;
}

/** The same split on every machine: the order comes from a hash of the names, so the slow families and the render modes are spread evenly. */
function split(tests) {
  const parts = Array.from({ length: shards }, () => []);
  const smallest = () => parts.reduce((a, b) => (b.length < a.length ? b : a));
  const isWhole = (test) => WHOLE.includes(test.Class.split('.').at(-1));
  for (const name of WHOLE) smallest().push(...tests.filter((test) => test.Class.split('.').at(-1) === name));
  const key = (test) => createHash('sha256').update(test.DisplayName).digest('hex');
  const rest = tests.filter((test) => !isWhole(test)).map((test) => [key(test), test]).sort(([a], [b]) => (a < b ? -1 : 1));
  for (const [, test] of rest) smallest().push(test);
  return parts;
}

/** Runs the tests and returns the ones that did not pass, with why. Throws when the run says nothing about some of them. */
function run(tests, attempt, threadCount) {
  const results = join(work, `attempt-${attempt}.json`);
  const { status, signal, error } = spawnSync(program,
    ['-preEnumerateTheories', '-noColor', '-maxThreads', String(threadCount), '-result-ctrf', results, ...tests.flatMap((test) => ['-id', test.ID])],
    { stdio: 'inherit' });
  if (error) throw error;
  let report;
  try {
    report = JSON.parse(readFileSync(results, 'utf8')).results;
  } catch {
    throw new Error(`The test program wrote no results (exit code ${status}, signal ${signal}).`);
  }
  const seen = new Map(report.tests.map((result) => [result.name, result]));
  const missing = tests.filter((test) => !seen.has(test.DisplayName));
  if (missing.length > 0) throw new Error(`${missing.length} tests have no result, the first is ${missing[0].DisplayName}.`);
  const failed = tests.filter((test) => !['passed', 'skipped', 'pending'].includes(seen.get(test.DisplayName).status))
    .map((test) => ({ ...test, message: seen.get(test.DisplayName).message ?? '' }));
  // A failure outside the tests (a fixture that cannot be disposed, for example) is in the exit code only.
  if (failed.length === 0 && status !== 0) throw new Error(`Every test passed but the test program ended with exit code ${status}.`);
  return failed;
}

const summary = (text) => process.env.GITHUB_STEP_SUMMARY && appendFileSync(process.env.GITHUB_STEP_SUMMARY, text + '\n');
const short = (test) => test.DisplayName.replace('Klyroo.Stack.E2E.', '');
const firstLines = (message) => message.split('\n').slice(0, 3).join(' ').trim();
// The characters a workflow command and a Markdown table give a meaning to.
const command = (text) => text.replaceAll('%', '%25').replaceAll('\r', '%0D').replaceAll('\n', '%0A');
const cell = (text) => text.replaceAll('|', '\\|').replaceAll('<', '&lt;').replaceAll('\r', ' ').replaceAll('\n', ' ');

function report(title, kind, tests) {
  if (tests.length === 0) return;
  console.log(`\n${title}:`);
  for (const test of tests) {
    console.log(`  ${short(test)}\n    ${firstLines(test.message)}`);
    if (process.env.GITHUB_ACTIONS) console.log(`::${kind} title=${title}::${command(`${short(test)}: ${firstLines(test.message)}`)}`);
  }
  summary(`### ${title}\n\n| Test | First failure |\n|---|---|\n${tests.map((test) => `| ${cell(short(test))} | ${cell(firstLines(test.message))} |`).join('\n')}\n`);
}

const all = listTests().filter((test) => !onlyClass || test.Class === onlyClass);
const mine = split(all)[shard - 1];
console.log(`Part ${shard} of ${shards}: ${mine.length} of ${all.length} tests, ${threads} at a time.`);
if (mine.length === 0) throw new Error('No test to run.');
if (process.argv.includes('--list')) {
  for (const test of mine) console.log(test.DisplayName);
  process.exit(0);
}

const failed = run(mine, 1, threads);
let broken = failed;
if (failed.length > 0 && failed.length <= MAX_RETRIED) {
  console.log(`\n${failed.length} failed, run a second time:`);
  const again = new Set(run(failed, 2, 2).map((test) => test.ID));
  broken = failed.filter((test) => again.has(test.ID));
}
report('Unstable browser test (failed, then passed)', 'warning', failed.filter((test) => !broken.includes(test)));
report(failed.length > MAX_RETRIED ? 'Failed browser test' : 'Failed browser test (twice)', 'error', broken);
console.log(`\n${mine.length} tests, ${broken.length} failed, ${failed.length - broken.length} unstable.`);
process.exit(broken.length > 0 ? 1 : 0);
