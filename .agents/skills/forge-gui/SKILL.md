---
name: forge-gui
description: >
  Connects to and uses Forge GUI (forgegui.com/mcp) via the `forge-mcp` MCP server in Antigravity
  and Codex. Use when designing, generating, inspecting, or iterating on game UI/GUI layouts,
  widgets, or assets through Forge GUI.
---

# Forge GUI (`forge-mcp`)

Remote MCP server at `https://forgegui.com/mcp` for Forge GUI workflows.

## Setup

### Antigravity
```bash
agy mcp add --header "Authorization: Bearer <YOUR_FORGE_TOKEN>" forge-mcp https://forgegui.com/mcp
```

### Codex (`~/.codex/config.toml`)
```toml
[mcp_servers.forge-mcp]
url = "https://forgegui.com/mcp"

[mcp_servers.forge-mcp.http_headers]
Authorization = "Bearer <YOUR_FORGE_TOKEN>"
```

## Usage

- Use the `forge-mcp` MCP tools directly when available in the session.
- If `forge-mcp` tools are not yet loaded, restart or reload the Antigravity/Codex session after adding the MCP config.
