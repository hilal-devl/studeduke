const { body, validationResult } = require('express-validator');
const Subject = require('../models/Subject');
const { success, created, notFound, badRequest, error } = require('../utils/apiResponse');

const subjectValidation = [
  body('name').trim().isLength({ min: 1, max: 100 }).withMessage('Subject name required'),
  body('difficulty').isIn(['easy', 'medium', 'hard']).withMessage('Invalid difficulty'),
  body('preference').isIn(['like', 'neutral', 'dislike']).withMessage('Invalid preference'),
  body('weeklyHours').isFloat({ min: 0.5, max: 40 }).withMessage('Weekly hours must be 0.5–40'),
];

// GET /api/subjects
const getSubjects = async (req, res) => {
  try {
    const subjects = await Subject.find({ userId: req.user._id, isActive: true }).sort({ createdAt: -1 });
    return success(res, { subjects });
  } catch (err) {
    return error(res, 'Failed to fetch subjects');
  }
};

// POST /api/subjects
const createSubject = [
  ...subjectValidation,
  async (req, res) => {
    const errors = validationResult(req);
    if (!errors.isEmpty()) return badRequest(res, 'Validation failed', errors.array());

    try {
      const { name, difficulty, preference, weeklyHours, color, icon } = req.body;
      const subject = await Subject.create({
        userId: req.user._id, name, difficulty, preference,
        weeklyHours: parseFloat(weeklyHours),
        color: color || '#7EC8E3',
        icon: icon || '📚',
      });
      return created(res, { subject }, 'Subject created');
    } catch (err) {
      return error(res, 'Failed to create subject');
    }
  },
];

// PUT /api/subjects/:id
const updateSubject = [
  ...subjectValidation,
  async (req, res) => {
    const errors = validationResult(req);
    if (!errors.isEmpty()) return badRequest(res, 'Validation failed', errors.array());

    try {
      const subject = await Subject.findOneAndUpdate(
        { _id: req.params.id, userId: req.user._id },
        { $set: req.body },
        { new: true, runValidators: true }
      );
      if (!subject) return notFound(res, 'Subject not found');
      return success(res, { subject }, 'Subject updated');
    } catch (err) {
      return error(res, 'Failed to update subject');
    }
  },
];

// DELETE /api/subjects/:id
const deleteSubject = async (req, res) => {
  try {
    const subject = await Subject.findOneAndUpdate(
      { _id: req.params.id, userId: req.user._id },
      { isActive: false },
      { new: true }
    );
    if (!subject) return notFound(res, 'Subject not found');
    return success(res, {}, 'Subject deleted');
  } catch (err) {
    return error(res, 'Failed to delete subject');
  }
};

module.exports = { getSubjects, createSubject, updateSubject, deleteSubject };
