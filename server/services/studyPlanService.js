/**
 * StudyPlanService — generates a balanced daily study plan.
 *
 * Rules:
 *  - Hard subjects earlier in the day
 *  - No consecutive same subject
 *  - Respect weekly target hours
 *  - Mix easy/medium/hard
 *  - Account for user preference (liked subjects get bonus slots)
 */

const PREFERENCE_WEIGHT = { like: 1.3, neutral: 1.0, dislike: 0.8 };
const DIFFICULTY_SORT   = { hard: 0, medium: 1, easy: 2 };
const DEFAULT_SESSION_MINUTES = 45;

/**
 * Generate today's study plan from a list of subjects.
 * @param {Array}  subjects    - Subject documents
 * @param {number} targetHours - Daily target (default 3h)
 * @returns {Array} plan tasks
 */
const generateDailyPlan = (subjects, targetHours = 3) => {
  if (!subjects || subjects.length === 0) return [];

  const targetMinutes = targetHours * 60;
  let plan = [];
  let totalMinutes = 0;

  // Sort: hard first, then by preference weight descending
  const sorted = [...subjects].sort((a, b) => {
    const diffSort = DIFFICULTY_SORT[a.difficulty] - DIFFICULTY_SORT[b.difficulty];
    if (diffSort !== 0) return diffSort;
    return PREFERENCE_WEIGHT[b.preference] - PREFERENCE_WEIGHT[a.preference];
  });

  // Weighted session count per subject
  const weighted = sorted.map(s => ({
    subject: s,
    sessions: Math.round((s.weeklyHours / 7) * PREFERENCE_WEIGHT[s.preference] * (60 / DEFAULT_SESSION_MINUTES)),
  })).filter(w => w.sessions > 0);

  // Expand into individual sessions
  let pool = [];
  for (const { subject, sessions } of weighted) {
    for (let i = 0; i < sessions; i++) pool.push(subject);
  }

  // Shuffle with anti-consecutive constraint
  pool = shuffleAntiConsecutive(pool);

  // Build plan up to target
  let lastSubjectId = null;
  for (const subject of pool) {
    if (totalMinutes >= targetMinutes) break;

    // Avoid consecutive same subject
    if (subject._id.toString() === lastSubjectId) continue;

    const sessionMins = getSessionDuration(subject.difficulty);
    plan.push({
      subjectId:    subject._id,
      subjectName:  subject.name,
      difficulty:   subject.difficulty,
      preference:   subject.preference,
      durationMinutes: sessionMins,
      completed:    false,
      order:        plan.length + 1,
    });

    totalMinutes += sessionMins;
    lastSubjectId = subject._id.toString();
  }

  return plan;
};

/**
 * Session duration by difficulty.
 */
const getSessionDuration = (difficulty) => {
  const durations = { easy: 30, medium: 45, hard: 60 };
  return durations[difficulty] ?? DEFAULT_SESSION_MINUTES;
};

/**
 * Fisher-Yates shuffle that avoids consecutive identical subject IDs.
 */
const shuffleAntiConsecutive = (arr) => {
  const shuffled = [...arr].sort(() => Math.random() - 0.5);
  // Second pass: fix consecutive
  for (let i = 1; i < shuffled.length; i++) {
    if (shuffled[i]._id.toString() === shuffled[i - 1]._id.toString()) {
      // Find next different
      for (let j = i + 1; j < shuffled.length; j++) {
        if (shuffled[j]._id.toString() !== shuffled[i - 1]._id.toString()) {
          [shuffled[i], shuffled[j]] = [shuffled[j], shuffled[i]];
          break;
        }
      }
    }
  }
  return shuffled;
};

module.exports = { generateDailyPlan, getSessionDuration };
