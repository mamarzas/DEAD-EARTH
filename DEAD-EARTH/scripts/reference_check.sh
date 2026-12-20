#!/usr/bin/env bash
# Optional static C# API check. It does NOT run the Editor or replace GameCI.
set -euo pipefail
cd "$(dirname "$0")/.."
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
nuget=https://api.nuget.org/v3-flatcontainer
curl -fsSL https://nuget.bepinex.dev/v3/package/unityengine.modules/6000.7.1/unityengine.modules.6000.7.1.nupkg -o "$tmp/ref.zip"
unzip -oq "$tmp/ref.zip" 'lib/net45/*' -d "$tmp/refs"
find "$tmp/refs/lib/net45" -name '*.dll' | sed 's/^/-r:/' > "$tmp/api.rsp"
echo '-r:/usr/lib/mono/4.5/Facades/netstandard.dll' >> "$tmp/api.rsp"
curl -fsSL "$nuget/microsoft.net.compilers.toolset/4.12.0/microsoft.net.compilers.toolset.4.12.0.nupkg" -o "$tmp/csc.zip"
unzip -oq "$tmp/csc.zip" 'tasks/net472/*' -d "$tmp/csc"
compile=(mono "$tmp/csc/tasks/net472/csc.exe" -nologo -nowarn:0649 -langversion:9 "@$tmp/api.rsp")
git clone -q --depth 1 -b 6000.7 https://github.com/Unity-Technologies/uGUI.git "$tmp/ui"
find "$tmp/ui/com.unity.ugui/Runtime/UGUI" -name '*.cs' -print0 | xargs -0 "${compile[@]}" -unsafe -target:library -out:"$tmp/UnityEngine.UI.dll"
echo "-r:$tmp/UnityEngine.UI.dll" >> "$tmp/api.rsp"
mono "$tmp/csc/tasks/net472/csc.exe" -nologo -target:library -out:"$tmp/DeadEarth.Online.dll" Assets/Online/{Core,Lobby,Networking,Players,Sessions,UI}/*.cs
echo "-r:$tmp/DeadEarth.Online.dll" >> "$tmp/api.rsp"
for mode in UNITY_ANDROID UNITY_STANDALONE; do
    "${compile[@]}" -target:library -define:"$mode" -out:"$tmp/DeadEarth.Runtime.dll" Assets/Scripts/*/*.cs
    echo "Compiled runtime: $mode API surface"
done
refs=https://raw.githubusercontent.com/needle-mirror
mkdir -p "$tmp/attributes" "$tmp/tests"
curl -fsSL "$refs/com.unity.ext.nunit/master/net40/unity-custom/nunit.framework.dll" -o "$tmp/tests/nunit.framework.dll"
for attr in UnityTestAttribute UnitySetUpAttribute UnityTearDownAttribute UnityCombinatorialStrategy; do
    curl -fsSL "$refs/com.unity.test-framework/master/UnityEngine.TestRunner/NUnitExtensions/Attributes/$attr.cs" -o "$tmp/attributes/$attr.cs"
done
tests=(-target:library -r:"$tmp/DeadEarth.Runtime.dll" -r:"$tmp/tests/nunit.framework.dll")
"${compile[@]}" "${tests[@]}" -out:"$tmp/Play.dll" Assets/Tests/PlayMode/*.cs "$tmp/attributes/"*.cs
"${compile[@]}" "${tests[@]}" -out:"$tmp/Edit.dll" Assets/Tests/EditMode/*.cs
echo 'Test assemblies compiled against reference APIs. No Unity tests run.'
for name in nunit nunitlite; do
    curl -fsSL "$nuget/$name/3.13.3/$name.3.13.3.nupkg" -o "$tmp/$name.zip"
    unzip -oq "$tmp/$name.zip" 'lib/net45/*.dll' -d "$tmp/testlib"
done
echo 'public class Program { public static int Main(string[] args)=>new NUnitLite.AutoRun().Execute(args); }' > "$tmp/Run.cs"
"${compile[@]}" -target:exe -out:"$tmp/Catalog.exe" -r:"$tmp/DeadEarth.Runtime.dll" -r:"$tmp/testlib/lib/net45/nunit.framework.dll" -r:"$tmp/testlib/lib/net45/nunitlite.dll" Assets/Tests/EditMode/*.cs "$tmp/Run.cs"
MONO_PATH="$tmp/refs/lib/net45:$tmp/testlib/lib/net45" mono "$tmp/Catalog.exe" --workers=0 --noresult --test=DeadEarth.Tests.Contracts.CatalogHasDistinctMissionsObjectivesAndChoices
mono "$tmp/csc/tasks/net472/csc.exe" -nologo -target:exe -out:"$tmp/OnlineChecks.exe" -r:"$tmp/DeadEarth.Online.dll" -r:"$tmp/testlib/lib/net45/nunit.framework.dll" -r:"$tmp/testlib/lib/net45/nunitlite.dll" Assets/Online/Tests/*.cs "$tmp/Run.cs"
MONO_PATH="$tmp/testlib/lib/net45" mono "$tmp/OnlineChecks.exe" --workers=0 --noresult