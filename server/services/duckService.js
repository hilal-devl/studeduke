/**
 * DuckService — manages XP, leveling, and evolution logic.
 */

const XP_PER_MINUTE = 2;
const HAPPINESS_PER_SESSION = 10;
const HAPPINESS_DECAY_PER_DAY = 5;

// ── Level thresholds (study hours) ───────────────────
const LEVEL_THRESHOLDS = [
  { maxHours: 5,   stage: 'baby',      level: 1 },
  { maxHours: 15,  stage: 'young',     level: 2 },
  { maxHours: 30,  stage: 'teen',      level: 3 },
  { maxHours: 60,  stage: 'adult',     level: 4 },
  { maxHours: Infinity, stage: 'legendary', level: 5 },
];

/**
 * Calculate XP earned for a session.
 * Hard subjects give bonus XP.
 */
const calculateXP = (durationMinutes, difficulty = 'medium') => {
  const multipliers = { easy: 1.0, medium: 1.5, hard: 2.0 };
  const mult = multipliers[difficulty] ?? 1.0;
  return Math.floor(durationMinutes * XP_PER_MINUTE * mult);
};

/**
 * Resolve duck stage and level from total study hours.
 */
const getDuckStage = (totalStudyHours) => {
  for (const threshold of LEVEL_THRESHOLDS) {
    if (totalStudyHours < threshold.maxHours) {
      return { stage: threshold.stage, level: threshold.level };
    }
  }
  return { stage: 'legendary', level: 5 };
};

/**
 * Update duck stats after completing a study session.
 * @param {object} duck       - Mongoose duck subdoc
 * @param {number} minutes    - session duration
 * @param {string} difficulty - subject difficulty
 * @returns {object} updated duck fields + didLevelUp flag
 */
const applySessionToDuck = (duck, minutes, difficulty = 'medium') => {
  const xpEarned = calculateXP(minutes, difficulty);
  const hoursEarned = minutes / 60;

  duck.xp += xpEarned;
  duck.totalStudyHours += hoursEarned;
  duck.happiness = Math.min(100, duck.happiness + HAPPINESS_PER_SESSION);
  duck.lastFed = new Date();

  const oldLevel = duck.level;
  const { stage, level } = getDuckStage(duck.totalStudyHours);
  duck.stage = stage;
  duck.level = level;

  const didLevelUp = level > oldLevel;
  return { xpEarned, didLevelUp, newLevel: level, newStage: stage };
};

/**
 * Daily decay — call once per day per user.
 */
const applyDailyDecay = (duck) => {
  duck.happiness = Math.max(0, duck.happiness - HAPPINESS_DECAY_PER_DAY);
  duck.energy = Math.min(100, duck.energy + 20); // rest restores energy
};

module.exports = { calculateXP, getDuckStage, applySessionToDuck, applyDailyDecay };
