#!/usr/bin/env bash
# Simulate GitHub locally. Never use a real token or CLI.
set -euo pipefail
export GITHUB_SHA=aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa
export TAG=v0.0.0 HASH=$(cut -d' ' -f1 Prism.dll.sha256)
export GITHUB_REPOSITORY=example/fixture
unset GH_TOKEN GITHUB_TOKEN
gh() {
  case "$1 $2" in
    "api repos/example/fixture/commits/main") echo "$head" ;;
    "api repos/example/fixture/git/matching-refs/tags/$TAG") echo "$existing" ;;
    "release create")
      [[ "$3" == "$TAG" && " $* " == *" --target $GITHUB_SHA "* ]] || return 1
      echo "Release target verified" ;;
    *) return 1 ;;
  esac
}
export -f gh
export head="$GITHUB_SHA" existing=0
bash build/publish.sh | grep -Fx 'Release target verified'
if head=bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb bash build/publish.sh; then exit 1; fi
if existing=1 bash build/publish.sh; then exit 1; fi
