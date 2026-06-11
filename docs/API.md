# StudyDuck API Documentation

Base URL: `http://localhost:3000/api`  
Auth: `Authorization: Bearer <jwt_token>`  
Content-Type: `application/json`

---

## Authentication

### POST `/auth/register`
Create a new user account.

**Body:**
```json
{
  "username": "StudyHero",
  "email": "hero@example.com",
  "password": "secure123"
}
```

**Response 201:**
```json
{
  "success": true,
  "message": "Registration successful",
  "data": {
    "token": "eyJ...",
    "user": {
      "_id": "...",
      "username": "StudyHero",
      "email": "hero@example.com",
      "duck": { "level": 1, "xp": 0, "stage": "baby", "happiness": 100, "energy": 100 },
      "studyStats": { "totalSessions": 0, "totalMinutes": 0 },
      "streak": { "current": 0, "longest": 0 }
    }
  }
}
```

---

### POST `/auth/login`
Authenticate and receive a JWT.

**Body:**
```json
{ "email": "hero@example.com", "password": "secure123" }
```

**Response 200:** Same shape as register.

---

### GET `/auth/me` 🔒
Get the authenticated user's full profile.

**Response 200:**
```json
{
  "success": true,
  "data": { "user": { ... } }
}
```

---

## Subjects

### GET `/subjects` 🔒
List all active subjects for the current user.

**Response:**
```json
{
  "data": {
    "subjects": [
      {
        "_id": "...", "name": "Mathematics", "difficulty": "hard",
        "preference": "neutral", "weeklyHours": 6,
        "color": "#FF6B6B", "icon": "📐",
        "totalMinutesStudied": 180, "sessionsCompleted": 4
      }
    ]
  }
}
```

---

### POST `/subjects` 🔒
Create a subject.

**Body:**
```json
{
  "name": "Physics",
  "difficulty": "hard",
  "preference": "dislike",
  "weeklyHours": 4,
  "color": "#4ECDC4",
  "icon": "⚛️"
}
```

**Difficulty values:** `easy` | `medium` | `hard`  
**Preference values:** `like` | `neutral` | `dislike`

**Response 201:** Created subject object.

---

### PUT `/subjects/:id` 🔒
Update an existing subject. Same body as POST.

---

### DELETE `/subjects/:id` 🔒
Soft-delete a subject (sets `isActive: false`).

---

## Study

### POST `/study/complete` 🔒
Log a completed study session. Triggers XP gain, duck evolution check, and streak update.

**Body:**
```json
{
  "subjectId": "...",
  "durationMinutes": 45,
  "notes": "Covered chapters 3-5",
  "pomodoroCount": 2
}
```

**Response 201:**
```json
{
  "data": {
    "session": { "durationMinutes": 45, "xpEarned": 135, ... },
    "duck": { "level": 2, "xp": 285, "stage": "young", "happiness": 95 },
    "streak": { "current": 3, "longest": 5 },
    "xpEarned": 135,
    "didLevelUp": false,
    "newLevel": 2,
    "newStage": "young"
  }
}
```

---

### GET `/study/history` 🔒
Paginated session history.

**Query params:** `?page=1&limit=20`

**Response:**
```json
{
  "data": {
    "sessions": [ ... ],
    "total": 42,
    "page": 1,
    "pages": 3
  }
}
```

---

### GET `/study/today` 🔒
Get today's auto-generated study plan.

**Response:**
```json
{
  "data": {
    "plan": [
      {
        "subjectId": "...",
        "subjectName": "Mathematics",
        "difficulty": "hard",
        "preference": "neutral",
        "durationMinutes": 60,
        "completed": false,
        "order": 1
      }
    ],
    "subjectCount": 4
  }
}
```

---

## Dashboard

### GET `/dashboard` 🔒
Full dashboard payload: user, duck, stats, streak, weekly chart, motivation.

**Response:**
```json
{
  "data": {
    "user": { ... },
    "duck": { "level": 3, "xp": 1200, "stage": "teen", "happiness": 85, "energy": 70 },
    "streak": { "current": 5, "longest": 12 },
    "studyStats": { "totalSessions": 24, "totalMinutes": 1080, "todayMinutes": 90 },
    "subjectCount": 4,
    "weeklyData": [
      { "date": "2024-01-15", "dayName": "Mon", "minutes": 90, "sessions": 2 },
      ...
    ],
    "todayCompleted": 2,
    "motivationalMessage": "Your duck is proud of you! 🦆"
  }
}
```

---

## Duck

### GET `/duck` 🔒
Get current duck state.

**Response:**
```json
{
  "data": {
    "duck": { "level": 3, "xp": 1200, "stage": "teen", "happiness": 85, "energy": 70 },
    "streak": { "current": 5, "longest": 12 },
    "studyStats": { ... }
  }
}
```

### POST `/duck/update` 🔒
Manually update duck attributes (e.g., after feeding or accessories).

**Body (all optional):**
```json
{ "happiness": 90, "energy": 80, "accessories": ["hat", "glasses"] }
```

---

## Social

### GET `/leaderboard` 🔒
Global rankings. Type query param controls sort.

**Query:** `?type=xp` | `?type=streak` | `?type=hours`

**Response:**
```json
{
  "data": {
    "leaderboard": [
      { "rank": 1, "username": "TopStudier", "duckStage": "legendary",
        "duckLevel": 5, "xp": 9999, "streak": 30, "totalHours": 120 }
    ],
    "type": "xp"
  }
}
```

---

### POST `/friends/add` 🔒
Add a friend by username.

**Body:** `{ "username": "StudyBuddy" }`

---

### GET `/friends` 🔒
List all friends with their duck and stats.

---

## Error Responses

All errors follow:
```json
{
  "success": false,
  "message": "Description of the error",
  "errors": [ ... ]  // optional, for validation failures
}
```

| Status | Meaning |
|---|---|
| 400 | Bad request / validation failed |
| 401 | Unauthorized (missing/invalid/expired token) |
| 403 | Forbidden |
| 404 | Not found |
| 429 | Too many requests (rate limited) |
| 500 | Server error |

---

## XP Formula

```
XP per session = durationMinutes × 2 × difficultyMultiplier

Multipliers:
  easy   → 1.0
  medium → 1.5
  hard   → 2.0
```

**Example:** 45min medium session = 45 × 2 × 1.5 = **135 XP**

---

## Duck Evolution Thresholds

| Stage | Total Study Hours | Level |
|---|---|---|
| Baby 🐣 | 0–5h | 1 |
| Young 🐥 | 5–15h | 2 |
| Teen 🦆 | 15–30h | 3 |
| Adult 🦆✨ | 30–60h | 4 |
| Legendary 👑🦆 | 60h+ | 5 |
