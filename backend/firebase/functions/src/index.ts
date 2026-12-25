import { initializeApp } from "firebase-admin/app";
import { FieldValue, getFirestore } from "firebase-admin/firestore";
import { onDocumentCreated } from "firebase-functions/v2/firestore";
import { HttpsError, onCall } from "firebase-functions/v2/https";
import { calculateEloDelta, selectQueueOpponent } from "./matchmakingMath";

initializeApp();
const db = getFirestore();

export { calculateEloDelta, selectQueueOpponent };

/**
 * Triggered whenever a player joins `matchmaking_queue/{uid}`.
 * Atomically pairs two waiting players in the same mode within an MMR range,
 * creates a `matches/{matchId}` record, and designates the earlier player as Relay host.
 */
export const onQueueEntryCreated = onDocumentCreated("matchmaking_queue/{uid}", async (event) => {
  const snap = event.data;
  if (!snap) return;

  const entry = snap.data();
  const uid = event.params.uid;
  if (entry.status !== "waiting") return;

  const mode = String(entry.mode ?? "1v1_ai");
  const myMmr = Number(entry.ratingMMR ?? 1000);

  // Query waiting candidates in the same mode (ordered oldest-first)
  const candidatesSnap = await db
    .collection("matchmaking_queue")
    .where("status", "==", "waiting")
    .where("mode", "==", mode)
    .orderBy("createdAt", "asc")
    .limit(25)
    .get();

  const picked = selectQueueOpponent(
    uid,
    myMmr,
    candidatesSnap.docs.map((doc) => ({
      uid: doc.id,
      ratingMMR: Number(doc.data().ratingMMR ?? 1000),
    }))
  );
  if (!picked) return;

  const oppUid = picked.uid;
  const myRef = db.collection("matchmaking_queue").doc(uid);
  const oppRef = db.collection("matchmaking_queue").doc(oppUid);
  const matchRef = db.collection("matches").doc();

  await db.runTransaction(async (tx) => {
    const [freshMe, freshOpp] = await Promise.all([tx.get(myRef), tx.get(oppRef)]);
    if (!freshMe.exists || !freshOpp.exists) return;
    if (freshMe.data()?.status !== "waiting" || freshOpp.data()?.status !== "waiting") return;

    const hostUid = oppUid; // Waiting player hosts the Unity Relay room
    const clientUid = uid;

    tx.set(matchRef, {
      matchId: matchRef.id,
      mode,
      status: "in_progress",
      hostUid,
      clientUid,
      playerUids: [hostUid, clientUid],
      homeMmrBefore: Number(freshOpp.data()?.ratingMMR ?? 1000),
      awayMmrBefore: Number(freshMe.data()?.ratingMMR ?? 1000),
      createdAt: FieldValue.serverTimestamp(),
    });

    tx.update(oppRef, {
      status: "matched",
      matchId: matchRef.id,
      opponentUid: clientUid,
      isHost: true,
    });

    tx.update(myRef, {
      status: "matched",
      matchId: matchRef.id,
      opponentUid: hostUid,
      isHost: false,
    });
  });
});

interface ReportResultPayload {
  matchId: string;
  winnerUid: string;
  homeScore: number;
  awayScore: number;
}

/**
 * Server-authoritative match result & Elo MMR updater.
 * Only a verified participant in `matches/{matchId}` can finalize an in-progress match,
 * preventing clients from directly inflating `ratingMMR`, `wins`, or `losses`.
 */
