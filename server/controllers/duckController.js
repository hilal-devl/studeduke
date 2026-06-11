const User = require('../models/User');
const { success, error } = require('../utils/apiResponse');

// GET /api/duck
const getDuck = async (req, res) => {
  try {
    const user = await User.findById(req.user._id).select('duck streak studyStats');
    return success(res, { duck: user.duck, streak: user.streak, studyStats: user.studyStats });
  } catch (err) {
    return error(res, 'Failed to fetch duck');
  }
};

// POST /api/duck/update
const updateDuck = async (req, res) => {
  try {
    const { happiness, energy, accessories } = req.body;
    const user = await User.findById(req.user._id);

    if (happiness !== undefined) user.duck.happiness = Math.max(0, Math.min(100, happiness));
    if (energy !== undefined) user.duck.energy = Math.max(0, Math.min(100, energy));
    if (accessories !== undefined) user.duck.accessories = accessories;

    user.markModified('duck');
    await user.save();

    return success(res, { duck: user.duck }, 'Duck updated');
  } catch (err) {
    return error(res, 'Failed to update duck');
  }
};

module.exports = { getDuck, updateDuck };
