const User = require('../models/User');
const StudySession = require('../models/StudySession');
const { success, created, notFound, badRequest, error } = require('../utils/apiResponse');

// POST /api/friends/add
const addFriend = async (req, res) => {
  try {
    const { username } = req.body;
    if (!username) return badRequest(res, 'Username required');

    const target = await User.findOne({ username });
    if (!target) return notFound(res, 'User not found');
    if (target._id.equals(req.user._id)) return badRequest(res, 'Cannot add yourself');

    const me = await User.findById(req.user._id);
    if (me.friends.some(id => id.equals(target._id))) {
      return badRequest(res, 'Already friends');
    }

    me.friends.push(target._id);
    target.friends.push(me._id);
    await me.save();
    await target.save();

    return created(res, {
      friend: {
        id: target._id,
        username: target.username,
        duck: target.duck,
      }
    }, 'Friend added!');
  } catch (err) {
    return error(res, 'Failed to add friend');
  }
};

// GET /api/friends
const getFriends = async (req, res) => {
  try {
    const user = await User.findById(req.user._id)
      .populate('friends', 'username duck streak studyStats');

    const friends = user.friends.map(f => ({
      id: f._id,
      username: f.username,
      duck: f.duck,
      streak: f.streak,
      totalMinutes: f.studyStats.totalMinutes,
    }));

    return success(res, { friends });
  } catch (err) {
    return error(res, 'Failed to fetch friends');
  }
};

// GET /api/leaderboard
const getLeaderboard = async (req, res) => {
  try {
    const type = req.query.type || 'xp'; // xp | streak | hours

    let sortField;
    if (type === 'streak')  sortField = { 'streak.current': -1 };
    else if (type === 'hours') sortField = { 'studyStats.totalMinutes': -1 };
    else sortField = { 'duck.xp': -1 };

    const users = await User.find({ isActive: true })
      .select('username duck streak studyStats')
      .sort(sortField)
      .limit(50);

    const board = users.map((u, i) => ({
      rank: i + 1,
      username: u.username,
      duckStage: u.duck.stage,
      duckLevel: u.duck.level,
      xp: u.duck.xp,
      streak: u.streak.current,
      totalHours: Math.floor(u.studyStats.totalMinutes / 60),
    }));

    return success(res, { leaderboard: board, type });
  } catch (err) {
    return error(res, 'Failed to fetch leaderboard');
  }
};

module.exports = { addFriend, getFriends, getLeaderboard };
