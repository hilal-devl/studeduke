const jwt = require('jsonwebtoken');

const JWT_SECRET  = process.env.JWT_SECRET || 'studyduck_fallback_secret';
const JWT_EXPIRES = process.env.JWT_EXPIRES_IN || '7d';

/**
 * Generate a signed JWT for a user.
 * @param {string} userId
 * @returns {string} token
 */
const generateToken = (userId) => {
  return jwt.sign({ id: userId }, JWT_SECRET, { expiresIn: JWT_EXPIRES });
};

/**
 * Verify a JWT and return the decoded payload.
 * @param {string} token
 * @returns {object} decoded
 */
const verifyToken = (token) => {
  return jwt.verify(token, JWT_SECRET);
};

module.exports = { generateToken, verifyToken };