export const reportMatchResult = onCall(async (request) => {
  if (!request.auth) {
    throw new HttpsError("unauthenticated", "Sign in required to report match results.");
  }

  const data = request.data as Partial<ReportResultPayload>;
  const matchId = typeof data.matchId === "string" ? data.matchId.trim() : "";
  const winnerUid = typeof data.winnerUid === "string" ? data.winnerUid.trim() : "";
  const homeScore = Number(data.homeScore ?? 0);
  const awayScore = Number(data.awayScore ?? 0);

  if (!matchId || !winnerUid) {
    throw new HttpsError("invalid-argument", "matchId and winnerUid are required.");
  }
  if (!Number.isInteger(homeScore) || !Number.isInteger(awayScore) || homeScore < 0 || awayScore < 0) {
    throw new HttpsError("invalid-argument", "Scores must be non-negative integers.");
  }

  const callerUid = request.auth.uid;
  const matchRef = db.collection("matches").doc(matchId);

  return db.runTransaction(async (tx) => {
    const matchSnap = await tx.get(matchRef);
    if (!matchSnap.exists) {
      throw new HttpsError("not-found", "Match not found.");
    }

    const match = matchSnap.data()!;
    const playerUids: string[] = Array.isArray(match.playerUids) ? match.playerUids : [];
    if (!playerUids.includes(callerUid)) {
      throw new HttpsError("permission-denied", "Caller is not a participant in this match.");
    }
    if (match.status === "completed") {
      throw new HttpsError("failed-precondition", "Match result has already been recorded.");
    }
    if (!playerUids.includes(winnerUid) || playerUids.length !== 2) {
      throw new HttpsError("invalid-argument", "winnerUid must be one of the two match players.");
    }

    const loserUid = playerUids.find((id) => id !== winnerUid)!;
    const winnerRef = db.collection("players").doc(winnerUid);
    const loserRef = db.collection("players").doc(loserUid);
    const [winnerSnap, loserSnap] = await Promise.all([tx.get(winnerRef), tx.get(loserRef)]);

    const winnerMmr = Number(winnerSnap.data()?.ratingMMR ?? 1000);
    const loserMmr = Number(loserSnap.data()?.ratingMMR ?? 1000);
    const delta = calculateEloDelta(winnerMmr, loserMmr);

    tx.update(winnerRef, {
      ratingMMR: winnerMmr + delta,
      wins: FieldValue.increment(1),
      updatedAt: FieldValue.serverTimestamp(),
    });

    tx.update(loserRef, {
      ratingMMR: Math.max(0, loserMmr - delta),
      losses: FieldValue.increment(1),
      updatedAt: FieldValue.serverTimestamp(),
    });

    tx.update(matchRef, {
      status: "completed",
      winnerUid,
      homeScore,
      awayScore,
      mmrDelta: delta,
      completedAt: FieldValue.serverTimestamp(),
    });

    return { matchId, winnerUid, loserUid, mmrDelta: delta };
  });
});

/**
 * Allows the designated host of an active match to publish the Unity Relay joinCode
 * onto `matches/{matchId}` so the matched opponent can read it via real-time listener
 * without ever exposing other users' `matchmaking_queue` documents.
 */
export const publishRelayJoinCode = onCall(async (request) => {
  if (!request.auth) {
    throw new HttpsError("unauthenticated", "Sign in required.");
  }

  const data = request.data as { matchId?: string; joinCode?: string };
  const matchId = typeof data.matchId === "string" ? data.matchId.trim() : "";
  const joinCode = typeof data.joinCode === "string" ? data.joinCode.trim().toUpperCase() : "";

  if (!matchId || !joinCode || joinCode.length > 16) {
    throw new HttpsError("invalid-argument", "Valid matchId and joinCode (1..16 chars) are required.");
  }

  const matchRef = db.collection("matches").doc(matchId);
  const snap = await matchRef.get();
  if (!snap.exists) {
    throw new HttpsError("not-found", "Match not found.");
  }

  const match = snap.data()!;
  if (match.hostUid !== request.auth.uid) {
    throw new HttpsError("permission-denied", "Only the designated host can publish the join code.");
  }
  if (match.status !== "in_progress") {
    throw new HttpsError("failed-precondition", "Match is no longer in progress.");
  }

  await matchRef.update({
    joinCode,
    updatedAt: FieldValue.serverTimestamp(),
  });

  return { matchId, joinCode };
});

