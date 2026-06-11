const { body, validationResult } = require('express-validator');
const User = require('../models/User');
const { generateToken } = require('../config/jwt');
const { success, created, badRequest, unauthorized, error } = require('../utils/apiResponse');

// ── Validation rules ──────────────────────────────────
const registerValidation = [
  body('username').trim().isLength({ min: 3, max: 30 }).withMessage('Username must be 3–30 characters'),
  body('email').isEmail().normalizeEmail().withMessage('Invalid email'),
  body('password').isLength({ min: 6 }).withMessage('Password must be at least 6 characters'),
];

const loginValidation = [
  body('email').isEmail().normalizeEmail(),
  body('password').notEmpty(),
];

// ── Register ──────────────────────────────────────────
const register = [
  ...registerValidation,
  async (req, res) => {
    const errors = validationResult(req);
    if (!errors.isEmpty()) return badRequest(res, 'Validation failed', errors.array());

    try {
      const { username, email, password } = req.body;

      const existing = await User.findOne({ $or: [{ email }, { username }] });
      if (existing) {
        const field = existing.email === email ? 'Email' : 'Username';
        return badRequest(res, `${field} already in use`);
      }

      const user = await User.create({ username, email, password });
      const token = generateToken(user._id);

      return created(res, { token, user: user.toProfile() }, 'Registration successful');
    } catch (err) {
      console.error('[Auth/Register]', err);
      return error(res, 'Registration failed');
    }
  },
];

// ── Login ─────────────────────────────────────────────
const login = [
  ...loginValidation,
  async (req, res) => {
    const errors = validationResult(req);
    if (!errors.isEmpty()) return badRequest(res, 'Invalid credentials format');

    try {
      const { email, password } = req.body;

      const user = await User.findOne({ email });
      if (!user || !(await user.comparePassword(password))) {
        return unauthorized(res, 'Invalid email or password');
      }

      const token = generateToken(user._id);
      return success(res, { token, user: user.toProfile() }, 'Login successful');
    } catch (err) {
      console.error('[Auth/Login]', err);
      return error(res, 'Login failed');
    }
  },
];

// ── Me ────────────────────────────────────────────────
const me = async (req, res) => {
  return success(res, { user: req.user.toProfile() });
};

module.exports = { register, login, me };
