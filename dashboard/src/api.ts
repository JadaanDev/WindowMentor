import type { BraveSettings, BraveState, BraveWorkspace, DashboardState, DockConfig } from "./types";

export async function fetchDashboardState(): Promise<DashboardState> {
  const res = await fetch("/api/state");
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  return res.json();
}

export async function saveDashboardConfig(config: DockConfig): Promise<{ ok: boolean; config?: DockConfig }> {
  const res = await fetch("/api/config", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(config),
  });
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  return res.json();
}

export async function focusWindow(hwnd: number): Promise<void> {
  await fetch("/api/focus", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ hwnd }),
  });
}

export async function togglePrivacyProcess(process: string): Promise<{ ok: boolean; hiddenProcesses?: string[] }> {
  const res = await fetch("/api/privacy/toggle", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ process }),
  });
  return res.json();
}

export async function fetchBraveState(): Promise<BraveState> {
  const res = await fetch("/api/brave/state");
  if (!res.ok) throw new Error(`HTTP ${res.status}`);
  return res.json();
}

export async function sendBraveCommand(action: string, payload: Record<string, unknown> = {}): Promise<{ ok: boolean; error?: string }> {
  const res = await fetch("/api/brave/command", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ action, payload }),
  });
  return res.json();
}

export async function saveBraveSettings(settings: Partial<BraveSettings>): Promise<{ ok: boolean; state?: BraveState }> {
  const res = await fetch("/api/brave/settings", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(settings),
  });
  return res.json();
}

export async function rotateBraveToken(): Promise<{ ok: boolean; token: string }> {
  const res = await fetch("/api/brave/pair", { method: "POST" });
  return res.json();
}

export async function saveBraveWorkspaces(workspaces: BraveWorkspace[]): Promise<{ ok: boolean; workspaces: BraveWorkspace[] }> {
  const res = await fetch("/api/brave/workspaces", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ workspaces }),
  });
  return res.json();
}

export class McpClient {
  private sessionId: string | null = null;
  private idCounter = 1;

  reset() {
    this.sessionId = null;
  }

  async call<T = Record<string, unknown>>(method: string, params: Record<string, unknown>): Promise<T> {
    const headers: Record<string, string> = { "Content-Type": "application/json" };
    if (this.sessionId) headers["Mcp-Session-Id"] = this.sessionId;

    const res = await fetch("/api/mcp", {
      method: "POST",
      headers,
      body: JSON.stringify({
        jsonrpc: "2.0",
        id: this.idCounter++,
        method,
        params,
      }),
    });

    if (!res.ok) throw new Error(`MCP HTTP ${res.status}`);
    const sid = res.headers.get("Mcp-Session-Id");
    if (sid) this.sessionId = sid;

    const text = await res.text();
    const sseMatch = text.match(/^data:\s*(\{.*\})/m);
    const parsed = sseMatch ? JSON.parse(sseMatch[1]) : JSON.parse(text);

    if (parsed.result?.structuredContent) return parsed.result.structuredContent as T;
    if (parsed.result?.content?.[0]?.text) return JSON.parse(parsed.result.content[0].text) as T;
    return (parsed.result ?? parsed) as T;
  }

  async tool<T = Record<string, unknown>>(name: string, args: Record<string, unknown>): Promise<T> {
    return this.call<T>("tools/call", { name, arguments: args });
  }
}

export const mcpClient = new McpClient();
