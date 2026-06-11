const express = require('express');
const router = express.Router();
const { getDuck, updateDuck } = require('../controllers/duckController');
const { getDashboard } = require('../controllers/dashboardController');
const { addFriend, getFriends, getLeaderboard } = require('../controllers/socialController');
const { protect } = require('../middleware/auth');

// Duck
router.get('/duck',         protect, getDuck);
router.post('/duck/update', protect, updateDuck);

// Dashboard
router.get('/dashboard', protect, getDashboard);

// Social
router.post('/friends/add', protect, addFriend);
router.get('/friends',      protect, getFriends);
router.get('/leaderboard',  protect, getLeaderboard);

module.exports = router;
