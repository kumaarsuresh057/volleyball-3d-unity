// Run locally with:
//   cd backend/firebase && npm i -D @firebase/rules-unit-testing firebase
//   npx firebase emulators:exec --only firestore "node tests/firestore.rules.test.mjs"
import { readFileSync } from "node:fs";
import test from "node:test";
import assert from "node:assert/strict";
import {
  assertFails,
  assertSucceeds,
  initializeTestEnvironment,
} from "@firebase/rules-unit-testing";
import {
  doc,
  getDoc,
  setDoc,
  updateDoc,
  deleteDoc,
  serverTimestamp,
} from "firebase/firestore";

const RULES = readFileSync(new URL("../firestore.rules", import.meta.url), "utf8");

test("Firestore Security Rules anti-cheat verification", async (t) => {
  const testEnv = await initializeTestEnvironment({
    projectId: "volleyball-3d-rules-test",
    firestore: { rules: RULES },
  });

  t.after(() => testEnv.cleanup());

  const alice = testEnv.authenticatedContext("alice").firestore();
  const bob = testEnv.authenticatedContext("bob").firestore();
  const anon = testEnv.unauthenticatedContext().firestore();

  await t.test("players/{uid}: owner can create initial profile at MMR 1000 only", async () => {
    await assertSucceeds(
      setDoc(doc(alice, "players/alice"), {
        displayName: "Alice",
        ratingMMR: 1000,
        wins: 0,
        losses: 0,
        equippedJersey: "default_blue",
        updatedAt: serverTimestamp(),
      })
    );

    await assertFails(
      setDoc(doc(bob, "players/bob"), {
        displayName: "Bob",
        ratingMMR: 2500, // spoofed MMR rejected
        wins: 0,
        losses: 0,
        equippedJersey: "default_blue",
        updatedAt: serverTimestamp(),
      })
    );
  });

  await t.test("players/{uid}: owner can edit cosmetics but cannot tamper MMR/wins/losses", async () => {
    await assertSucceeds(
      updateDoc(doc(alice, "players/alice"), {
        displayName: "AceAlice",
        equippedJersey: "gold_libero",
        updatedAt: serverTimestamp(),
      })
    );

    await assertFails(
      updateDoc(doc(alice, "players/alice"), {
        ratingMMR: 9999,
        updatedAt: serverTimestamp(),
      })
    );

    await assertFails(deleteDoc(doc(alice, "players/alice")));
  });

  await t.test("players/{uid}: signed-in users can read leaderboard, unauthenticated denied", async () => {
    await assertSucceeds(getDoc(doc(bob, "players/alice")));
    await assertFails(getDoc(doc(anon, "players/alice")));
  });

  await t.test("matchmaking_queue/{uid}: blocks MMR spoofing and pre-populated match fields", async () => {
    await assertSucceeds(
      setDoc(doc(alice, "matchmaking_queue/alice"), {
        uid: "alice",
        displayName: "AceAlice",
        ratingMMR: 1000,
        mode: "1v1_ai",
        status: "waiting",
        createdAt: serverTimestamp(),
      })
    );

    // Bob cannot read Alice's queue doc
    await assertFails(getDoc(doc(bob, "matchmaking_queue/alice")));

    // Alice can cancel her own queue doc
    await assertSucceeds(deleteDoc(doc(alice, "matchmaking_queue/alice")));

    // Cannot spoof ratingMMR != players/{uid}.ratingMMR
    await assertFails(
      setDoc(doc(alice, "matchmaking_queue/alice"), {
        uid: "alice",
        displayName: "AceAlice",
        ratingMMR: 500,
        mode: "1v1_ai",
        status: "waiting",
        createdAt: serverTimestamp(),
      })
    );
  });

  await t.test("matches/{matchId}: participant-only read and no client writes", async () => {
    await testEnv.withSecurityRulesDisabled(async (ctx) => {
      await setDoc(doc(ctx.firestore(), "matches/m1"), {
        matchId: "m1",
        playerUids: ["alice", "charlie"],
        status: "in_progress",
      });
    });

    await assertSucceeds(getDoc(doc(alice, "matches/m1")));
    await assertFails(getDoc(doc(bob, "matches/m1")));
    await assertFails(updateDoc(doc(alice, "matches/m1"), { status: "completed" }));
    assert.ok(true);
  });
});
