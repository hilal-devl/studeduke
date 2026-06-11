const express = require('express');
const router = express.Router();
const { completeSession, getHistory, getTodayPlan } = require('../controllers/studyController');
const { protect } = require('../middleware/auth');

router.use(protect);
router.post('/complete', completeSession);
router.get('/history',   getHistory);
router.get('/today',     getTodayPlan);

module.exports = router;
