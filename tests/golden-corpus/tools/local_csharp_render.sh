#!/usr/bin/env bash
# Plays scenario scripts on the C# engine on a machine that cannot restore NuGet packages: the current sources of the
# player and the sound engine are compiled into one throwaway program, against the third-party DLLs of a build of Sholto
# that is already on the machine. CI (the same-sound job) is the reference; this is for making renders locally.
#
#   local_csharp_render.sh <dll folder> <libminiaudio.so> <out folder> <script.json | scripts folder>
#
# <dll folder> holds SoundFlow.dll, NAudio*.dll, NLayer*.dll and Microsoft.Extensions.*.dll.
set -euo pipefail

if [ $# -ne 4 ]; then sed -n '2,8p' "$0"; exit 2; fi
repo=$(cd "$(dirname "$0")/../../.." && pwd)
dlls=$(realpath "$1")
miniaudio=$(realpath "$2")
out=$(realpath -m "$3")
input=$(realpath "$4")
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

bench="$repo/tools/Sholto.Interface.Bench"
{
  echo '<Project Sdk="Microsoft.NET.Sdk">'
  echo '  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>'
  echo '    <ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><AllowUnsafeBlocks>true</AllowUnsafeBlocks>'
  echo '    <InvariantGlobalization>true</InvariantGlobalization><AssemblyName>play-script</AssemblyName></PropertyGroup>'
  echo '  <ItemGroup>'
  for project in Sholto.Data Sholto.Music Sholto.App.Dsp Sholto.App.Analysis Sholto.App.Audio; do
    echo "    <Compile Include=\"$repo/src/$project/**/*.cs\" Exclude=\"$repo/src/$project/bin/**;$repo/src/$project/obj/**\" />"
  done
  echo "    <Compile Include=\"$bench/Scripts/*.cs\" />"
  echo "    <Compile Include=\"$bench/Rendering/NoOpAudioFileDecoder.cs\" />"
  for name in SoundFlow NAudio NAudio.Core NAudio.Midi NLayer NLayer.NAudioSupport Microsoft.Extensions.Options \
      Microsoft.Extensions.Primitives Microsoft.Extensions.DependencyInjection.Abstractions; do
    if [ -f "$dlls/$name.dll" ]; then echo "    <Reference Include=\"$name\" HintPath=\"$dlls/$name.dll\" />"; fi
  done
  echo '  </ItemGroup>'
  echo '</Project>'
} > "$work/play-script.csproj"

cat > "$work/Program.cs" <<'CS'
using Sholto.Data.Logging;
using Sholto.Interface.Bench.Scripts;

return new PlayScriptCommandFactory(new QuietLogFactory()).Create(Console.Out).Run(args);

internal sealed class QuietLogFactory : ILogFactory
{
    public ILog Create(string tag) => new QuietLog();
}

internal sealed class QuietLog : ILog
{
    public void Write(LogLevel level, string message) { }
}
CS
dotnet build "$work/play-script.csproj" -c Release -nologo -o "$work/bin" -maxcpucount:2
cp "$miniaudio" "$work/bin/libminiaudio.so"
dotnet "$work/bin/play-script.dll" "$input" --out "$out"
