const mongoose = require('mongoose');

const StudySessionSchema = new mongoose.Schema({
  userId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'User',
    required: true,
    index: true,
  },
  subjectId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'Subject',
    required: true,
  },
  subjectName: {
    type: String,
    required: true,
  },
  durationMinutes: {
    type: Number,
    required: true,
    min: 1,
  },
  completed: {
    type: Boolean,
    default: false,
  },
  xpEarned: {
    type: Number,
    default: 0,
  },
  // Pomodoro-style
  pomodoroCount: {
    type: Number,
    default: 0,
  },
  notes: {
    type: String,
    maxlength: 500,
  },
  startedAt: {
    type: Date,
    default: Date.now,
  },
  completedAt: {
    type: Date,
  },
}, { timestamps: true });

// ── Index for fast daily/weekly lookups ───────────────
StudySessionSchema.index({ userId: 1, createdAt: -1 });
StudySessionSchema.index({ userId: 1, completed: 1, createdAt: -1 });

module.exports = mongoose.model('StudySession', StudySessionSchema);
