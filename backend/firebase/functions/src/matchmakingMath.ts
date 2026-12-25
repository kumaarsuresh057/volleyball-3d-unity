export const ELO_K_FACTOR = 32;
export const INITIAL_MMR_WINDOW = 250;
export const EXPANDED_MMR_WINDOW = 600;
export const MIN_ELO_DELTA = 8;

export interface QueueCandidate {
  uid: string;
  ratingMMR: number;
}

/**
 * Computes Elo MMR points gained by winner (and lost by loser, floored at 0 on write).
 */
export function calculateEloDelta(winnerMmr: number, loserMmr: number, k = ELO_K_FACTOR): number {
  const expectedWinner = 1 / (1 + Math.pow(10, (loserMmr - winnerMmr) / 400));
  return Math.max(MIN_ELO_DELTA, Math.round(k * (1 - expectedWinner)));
}

/**
 * Picks the earliest-queued valid opponent within INITIAL_MMR_WINDOW,
 * falling back to EXPANDED_MMR_WINDOW if nobody is close enough.
 */
export function selectQueueOpponent(
  callerUid: string,
  callerMmr: number,
  candidates: QueueCandidate[],
  initialWindow = INITIAL_MMR_WINDOW,
  expandedWindow = EXPANDED_MMR_WINDOW
): QueueCandidate | null {
  const pickWithin = (windowSize: number) =>
    candidates.find((c) => c.uid !== callerUid && Math.abs(c.ratingMMR - callerMmr) <= windowSize) ?? null;

  return pickWithin(initialWindow) ?? pickWithin(expandedWindow);
}
