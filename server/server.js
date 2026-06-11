/**
 * StudyDuck — Main Server Entry Point
 * Node.js + Express + MongoDB
 */

require('dotenv').config();
const express = require('express');
const cors = require('cors');
const morgan = require('morgan');
const connectDB = require('./config/database');

// ── Routes ──────────────────────────────────────────
const authRoutes = require('./routes/auth');
const subjectRoutes = require('./routes/subjects');
const studyRoutes = require('./routes/study');
const duckRoutes = require('./routes/duck');
const dashboardRoutes = require('./routes/dashboard');
const socialRoutes = require('./routes/social');
const errorHandler = require('./middleware/errorHandler');

// ── Init ─────────────────────────────────────────────
const app = express();
const PORT = process.env.PORT || 3000;

// ── Database ─────────────────────────────────────────
connectDB();

// ── Middleware ───────────────────────────────────────
app.use(cors({
  origin: (process.env.ALLOWED_ORIGINS || '').split(','),
  credentials: true,
}));
app.use(express.json({ limit: '10mb' }));
app.use(express.urlencoded({ extended: true }));
app.use(morgan(process.env.NODE_ENV === 'production' ? 'combined' : 'dev'));

// ── Health Check ─────────────────────────────────────
app.get('/health', (req, res) => {
  res.json({ status: 'ok', version: '1.0.0', service: 'StudyDuck API' });
});

// ── API Routes ───────────────────────────────────────
app.use('/api/auth',      authRoutes);
app.use('/api/subjects',  subjectRoutes);
app.use('/api/study',     studyRoutes);
app.use('/api/duck',      duckRoutes);
app.use('/api/dashboard', dashboardRoutes);
app.use('/api',           socialRoutes);

// ── 404 Handler ──────────────────────────────────────
app.use((req, res) => {
  res.status(404).json({ success: false, message: 'Route not found' });
});

// ── Global Error Handler ─────────────────────────────
app.use(errorHandler);

// ── Start ─────────────────────────────────────────────
app.listen(PORT, () => {
  console.log(`\n🦆 StudyDuck API running on port ${PORT}`);
  console.log(`   Environment: ${process.env.NODE_ENV}`);
  console.log(`   Health: http://localhost:${PORT}/health\n`);
});

module.exports = app;
