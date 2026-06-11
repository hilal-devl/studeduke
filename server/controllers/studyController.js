const { body, validationResult } = require('express-validator');
const StudySession = require('../models/StudySession');
const Subject = require('../models/Subject');
const User = require('../models/User');
const { applySessionToDuck } = require('../services/duckService');
const { generateDailyPlan } = require('../services/studyPlanService');
const { success, created, badRequest, error } = require('../utils/apiResponse');

// ── Complete a study session ──────────────────────────
// POST /api/study/complete
const completeSession = [
  body('subjectId').isMongoId().withMessage('Invalid subject ID'),
  body('durationMinutes').isInt({ min: 1 }).withMessage('Duration must be at least 1 minute'),

  async (req, res) => {
    const errors = validationResult(req);
    if (!errors.isEmpty()) return badRequest(res, 'Validation failed', errors.array());

    try {
      const { subjectId, durationMinutes, notes, pomodoroCount } = req.body;

      const subject = await Subject.findOne({ _id: subjectId, userId: req.user._id, isActive: true });
      if (!subject) return badRequest(res, 'Subject not found');

      // Create session
      const session = await StudySession.create({
        userId: req.user._id,
        subjectId,
        subjectName: subject.name,
        durationMinutes,
        completed: true,
        completedAt: new Date(),
        notes: notes || '',
        pomodoroCount: pomodoroCount || 0,
      });

      // Update subject stats
      subject.totalMinutesStudied += durationMinutes;
      subject.sessionsCompleted += 1;
      await subject.save();

      // Update user duck + stats
      const user = await User.findById(req.user._id);
      const duckResult = applySessionToDuck(user.duck, durationMinutes, subject.difficulty);
      session.xpEarned = duckResult.xpEarned;

      // Update study stats
      const now = new Date();
      const todayStart = new Date(now.getFullYear(), now.getMonth(), now.getDate());
      user.studyStats.totalSessions += 1;
      user.studyStats.totalMinutes += durationMinutes;
      user.studyStats.weeklyMinutes += durationMinutes;

      // Today tracking
      const lastStudy = user.studyStats.lastStudyDate;
      if (!lastStudy || new Date(lastStudy) < todayStart) {
        user.studyStats.todaySessions = 1;
        user.studyStats.todayMinutes = durationMinutes;
      } else {
        user.studyStats.todaySessions += 1;
        user.studyStats.todayMinutes += durationMinutes;
      }
      user.studyStats.lastStudyDate = now;

      // Streak
      const streakLastDate = user.streak.lastDate ? new Date(user.streak.lastDate) : null;
      const yesterdayStart = new Date(todayStart); yesterdayStart.setDate(yesterdayStart.getDate() - 1);
      if (!streakLastDate || streakLastDate < yesterdayStart) {
        user.streak.current = 1;
      } else if (streakLastDate >= yesterdayStart && streakLastDate < todayStart) {
        user.streak.current += 1;
      }
      user.streak.longest = Math.max(user.streak.longest, user.streak.current);
      user.streak.lastDate = now;

      user.markModified('duck');
      user.markModified('studyStats');
      user.markModified('streak');
      await user.save();
      await session.save();

      return created(res, {
        session,
        duck: user.duck,
        streak: user.streak,
        xpEarned: duckResult.xpEarned,
        didLevelUp: duckResult.didLevelUp,
        newLevel: duckResult.newLevel,
        newStage: duckResult.newStage,
      }, 'Session completed! 🦆');
    } catch (err) {
      console.error('[Study/Complete]', err);
      return error(res, 'Failed to complete session');
    }
  },
];

// GET /api/study/history
const getHistory = async (req, res) => {
  try {
    const page = parseInt(req.query.page) || 1;
    const limit = parseInt(req.query.limit) || 20;
    const skip = (page - 1) * limit;

    const sessions = await StudySession.find({ userId: req.user._id, completed: true })
      .sort({ createdAt: -1 })
      .skip(skip)
      .limit(limit)
      .populate('subjectId', 'name color icon difficulty');

    const total = await StudySession.countDocuments({ userId: req.user._id, completed: true });
    return success(res, { sessions, total, page, pages: Math.ceil(total / limit) });
  } catch (err) {
    return error(res, 'Failed to fetch history');
  }
};

// GET /api/study/today
const getTodayPlan = async (req, res) => {
  try {
    const subjects = await Subject.find({ userId: req.user._id, isActive: true });
    const plan = generateDailyPlan(subjects, 3);
    return success(res, { plan, subjectCount: subjects.length });
  } catch (err) {
    return error(res, 'Failed to generate today\'s plan');
  }
};

module.exports = { completeSession, getHistory, getTodayPlan };
