# StudyDuck — Deployment Guide

## Option A: Docker Compose (Recommended)

```bash
# Clone and configure
git clone https://github.com/yourname/studyduck
cd StudyDuck

# Set secrets
cp server/.env.example server/.env
nano server/.env   # Set JWT_SECRET and ALLOWED_ORIGINS

# Launch everything
docker-compose up -d

# Seed demo data (optional)
docker-compose exec api node seed/seed.js

# View logs
docker-compose logs -f api
```

**Services:**
- API: `http://localhost:3000`
- MongoDB: `localhost:27017`

---

## Option B: Manual Setup

### Prerequisites
- Node.js ≥ 18
- MongoDB ≥ 6 (local or Atlas)

### Steps
```bash
cd server
npm install
cp .env.example .env
# Edit .env with your values
npm start
```

---

## Option C: Cloud Deployment

### Railway (simplest)
1. Push to GitHub
2. New project → Deploy from GitHub → select `server/` root
3. Add MongoDB plugin or use Atlas
4. Set env vars in Railway dashboard
5. Deploy

### Render
1. New Web Service → connect repo → Root Dir: `server`
2. Build: `npm install` / Start: `node server.js`
3. Add MongoDB Atlas connection string

### MongoDB Atlas (free tier)
1. [cloud.mongodb.com](https://cloud.mongodb.com) → Create free cluster
2. Get connection string → set as `MONGODB_URI`
3. Whitelist `0.0.0.0/0` for cloud access

---

## Godot Client — Pointing to Production

In `autoload/ApiManager.cs`:
```csharp
private string _baseUrl = "https://your-api.railway.app/api";
```

Or let users configure it in Settings screen (already built).

---

## Android APK Export

1. Install Android SDK + NDK via Android Studio
2. In Godot: Editor → Export → Android
3. Set `package/unique_name` to `app.studyduck.mobile`
4. Generate keystore: `keytool -genkey -v -keystore studyduck.keystore ...`
5. Export → `StudyDuck.apk`

### For Google Play
- Use `.aab` format instead of `.apk`
- `export_format = 1` in `export_presets.cfg`

---

## Windows Build

1. Godot: Editor → Export → Windows Desktop
2. Download export templates (one-click in Godot)
3. Export → `StudyDuck.exe`

---

## Production Checklist

- [ ] Change `JWT_SECRET` to a random 64-char string
- [ ] Set `NODE_ENV=production`
- [ ] Use HTTPS in production (`ALLOWED_ORIGINS=https://...`)
- [ ] Enable MongoDB authentication
- [ ] Set rate limits appropriately
- [ ] Enable Godot release build (no debug symbols)
- [ ] Test offline queue sync
- [ ] Configure log aggregation (e.g., Logtail, Papertrail)

---

## Environment Variables Reference

| Variable | Default | Description |
|---|---|---|
| `PORT` | `3000` | API listen port |
| `NODE_ENV` | `development` | `development` or `production` |
| `MONGODB_URI` | `mongodb://localhost:27017/studyduck` | MongoDB connection |
| `JWT_SECRET` | — | **Required.** 64-char random string |
| `JWT_EXPIRES_IN` | `7d` | Token lifetime |
| `ALLOWED_ORIGINS` | `http://localhost:8080` | CORS whitelist (comma-separated) |
| `AUTH_RATE_LIMIT_MAX` | `10` | Max auth attempts per 15min |
| `RATE_LIMIT_MAX` | `100` | General rate limit per 15min |
