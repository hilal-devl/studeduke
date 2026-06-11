/**
 * StudyDuck — Seed Script
 * Run: node seed/seed.js
 */

require('dotenv').config({ path: require('path').join(__dirname, '../.env') });
const mongoose = require('mongoose');
const User = require('../models/User');
const Subject = require('../models/Subject');
const StudySession = require('../models/StudySession');

const connectDB = require('../config/database');

const SAMPLE_SUBJECTS = [
  { name: 'Mathematics',  difficulty: 'hard',   preference: 'neutral', weeklyHours: 6,  color: '#FF6B6B', icon: '📐' },
  { name: 'Physics',      difficulty: 'hard',   preference: 'dislike', weeklyHours: 4,  color: '#4ECDC4', icon: '⚛️' },
  { name: 'History',      difficulty: 'easy',   preference: 'like',    weeklyHours: 2,  color: '#FFE66D', icon: '📜' },
  { name: 'Programming',  difficulty: 'medium', preference: 'like',    weeklyHours: 8,  color: '#A8E6CF', icon: '💻' },
  { name: 'English',      difficulty: 'easy',   preference: 'like',    weeklyHours: 3,  color: '#DDA0DD', icon: '📖' },
  { name: 'Chemistry',    difficulty: 'hard',   preference: 'neutral', weeklyHours: 4,  color: '#98D8C8', icon: '🧪' },
];

const run = async () => {
  await connectDB();

  console.log('🌱 Seeding database...\n');

  // Clear existing
  await User.deleteMany({});
  await Subject.deleteMany({});
  await StudySession.deleteMany({});
  console.log('  ✓ Cleared existing data');

  // Create demo user
  const user = await User.create({
    username: 'DemoUser',
    email: 'demo@studyduck.app',
    password: 'demo1234',
    duck: {
      level: 3,
      xp: 1200,
      totalStudyHours: 18,
      happiness: 85,
      energy: 70,
      stage: 'teen',
    },
    studyStats: {
      totalSessions: 24,
      totalMinutes: 1080,
      todaySessions: 2,
      todayMinutes: 90,
      weeklyMinutes: 300,
    },
    streak: { current: 5, longest: 12 },
  });
  console.log(`  ✓ Demo user created (email: demo@studyduck.app, password: demo1234)`);

  // Create subjects for demo user
  const subjects = await Subject.insertMany(
    SAMPLE_SUBJECTS.map(s => ({ ...s, userId: user._id }))
  );
  console.log(`  ✓ ${subjects.length} subjects created`);

  // Create sample sessions (last 7 days)
  const sessions = [];
  for (let i = 6; i >= 0; i--) {
    const date = new Date();
    date.setDate(date.getDate() - i);
    const count = Math.floor(Math.random() * 3) + 1;
    for (let j = 0; j < count; j++) {
      const subj = subjects[Math.floor(Math.random() * subjects.length)];
      sessions.push({
        userId: user._id,
        subjectId: subj._id,
        subjectName: subj.name,
        durationMinutes: [30, 45, 60][Math.floor(Math.random() * 3)],
        completed: true,
        completedAt: date,
        xpEarned: Math.floor(Math.random() * 120) + 30,
        createdAt: date,
      });
    }
  }
  await StudySession.insertMany(sessions);
  console.log(`  ✓ ${sessions.length} study sessions created`);

  console.log('\n🦆 Seed complete!\n');
  process.exit(0);
};

run().catch(err => {
  console.error('Seed failed:', err);
  process.exit(1);
});
