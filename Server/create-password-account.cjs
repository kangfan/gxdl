const { mkdirSync } = require('node:fs');
const { dirname, resolve } = require('node:path');
const { Accounts } = require('./accounts.cjs');

async function main() {
  const username = process.argv[2];
  if (!username || process.stdin.isTTY) throw new Error('Pass the username as an argument and supply the password through stdin.');
  process.stdin.setEncoding('utf8');
  let password = '';
  for await (const chunk of process.stdin) {
    password += chunk;
    if (password.length > 130) throw new Error('Password input is too long.');
  }
  const databasePath = resolve(process.env.DATABASE_PATH || './data/accounts.db');
  mkdirSync(dirname(databasePath), { recursive: true, mode: 0o700 });
  const accounts = new Accounts({ databasePath, secret: process.env.AUTH_SECRET, sendSms: async () => {} });
  try {
    await accounts.createPasswordAccount(username, password.replace(/\r?\n$/, ''));
    process.stdout.write('Password account created.\n');
  } finally {
    accounts.close();
  }
}

main().catch(error => {
  console.error(error.message);
  process.exitCode = 1;
});
