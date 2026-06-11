const mongoose = require('mongoose');
const bcrypt = require('bcryptjs');

// ── Duck subdocument ──────────────────────────────────
const DuckSchema = new mongoose.Schema({
  level:           { type: Number, default: 1, min: 1, max: 100 },
  xp:              { type: Number, default: 0, min: 0 },
  totalStudyHours: { type: Number, default: 0, min: 0 },
  happiness:       { type: Number, default: 100, min: 0, max: 100 },
  energy:          { type: Number, default: 100, min: 0, max: 100 },
  stage:           { type: String, default: 'baby', enum: ['baby', 'young', 'teen', 'adult', 'legendary'] },
  accessories:     [String],
  lastFed:         { type: Date, default: Date.now },
}, { _id: false });

// ── Study Stats subdocument ───────────────────────────
const StudyStatsSchema = new mongoose.Schema({
  totalSessions:   { type: Number, default: 0 },
  totalMinutes:    { type: Number, default: 0 },
  todaySessions:   { type: Number, default: 0 },
  todayMinutes:    { type: Number, default: 0 },
  weeklyMinutes:   { type: Number, default: 0 },
  lastStudyDate:   { type: Date },
}, { _id: false });

// ── Streak subdocument ────────────────────────────────
const StreakSchema = new mongoose.Schema({
  current: { type: Number, default: 0 },
  longest: { type: Number, default: 0 },
  lastDate: { type: Date },
}, { _id: false });

// ── User Model ────────────────────────────────────────
const UserSchema = new mongoose.Schema({
  username:   { type: String, required: true, unique: true, trim: true, minlength: 3, maxlength: 30 },
  email:      { type: String, required: true, unique: true, trim: true, lowercase: true },
  password:   { type: String, required: true, minlength: 6 },
  duck:       { type: DuckSchema, default: () => ({}) },
  studyStats: { type: StudyStatsSchema, default: () => ({}) },
  streak:     { type: StreakSchema, default: () => ({}) },
  friends:    [{ type: mongoose.Schema.Types.ObjectId, ref: 'User' }],
  friendRequests: [{ type: mongoose.Schema.Types.ObjectId, ref: 'User' }],
  isActive:   { type: Boolean, default: true },
}, { timestamps: true });

// ── Hash password before save ─────────────────────────
UserSchema.pre('save', async function (next) {
  if (!this.isModified('password')) return next();
  const salt = await bcrypt.genSalt(12);
  this.password = await bcrypt.hash(this.password, salt);
  next();
});

// ── Compare password ──────────────────────────────────
UserSchema.methods.comparePassword = function (candidate) {
  return bcrypt.compare(candidate, this.password);
};

// ── Safe profile (no password) ────────────────────────
UserSchema.methods.toProfile = function () {
  const obj = this.toObject();
  delete obj.password;
  delete obj.__v;
  return obj;
};

module.exports = mongoose.model('User', UserSchema);
