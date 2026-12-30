#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C
: "${DOTNET_ROOT:?Set DOTNET_ROOT to the .NET 10.0.100 SDK directory}"
api=${1:-.genie/src/Genie.Plugins.Abstractions}
(cd "$api" && sha256sum -c -) < build/contract.sha256
mkdir -p out
csc=("$DOTNET_ROOT/dotnet" "$DOTNET_ROOT/sdk/10.0.100/Roslyn/bincore/csc.dll" -noconfig -warnaserror+)
refs=()
for file in "$DOTNET_ROOT"/packs/Microsoft.NETCore.App.Ref/10.0.0/ref/net10.0/*.dll; do refs+=("-reference:$file"); done
grep '^global using ' CompilerInputs.cs >out/Contract.cs
echo '[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]' >>out/Contract.cs
"${csc[@]}" -target:library -nostdlib+ -nullable:enable -out:out/Genie.Plugins.Abstractions.dll "${refs[@]}" out/Contract.cs "$api"/{IGameStateView,IGeniePlugin,IPluginHost}.cs
"${csc[@]}" @build/plugin.rsp -reference:out/Genie.Plugins.Abstractions.dll "${refs[@]}"
sha256sum Prism.dll
for test in BriefChecks StartupChecks; do
  "${csc[@]}" -nostdlib+ -nullable:enable -out:out/check.dll "${refs[@]}" CompilerInputs.cs source/{Brief,Palette,Combat,Startup,People}.cs "tests/$test.cs.txt"
  echo '{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' >out/check.runtimeconfig.json
  "$DOTNET_ROOT/dotnet" out/check.dll
done
for test in tests/*.cjs; do node "$test"; done
core="$(dirname "$api")/Genie.Core"
"${csc[@]}" -nostdlib+ -nullable:enable -out:out/check.dll "${refs[@]}" CompilerInputs.cs \
  -reference:out/Genie.Plugins.Abstractions.dll -resource:source/Editor.html,Editor.html \
  source/*.cs tests/RecoveryChecks.cs.txt \
  "$core"/{Classes/ClassEngine,Highlights/HighlightRule,Highlights/HighlightEngine,Diagnostics/RegexSafety,Persistence/RuleScope,Substitutes/SubstituteEngine}.cs
test_home=$(mktemp -d)
trap 'rm -rf -- "$test_home"' EXIT
HOME="$test_home" PRISM_TEST_HOME="$test_home" "$DOTNET_ROOT/dotnet" out/check.dll
