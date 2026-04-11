# Notion Backup

Automatically backs up Notion pages as Markdown files to a local folder, using n8n running in Docker.

## Setup

1. Copy `.env.example` to `.env` and set your folder path:
   ```
   GDRIVE_BACKUP_PATH=C:/Users/you/notion-backup
   ```

2. Add your Notion API credentials in n8n after first launch.

3. Start the container:
   ```bash
   docker compose up -d
   ```

n8n will be available at `http://localhost:5678`.

## How it works

The workflow runs every 15 minutes:

1. **Fetch all pages** — retrieves all pages from Notion via the API
2. **Filter changed pages** — skips archived/deleted pages and pages unchanged since the last run (tracked via n8n static data)
3. **Get page blocks** — fetches block content for each changed page
4. **Convert to Markdown** — converts blocks to a `.md` file with YAML frontmatter (title, notion ID, dates, URL)
5. **Write to disk** — saves the file to the mounted `/backup` folder

## Exporting workflow changes

After editing the workflow in the n8n UI, run this to save changes back to the file:

```bash
docker exec n8n n8n export:workflow --all --output=/workflows/notion-backup-workflow.json
```

## Files

| File | Description |
|------|-------------|
| `docker-compose.yml` | Runs n8n, mounts workflow files and backup folder |
| `.env` | Local config — Backup path (not committed) |
| `.env.example` | Template for `.env` |
| `workflows/notion-backup-workflow.json` | n8n workflow definition |
