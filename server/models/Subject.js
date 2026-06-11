const mongoose = require('mongoose');

const SubjectSchema = new mongoose.Schema({
  userId: {
    type: mongoose.Schema.Types.ObjectId,
    ref: 'User',
    required: true,
    index: true,
  },
  name: {
    type: String,
    required: true,
    trim: true,
    maxlength: 100,
  },
  difficulty: {
    type: String,
    enum: ['easy', 'medium', 'hard'],
    default: 'medium',
  },
  preference: {
    type: String,
    enum: ['like', 'neutral', 'dislike'],
    default: 'neutral',
  },
  weeklyHours: {
    type: Number,
    default: 2,
    min: 0.5,
    max: 40,
  },
  color: {
    type: String,
    default: '#7EC8E3',
  },
  icon: {
    type: String,
    default: '📚',
  },
  totalMinutesStudied: {
    type: Number,
    default: 0,
  },
  sessionsCompleted: {
    type: Number,
    default: 0,
  },
  isActive: {
    type: Boolean,
    default: true,
  },
}, { timestamps: true });

module.exports = mongoose.model('Subject', SubjectSchema);
