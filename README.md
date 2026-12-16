# Inventory Management (ASP.NET Core 8, no database)

Minimal Web API + built-in static files (`wwwroot`). Data `data/inventory.json` me save hota hai.

## Run
```bash
dotnet run
```

## API
| Method | URL | Kaam |
|---|---|---|
| GET | `/api/items?q=` | List / search |
| GET | `/api/items/{id}` | Ek item |
| POST | `/api/items` | Naya item |
| PUT | `/api/items/{id}` | Update |
| PATCH | `/api/items/{id}/stock` | `{"delta": 5}` |
| DELETE | `/api/items/{id}` | Delete |

## Git
```bash
git init -b main
git add . && git commit -m "Initial commit"
git remote add origin <repo-url>
git push -u origin main
```

## CI/CD (GitHub Actions)
- `ci.yml`: push/PR par restore, build, test, publish artifact, Docker build check.
- `deploy.yml`: `main` push par publish, rsync (SSH) se server par upload, `systemctl restart`.

### Server setup (ek baar)
```bash
sudo bash deploy/setup-server.sh <deploy-user>
```
Apache reverse proxy: `ProxyPass / http://127.0.0.1:5000/`

### GitHub Secrets (Settings > Secrets and variables > Actions)
| Secret | Example |
|---|---|
| `SSH_HOST` | `203.0.113.10` |
| `SSH_USER` | `deploy` |
| `SSH_PRIVATE_KEY` | private key ka poora content |
| `SSH_PORT` | `22` (optional) |
| `DEPLOY_PATH` | `/var/www/inventoryapp` |

> `data/` folder rsync se exclude hai, isliye deploy par inventory data safe rehta hai.

## Docker
```bash
docker build -t inventory-app .
docker run -p 8080:8080 -v inventory-data:/app/data inventory-app
```
