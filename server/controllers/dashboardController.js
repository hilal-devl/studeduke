const User = require('../models/User');
const StudySession = require('../models/StudySession');
const Subject = require('../models/Subject');
const { success, error } = require('../utils/apiResponse');

const MOTIVATIONAL_MESSAGES = [
  "Every minute of study brings your duck closer to greatness! 🦆",
  "Consistency beats intensity. Show up today! 💪",
  "Your duck is proud of you. Keep going! ⭐",
  "Small progress is still progress. One session at a time! 🌟",
  "Knowledge is your duck's superpower. Feed it! 🧠",
  "Today's effort is tomorrow's wisdom! 📚",
  "You're building something incredible — one study session at a time! 🚀",
];

// GET /api/dashboard
const getDashboard = async (req, res) => {
  try {
    const userId = req.user._id;

    const user = await User.findById(userId).select('-password -__v');
    const subjects = await Subject.find({ userId, isActive: true });

    // Weekly sessions (last 7 days)
    const weekStart = new Date();
    weekStart.setDate(weekStart.getDate() - 6);
    weekStart.setHours(0, 0, 0, 0);

    const weeklySessions = await StudySession.find({
      userId,
      completed: true,
      createdAt: { $gte: weekStart },
    }).sort({ createdAt: 1 });

    // Group by day
    const weeklyData = [];
    for (let i = 6; i >= 0; i--) {
      const day = new Date();
      day.setDate(day.getDate() - i);
      day.setHours(0, 0, 0, 0);
      const dayEnd = new Date(day); dayEnd.setHours(23, 59, 59, 999);

      const daySessions = weeklySessions.filter(s =>
        new Date(s.createdAt) >= day && new Date(s.createdAt) <= dayEnd
      );
      const mins = daySessions.reduce((sum, s) => sum + s.durationMinutes, 0);
      weeklyData.push({
        date: day.toISOString().split('T')[0],
        dayName: day.toLocaleDateString('en', { weekday: 'short' }),
        minutes: mins,
        sessions: daySessions.length,
      });
    }

    // Today's plan preview
    const todayStart = new Date(); todayStart.setHours(0, 0, 0, 0);
    const todayDone = await StudySession.countDocuments({
      userId,
      completed: true,
      createdAt: { $gte: todayStart },
    });

    const message = MOTIVATIONAL_MESSAGES[Math.floor(Math.random() * MOTIVATIONAL_MESSAGES.length)];

    return success(res, {
      user: user.toProfile(),
      duck: user.duck,
      streak: user.streak,
      studyStats: user.studyStats,
      subjectCount: subjects.length,
      weeklyData,
      todayCompleted: todayDone,
      motivationalMessage: message,
    });
  } catch (err) {
    console.error('[Dashboard]', err);
    return error(res, 'Failed to load dashboard');
  }
};

module.exports = { getDashboard };
