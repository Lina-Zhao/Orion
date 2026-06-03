#!/bin/sh
# PostToolUse hook: auto-format/build the package matching the edited file.
# Reads the edited file path from $CLAUDE_TOOL_FILE_PATH (falls back to $1).
# Non-blocking: prints results but never fails the tool call.
set -u

f="${CLAUDE_TOOL_FILE_PATH:-${1:-}}"
[ -z "$f" ] && exit 0

root="$(cd "$(dirname "$0")/.." && pwd)"

case "$f" in
  *.cs)
    cd "$root" || exit 0
    dotnet format server/server.csproj --include "$f" 2>/dev/null
    dotnet build server/server.csproj --nologo -v q 2>&1 | grep -E "error|Build succeeded" | head -5
    ;;
  *.ts|*.tsx)
    case "$f" in
      */web/*)
        cd "$root/web" || exit 0
        pnpm exec eslint --fix "$f" 2>&1 | tail -5
        ;;
    esac
    ;;
esac
exit 0
