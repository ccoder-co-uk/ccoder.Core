const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const source = fs.readFileSync(
  path.join(__dirname, '../assets/bootstrap/lib/Core/util.js'), 'utf8');

test('error notifications request resources in the selected culture', async () => {
  const calls = [];
  const context = {
    $: () => {},
    session: { culture: 'fr-FR' },
    api: { getResource: async (...args) => {
      calls.push(args);
      return { Description: 'Texte français' };
    } },
    console: { log() {}, error() {} },
  };
  vm.createContext(context);
  vm.runInContext(source + '\nglobalThis.testError = error;', context);

  await context.testError('Access Denied!');
  await context.testError('Another server error');
  await context.testError({ message: 'Access Denied!' });
  await context.testError({ message: 'Another server error' });

  assert.deepEqual(calls.map(call => Array.from(call)), [
    ['Core', 'AccessDenied', 'fr-FR'],
    ['Core', 'ServerRejectedAttemptedAction', 'fr-FR'],
    ['Core', 'AccessDenied', 'fr-FR'],
    ['Core', 'ServerRejectedAttemptedAction', 'fr-FR'],
  ]);
});
