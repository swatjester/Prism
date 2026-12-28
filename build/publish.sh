#!/usr/bin/env bash
set -euo pipefail
: "${GITHUB_SHA:?}" "${GITHUB_REPOSITORY:?}" "${TAG:?}" "${HASH:?}"
test "$(sha256sum Prism.dll | cut -d' ' -f1)" = "${HASH,,}"
sha256sum -c Prism.dll.sha256
test "$(gh api "repos/$GITHUB_REPOSITORY/commits/main" --jq .sha)" = "$GITHUB_SHA" || {
  echo "Main advanced. Verify the new head before releasing." >&2
  exit 1
}
test "$(gh api "repos/$GITHUB_REPOSITORY/git/matching-refs/tags/$TAG" --jq 'length')" = 0
gh release create "$TAG" Prism.dll Prism.dll.sha256 --repo "$GITHUB_REPOSITORY" --target "$GITHUB_SHA" --title "Prism $TAG" --notes-file "releases/$TAG.md" --latest
