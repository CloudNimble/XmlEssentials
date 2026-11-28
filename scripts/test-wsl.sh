#!/usr/bin/env bash
# Run the XmlEssentials test suite inside WSL from a Linux-filesystem clone.
# Invoked by scripts/test-wsl.ps1, or directly from that clone:
#   bash scripts/test-wsl.sh
#   bash scripts/test-wsl.sh --coverage
#   bash scripts/test-wsl.sh --filter FullyQualifiedName~XmlAotPublishTests
set -euo pipefail

configuration='Release'
coverage=0
filter=''

while [[ $# -gt 0 ]]
do
	case "$1" in
		-c|--configuration)
			configuration="$2"
			shift 2
			;;
		--coverage)
			coverage=1
			shift
			;;
		--filter)
			filter="$2"
			shift 2
			;;
		-h|--help)
			sed -n '2,8p' "$0"
			exit 0
			;;
		*)
			echo "Unknown argument: $1" >&2
			exit 1
			;;
	esac
done

root="$(cd "$(dirname "$0")/.." && pwd)"
src="$root/src"
cd "$src"

if [[ "$root" == /mnt/* ]]
then
	echo "This clone is on drvfs ($root). Use a Linux-filesystem path such as ~/src/XmlEssentials." >&2
	exit 1
fi

if [[ "$coverage" -eq 1 && -n "$filter" ]]
then
	echo "Do not combine --coverage with --filter: named Cobertura files must come from the full suite." >&2
	exit 1
fi

if [[ "$coverage" -eq 1 ]]
then
	coverage_dir="$root/artifacts/coverage"
	rm -rf "$coverage_dir"
	mkdir -p "$coverage_dir"
	dotnet build CloudNimble.XmlEssentials.slnx --configuration "$configuration"
	runs=(
		'CloudNimble.XmlEssentials.Tests net10.0'
		'CloudNimble.XmlEssentials.Tests net11.0'
		'CloudNimble.XmlEssentials.Tests.Samples net10.0'
		'CloudNimble.XmlEssentials.Tests.Samples net11.0'
	)
	for run in "${runs[@]}"
	do
		project="${run%% *}"
		tfm="${run##* }"
		output="$coverage_dir/${project}-${tfm}.cobertura.xml"
		settings="$project/coverage.settings.xml"
		args=(
			test "$project/$project.csproj"
			--configuration "$configuration"
			--no-build
			-f "$tfm"
			--coverage
			--coverage-output-format cobertura
			--coverage-output "$output"
		)
		if [[ -f "$settings" ]]
		then
			args+=(--coverage-settings "$(realpath "$settings")")
		fi
		echo "dotnet ${args[*]}"
		dotnet "${args[@]}"
		if [[ ! -f "$output" ]]
		then
			echo "Cobertura file was not written: $output" >&2
			exit 1
		fi
	done
	cd "$root"
	dotnet tool restore
	dotnet dotcov check "$coverage_dir/CloudNimble.XmlEssentials.Tests-net10.0.cobertura.xml" --min-line 100 --min-branch 100 --exclude-test-code --exclude-generated --no-color
	dotnet dotcov check "$coverage_dir/CloudNimble.XmlEssentials.Tests-net11.0.cobertura.xml" --min-line 100 --min-branch 100 --exclude-test-code --exclude-generated --no-color
	dotnet dotcov check "$coverage_dir/CloudNimble.XmlEssentials.Tests.Samples-net10.0.cobertura.xml" --min-line 97.5 --min-branch 93 --exclude-test-code --exclude-generated --no-color
	dotnet dotcov check "$coverage_dir/CloudNimble.XmlEssentials.Tests.Samples-net11.0.cobertura.xml" --min-line 97.5 --min-branch 93 --exclude-test-code --exclude-generated --no-color
else
	args=(test CloudNimble.XmlEssentials.slnx --configuration "$configuration")
	if [[ -n "$filter" ]]
	then
		args+=(--filter "$filter")
	fi
	echo "dotnet ${args[*]}"
	dotnet "${args[@]}"
fi
