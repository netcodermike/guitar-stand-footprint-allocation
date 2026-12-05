"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True, timeout=20)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

by_guitar = {record["guitar"]: record for record in report["assignments"]}
assert report["matched"] == 3 and report["unusedStands"] == ["Spare"]
assert by_guitar["Alto"]["stand"] == "Compact" and by_guitar["Alto"]["clearanceMm"] == 10
assert by_guitar["Widebody"]["stand"] == "Wide" and by_guitar["Widebody"]["compatible"] == ["Wide"]
assert by_guitar["Nickel"]["stand"] == "Cradle"
assert by_guitar["Sunburst"]["status"] == "contended" and by_guitar["Travel"]["status"] == "no-fit"
edge = variant({"guitars": [sample["guitars"][0]], "stands": [
    {"id": "Exact", "profile": "solid", "maxWidthMm": 300}]})
assert edge["assignments"][0]["clearanceMm"] == 0
assert variant({"guitars": [], "stands": sample["stands"]})["matched"] == 0
assert "unique IDs" in variant({"guitars": [sample["guitars"][0]] * 2, "stands": []}, 2)
print("Sample, edge case and invalid input checks passed.")
