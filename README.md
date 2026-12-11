# Tilemgr

> A real-time collaborative tilemap editor built to explore distributed state management on the web.

![demo](assets/demo.gif)

---

## About

Tilemgr is a real-time collaborative tilemap editor. Create projects, edit together with other users, and export them.

The app is split into two independently deployable services that only talk to each other over HTTP and SignalR:

- **`front/`** — a static site (plain HTML/CSS/vanilla JS, no build step) served by nginx.
- **`back/`** — an ASP.NET Core (.NET 9) API backed by PostgreSQL (EF Core). It serves the REST API, the SignalR hub, Swagger/OpenAPI docs, and the uploaded tileset images.

Either side can be built, deployed, and hosted on its own origin. They are wired together purely through configuration:

- The front-end needs to know where the back-end lives (`API_BASE_URL` + `HUB_PATH`). At container start, an entrypoint script generates `js/config.js` from those variables, so pointing the front-end at a new back-end is a restart, not a rebuild.
- The back-end needs to know which front-end origin to allow through CORS (`FRONT_ORIGIN`).

The app leverages the following technologies:

- C#, .NET 9, ASP.NET Core (minimal APIs)
- SignalR for real-time collaboration (the hub runs over the WebSocket transport, with automatic fallback and reconnection)
- EntityFramework Core (EF Core), LINQ, Npgsql
- PostgreSQL
- OpenAPI/Swagger (Swashbuckle)
- nginx (front-end hosting), Docker

## Getting started

### 1. Clone the repo

```bash
git clone https://github.com/garipew/tilemgr
cd tilemgr
```

### 2. Run the back-end with Docker

```bash
cd back
docker compose up --build
```

This starts PostgreSQL, applies the EF Core migrations (the `migrate` service retries until the database is up), and serves the API on <http://localhost:5273>.

### 3. Run the front-end with Docker

In a second terminal:

```bash
cd front
docker compose up --build
```

Then open the application on <http://localhost:8080> in your browser.

Interactive API documentation is available at <http://localhost:5273/swagger>.

The defaults assume both services run on `localhost` (front-end on `:8080`, back-end on `:5273`). If you host them on different origins, set `FRONT_ORIGIN` on the back-end and `API_BASE_URL` on the front-end so they point at each other — see [Configuration](#configuration).

### Running locally without Docker

**Back-end** — requires the .NET 9 SDK and a reachable PostgreSQL. Point `ConnectionStrings__TilemgrContext` at your database (or edit `appsettings.json`), then from `back/`:

```bash
dotnet tool install --global dotnet-ef --version 9.*   # once, if the tool is missing
dotnet ef database update --project Infra --startup-project Presentation --context TilemgrDbContext
ASPNETCORE_URLS=http://localhost:5273 dotnet run --project Presentation --no-launch-profile
```

**Front-end** — it is just static files; serve `front/` with any static server. The committed `front/js/config.js` defaults to a back-end on `http://localhost:5273` for local development. Note the routes `/tilemaps`, `/tilemaps/new`, and `/tilemaps/{id}` rely on the fallback rules in `front/nginx.conf` (used by the Docker image), so a bare file server needs equivalent rewrites to those pages.

## Configuration

### Front-end (`front/compose.yaml`)

| Variable | Default | Purpose |
| --- | --- | --- |
| `API_BASE_URL` | `http://localhost:5273` | URL the browser uses to reach the back-end API. Leave empty to keep requests on the front-end origin (e.g. behind a shared reverse proxy). |
| `HUB_PATH` | `/hubs/tilemaps` | SignalR hub path on the API. |
| `FRONT_PORT` | `8080` | Host port the site is published on. |
| `FRONT_IMAGE` | `tilemgr-front:latest` | Image name/tag used by Compose. |

`API_BASE_URL` and `HUB_PATH` are written into `js/config.js` when the container starts.

### Back-end (`back/compose.yaml`)

| Variable | Default | Purpose |
| --- | --- | --- |
| `FRONT_ORIGIN` | `http://localhost:8080` | Front-end origin allowed by CORS. Keep it in sync with where the front-end is actually served from. |
| `DB_USER` / `DB_PASSWORD` | `tilemgr` / `tilemgr` | PostgreSQL credentials (also used to build the API's connection string). |

## How real-time editing works

Tile edits are pushed instantly to everyone editing the same tilemap via a SignalR hub at `/hubs/tilemaps` (back-end route, `HUB_PATH` on the front-end):

- **Client → server:** `JoinTilemap(id)` when entering a tilemap, then `UpdateTile(x, y, tile)` for every tile change.
- **Server → clients:**
  - `TilemapState` — the full tilemap (including the run-length-encoded map) sent to the caller on join/rejoin.
  - `TileUpdated(x, y, tile)` — broadcast to the tilemap's group, sender included.
  - `TileUpdateRejected(code, x, y, detail)` — sent only to the caller when an edit is invalid (e.g. out of bounds), so the client can revert its optimistic update. `code` is a stable machine-readable error code like the REST API's ProblemDetails.
- The connection reconnects automatically and rejoins the current tilemap.

Everything else (creating, listing, fetching, deleting, exporting) goes through the REST API documented in Swagger at `/swagger`.

## Export format

Exports are downloaded from `GET /tilemaps/{id}/export` as a ZIP archive named after the tilemap title (e.g. `<title>.zip`). It contains exactly two things:

- **`tilemap.json`** — the manifest. It has the same shape as `GET /tilemaps/{id}`:

  ```json
  {
    "id": 42,
    "createdAt": "2026-12-11T10:00:00Z",
    "title": "Dungeon level 1",
    "tileWidth": 16,
    "tileHeight": 16,
    "tileCount": 128,
    "mapWidth": 32,
    "mapHeight": 24,
    "tilesetPath": "tileset.png",
    "map": [{ "count": 255, "tile": 0 }, { "count": 13, "tile": 7 }]
  }
  ```

  - `map` is **run-length encoded**: `[{ "count": n, "tile": t }]` entries in row-major order. `count` is at most 255, `tile` is `0` for an empty cell or a 1-based index into the tileset. Expand the runs to recover the `mapWidth` × `mapHeight` grid.
  - In the manifest, `tilesetPath` is the name of the tileset entry inside the archive (unlike the live API, where it is a `/uploads/tilesets/...` URL).

- **The tileset image** (`tileset.png`, named after the stored file's extension) — the PNG uploaded at creation time, unchanged. Slice it into `tileWidth` × `tileHeight` tiles in row-major order; tile `1` is the top-left tile.

So a consumer just unzips the archive, loads the image named by `tilesetPath`, expands the runs, and has the complete map plus its artwork. The format was designed with the full cycle of the tool in mind: an editor is only useful if you can consume its output.

## Contributing

Issues and pull requests are welcomed. From `back/`, `dotnet test Test/Test.csproj` runs the back-end test suite.

## License

This project is licensed under MIT license.
