# 🦆 StudyDuck

> **Gamified Study Companion** — Study, level up your duck, evolve, and compete!

StudyDuck is a production-ready cross-platform productivity app that turns studying into a game. Your virtual duck evolves as you complete study sessions — from a baby hatchling to a Legendary Duck.

---

## ✨ Features

| Feature | Description |
|---|---|
| 🦆 Duck Evolution | 5 evolution stages based on total study hours |
| ⭐ XP System | Earn XP per session; hard subjects give bonus XP |
| 🔥 Streak Tracking | Daily streaks with longest-streak records |
| 📋 Smart Study Plans | Auto-generated daily plans: hard subjects first, no burnout |
| ⏱ Pomodoro Mode | Built-in 25/5/15 Pomodoro timer |
| 📚 Subject Manager | Add subjects with difficulty, preference, and weekly hours |
| 🏆 Leaderboard | Global XP, streak, and hours rankings |
| 🌐 REST API | Full JWT-authenticated Node.js + MongoDB backend |
| 📱 Mobile-First | Godot 4.2 .NET — targets Android, Windows, iOS |

---

## 🗂 Project Structure

```
StudyDuck/
├── client/              # Godot 4.2 .NET project
│   ├── autoload/        # Global singletons (Auth, Api, Game, Audio)
│   ├── scenes/          # .tscn scene files (9 screens)
│   ├── scripts/         # C# scripts (auth, dashboard, duck, study, ...)
│   └── project.godot
│
├── server/              # Node.js + Express + MongoDB
│   ├── config/          # DB + JWT config
│   ├── controllers/     # Route handlers
│   ├── middleware/       # Auth + rate limit
│   ├── models/          # Mongoose schemas
│   ├── routes/          # Express routers
│   ├── services/        # Duck evolution + study plan engine
│   ├── seed/            # Demo data seeder
│   └── server.js
│
└── README.md
```

---

## 🚀 Quick Start

### 1. Backend Setup

```bash
cd server
npm install
cp .env.example .env
# Edit .env — set MONGODB_URI and JWT_SECRET
npm run dev
```

**Seed demo data (optional):**
```bash
npm run seed
# Demo account: demo@studyduck.app / demo1234
```

### 2. Godot Client Setup

1. Download [Godot 4.2 .NET](https://godotengine.org/download/)
2. Open `client/` folder as a Godot project
3. In `SettingsScene` or edit `autoload/ApiManager.cs`:
   ```csharp
   private string _baseUrl = "http://YOUR_SERVER_IP:3000/api";
   ```
4. Press **F5** to run

---

## 🔧 Environment Variables

```env
PORT=3000
NODE_ENV=development
MONGODB_URI=mongodb://localhost:27017/studyduck
JWT_SECRET=your_super_secret_key_here
JWT_EXPIRES_IN=7d
ALLOWED_ORIGINS=http://localhost:8080
AUTH_RATE_LIMIT_MAX=10
```

---

## 📡 API Reference

### Auth
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | No | Create account |
| POST | `/api/auth/login` | No | Login → JWT |
| GET | `/api/auth/me` | Yes | Current user |

### Subjects
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| GET | `/api/subjects` | Yes | List all subjects |
| POST | `/api/subjects` | Yes | Create subject |
| PUT | `/api/subjects/:id` | Yes | Update subject |
| DELETE | `/api/subjects/:id` | Yes | Soft delete |

### Study
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| POST | `/api/study/complete` | Yes | Log completed session |
| GET | `/api/study/history` | Yes | Session history |
| GET | `/api/study/today` | Yes | Generated daily plan |

### Dashboard / Duck / Social
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| GET | `/api/dashboard` | Yes | Full dashboard data |
| GET | `/api/duck` | Yes | Duck state |
| POST | `/api/duck/update` | Yes | Update duck |
| GET | `/api/leaderboard?type=xp` | Yes | Rankings |
| POST | `/api/friends/add` | Yes | Add friend |
| GET | `/api/friends` | Yes | Friends list |

---

## 🦆 Duck Evolution System

| Level | Hours Required | Stage | Emoji |
|---|---|---|---|
| 1 | 0–5h | Baby | 🐣 |
| 2 | 5–15h | Young | 🐥 |
| 3 | 15–30h | Teen | 🦆 |
| 4 | 30–60h | Adult | 🦆✨ |
| 5 | 60h+ | Legendary | 👑🦆 |

**XP per minute by difficulty:**
- Easy: 2 XP/min × 1.0 = **2 XP/min**
- Medium: 2 XP/min × 1.5 = **3 XP/min**
- Hard: 2 XP/min × 2.0 = **4 XP/min**

---

## 📱 Study Plan Algorithm

The `StudyPlanService` generates a daily plan following these rules:
1. **Hard subjects first** — placed early in the session order
2. **Preference weighting** — liked subjects get 1.3× session count
3. **Anti-consecutive** — no two identical subjects back to back
4. **Target hours** — stops scheduling once daily target is reached
5. **Duration by difficulty** — Easy=30min, Medium=45min, Hard=60min

---

## 🍅 Pomodoro Mode

- Work: **25 minutes**
- Short break: **5 minutes**
- Long break (every 4th): **15 minutes**
- Pomodoro count tracked and saved per session

---

## 🏗 Architecture

### Client (Godot .NET)
- **Autoloads**: `ApiManager`, `AuthManager`, `GameManager`, `AudioManager`, `NavigationManager`
- **Scenes**: All UI built programmatically in C# (no scene editor required)
- **Navigation**: Centralized `NavigationManager` with history stack
- **Toasts**: `ToastNotification.Show(GetTree(), "msg", type)`
- **Loading**: `LoadingOverlay.Create()` — add/remove as needed

### Backend (Node.js)
- **JWT auth** with bcrypt password hashing
- **Rate limiting** on auth routes (10 req/15min)
- **Mongoose** with indexed queries for fast lookups
- **Services** layer: duck logic and plan generation are separate from controllers

---

## 🛠 Tech Stack

| Layer | Technology |
|---|---|
| Client | Godot 4.2 .NET, C# 10, .NET 6 |
| Backend | Node.js 18+, Express 4 |
| Database | MongoDB + Mongoose |
| Auth | JWT + bcryptjs |
| Validation | express-validator |
| Rate Limiting | express-rate-limit |

---

## 🚢 Deployment

### Backend (e.g. Railway / Render)
```bash
# Set environment variables in dashboard
# Build command: npm install
# Start command: npm start
```

### MongoDB
Use MongoDB Atlas free tier. Update `MONGODB_URI` in environment.

### Godot Mobile Export
1. Set up Android export template in Godot
2. Update `ApiManager.BaseUrl` to your production URL
3. Build → Export → Android APK

---

## 📌 Roadmap

- [ ] Push notifications (study reminders)
- [ ] OCR exam schedule import
- [ ] Real-time multiplayer study rooms
- [ ] AI coach (LLM-based motivation + plan adaptation)
- [ ] Duck accessories / shop system
- [ ] iOS export
- [ ] Steam release (casual productivity game)

---

## 🤝 Contributing

Pull requests welcome. Keep the architecture clean:
- Backend: controllers stay thin, logic goes in `services/`
- Client: UI logic in scene scripts, shared utils in `scripts/utils/`

---

## 📜 License

MIT — build great things 🦆
