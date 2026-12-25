const test = require("node:test");
const assert = require("node:assert/strict");
const {
  calculateEloDelta,
  selectQueueOpponent,
  MIN_ELO_DELTA,
} = require("../lib/matchmakingMath");

test("calculateEloDelta returns 16 for equal MMR ratings", () => {
  assert.equal(calculateEloDelta(1000, 1000), 16);
  assert.equal(calculateEloDelta(1500, 1500), 16);
});

test("calculateEloDelta awards larger gain for an upset win", () => {
  const upset = calculateEloDelta(900, 1300);
  const even = calculateEloDelta(1000, 1000);
  assert.ok(upset > even, `expected upset (${upset}) > even (${even})`);
  assert.equal(upset, 29);
});

test("calculateEloDelta enforces minimum delta floor for heavy favorites", () => {
  const delta = calculateEloDelta(1800, 800);
  assert.equal(delta, MIN_ELO_DELTA);
});

test("selectQueueOpponent prefers initial window match over earlier expanded-window match", () => {
  const candidates = [
    { uid: "far_early", ratingMMR: 1450 },
    { uid: "close_later", ratingMMR: 1120 },
  ];
  const picked = selectQueueOpponent("me", 1000, candidates);
  assert.equal(picked?.uid, "close_later");
});

test("selectQueueOpponent falls back to expanded window when no close opponent exists", () => {
  const candidates = [{ uid: "expanded", ratingMMR: 1500 }];
  const picked = selectQueueOpponent("me", 1000, candidates);
  assert.equal(picked?.uid, "expanded");
});

test("selectQueueOpponent skips caller self and rejects out-of-window opponents", () => {
  const candidates = [
    { uid: "me", ratingMMR: 1000 },
    { uid: "too_far", ratingMMR: 1900 },
  ];
  assert.equal(selectQueueOpponent("me", 1000, candidates), null);
});
