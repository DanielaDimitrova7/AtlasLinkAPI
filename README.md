# AtlasLink (Backend Template)

ASP.NET Core Web API backend for the **AtlasLink** web application.

## Features implemented
- User registration & login (template: returns user payload; add JWT later)
- Trip posts (feed + details)
  - title, dates, cover image, description
  - multiple images
  - interested users (mark/unmark interest)
  - comments
  - complete trip + save visited places (for Google Maps rendering)
- Profile endpoint: my trips, interested trips, visited places
- In-app messages (email-like messaging between users)
- Admin moderation
  - new trip posts start as **Pending**
  - only **Approved** posts appear in the public feed
  - Admin can approve/reject trip posts and delete inappropriate comments

## Tech
- .NET 8
- EF Core (SQL Server)
- Swagger UI

## Run
```bash
cd AtlasLinkAPI
dotnet restore
dotnet run
```
Then open Swagger at `http://localhost:5011/swagger`.

### Default Admin (development/demo)
On first run, if there is no admin user in the database, the API seeds:
- username: `admin`
- password: `admin123`

Change/remove this in `Program.cs` when you add real authentication.

### Database & migrations (SQL Server)
The API uses **SQL Server** (connection string in `appsettings.json`) and runs `db.Database.Migrate()` on startup.

To create migrations:
```bash
cd AtlasLinkAPI
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Configuration
Connection string is in `appsettings.json`:
- Default (LocalDB): `Server=(localdb)\\mssqllocaldb;Database=AtlasLinkDb;...`

## API overview
- `POST /api/user/register`
- `POST /api/user/login`
- `GET /api/user/{id}`
- `GET /api/user/{id}/profile`

- `GET /api/trip/feed?page=1&pageSize=20`
- `GET /api/trip/{id}?viewerUserId=...` (optional; needed to view Pending/Rejected if owner/admin)
- `POST /api/trip`
- `PUT /api/trip/{id}`
- `POST /api/trip/{id}/images`
- `POST /api/trip/{tripId}/interest/{userId}`
- `DELETE /api/trip/{tripId}/interest/{userId}`
- `POST /api/trip/{tripId}/complete`
- `DELETE /api/trip/{id}?requesterUserId=...` (owner or admin)

- `GET /api/comment/trip/{tripId}`
- `POST /api/comment`
- `DELETE /api/comment/{id}?requesterUserId=...`  (owner or admin)

- `GET /api/place/user/{userId}`
- `GET /api/place/trip/{tripId}`

- `GET /api/message/inbox/{userId}`
- `GET /api/message/sent/{userId}`
- `POST /api/message`
- `POST /api/message/{messageId}/read`

### Admin moderation endpoints
- `GET /api/admin/trips/pending?adminUserId=...&page=1&pageSize=20`
- `POST /api/admin/trips/{tripId}/moderate`
  - body: `{ "adminUserID": 1, "moderationStatus": 1, "note": "..." }`
  - moderationStatus: `1=Approved`, `2=Rejected`
- `DELETE /api/admin/comments/{commentId}?adminUserId=...`

> Note: Authentication/authorization is intentionally minimal, to match the style of the provided example backend.
