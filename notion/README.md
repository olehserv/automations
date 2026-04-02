# Notion Backup

Automatically backs up Notion pages as Markdown files to a local Google Drive folder, using n8n running in Docker.

## Setup

1. Copy `.env.example` to `.env` and set your Google Drive folder path:
   ```
   GDRIVE_BACKUP_PATH=C:/Users/you/Google Drive/My Drive/notion-backup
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
5. **Write to disk** — saves the file to the mounted `/backup` folder (your Google Drive path)

## Files

| File | Description |
|------|-------------|
| `docker-compose.yml` | Runs n8n, mounts workflow files and backup folder |
| `.env` | Local config — Google Drive path (not committed) |
| `.env.example` | Template for `.env` |
| `workflows/notion-backup-workflow.json` | n8n workflow definition |
