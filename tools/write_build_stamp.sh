#!/bin/bash
# Writes the short git SHA the game falls back to when git is not available (an export).
root="$(cd "$(dirname "$0")/.." && pwd)"
sha="$(git -C "$root" rev-parse --short=7 HEAD 2>/dev/null | tr -d '[:space:]')"
if [ -z "$sha" ]; then   # no git (a source zip): keep the stamp the zip was made with
  sha="$(grep -o '"[0-9a-f]\{7\}"' "$root/scripts/Remiris/Core/BuildStamp.Generated.cs" 2>/dev/null | tr -d '"')"
  [ -z "$sha" ] && sha="unknown"
fi
cat > "$root/scripts/Remiris/Core/BuildStamp.Generated.cs" << EOF
namespace Remiris.Core;

/// <summary>Written by tools/write_build_stamp.sh before each compile. Fallback when git is absent.</summary>
static class BuildStampGenerated
{
    public const string Sha = "$sha";
}
EOF
