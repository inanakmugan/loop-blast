"""Prints a markdown table of line coverage per assembly from Cobertura files.

Usage: python3 ci/coverage_summary.py <results-directory>
Reads every coverage.cobertura.xml below the directory (written by
coverlet.collector) and prints one row per assembly, for the GitHub Actions
job summary. Standard library only.
"""

import pathlib
import sys
import xml.etree.ElementTree as ET

ASSEMBLIES = [
    "LoopBlast.Core",
    "LoopBlast.Simulation",
    "LoopBlast.Solver",
    "LoopBlast.Serialization",
    "LoopBlast.Meta",
    "LoopBlast.Platform",
]


def collect(results_dir):
    """Returns {assembly: {(file, line): hits}}, taking the highest hit count per line."""
    lines = {}
    files = sorted(pathlib.Path(results_dir).rglob("coverage.cobertura.xml"))
    if not files:
        sys.exit(f"No coverage.cobertura.xml found under {results_dir}")
    for path in files:
        for package in ET.parse(path).getroot().iter("package"):
            per_assembly = lines.setdefault(package.get("name"), {})
            for cls in package.iter("class"):
                filename = cls.get("filename")
                for line in cls.iter("line"):
                    key = (filename, int(line.get("number")))
                    per_assembly[key] = max(per_assembly.get(key, 0), int(line.get("hits")))
    return lines


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    lines = collect(sys.argv[1])
    print("## Line coverage")
    print()
    print("| Assembly | Covered | Lines | Coverage |")
    print("| --- | ---: | ---: | ---: |")
    total_covered = total_lines = 0
    for name in ASSEMBLIES:
        per_assembly = lines.get(name, {})
        count = len(per_assembly)
        covered = sum(1 for hits in per_assembly.values() if hits > 0)
        total_covered += covered
        total_lines += count
        percent = f"{100.0 * covered / count:.1f}%" if count else "no executable lines"
        print(f"| {name} | {covered} | {count} | {percent} |")
    percent = f"{100.0 * total_covered / total_lines:.1f}%" if total_lines else "n/a"
    print(f"| **Total** | **{total_covered}** | **{total_lines}** | **{percent}** |")


if __name__ == "__main__":
    main()
