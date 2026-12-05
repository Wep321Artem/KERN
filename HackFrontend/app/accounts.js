import "server-only";
import { io } from "next/cache";
import { DatabaseSync } from "node:sqlite";
import { mkdirSync } from "node:fs";
import { sessionDigest } from "./session-token";

let db;
function database() {
  if (!db) {
    mkdirSync(".data", { recursive: true });
    db = new DatabaseSync(".data/accounts.sqlite");
    db.exec("CREATE TABLE IF NOT EXISTS accounts (email TEXT PRIMARY KEY, password_hash TEXT NOT NULL, session_hash TEXT UNIQUE NOT NULL, expires INTEGER NOT NULL)");
  }
  return db;
}

export function createAccount(email, passwordHash, token, expires) {
  return database().prepare("INSERT INTO accounts VALUES (?, ?, ?, ?) ON CONFLICT(email) DO NOTHING")
    .run(email, passwordHash, sessionDigest(token), expires).changes === 1;
}

export async function sessionEmail(token) {
  await io();
  return database().prepare("SELECT email FROM accounts WHERE session_hash = ? AND expires > ?")
    .get(sessionDigest(token), Date.now())?.email;
}

export function passwordHash(email) {
  return database().prepare("SELECT password_hash FROM accounts WHERE email = ?").get(email)?.password_hash;
}

export function replaceSession(email, token, expires) {
  database().prepare("UPDATE accounts SET session_hash = ?, expires = ? WHERE email = ?")
    .run(sessionDigest(token), expires, email);
}

export function revokeSession(token) {
  database().prepare("UPDATE accounts SET expires = 0 WHERE session_hash = ?").run(sessionDigest(token));
}
