"""Accept only a successful, same-repository export with unchanged Unity inputs."""
import json
import os
from pathlib import Path
import re
import subprocess
import sys


def api(path):
    return json.loads(subprocess.check_output(["gh", "api", path], text=True))


def validate_comparison(source, comparison):
    if comparison.get("base_commit", {}).get("sha") != source or comparison.get("merge_base_commit", {}).get("sha") != source:
        raise RuntimeError("Export source must be an ancestor of the packaging checkout")
    if comparison.get("status") not in ("ahead", "identical") or comparison.get("total_commits", 0) > 250:
        raise RuntimeError("Export comparison cannot be proven complete")
    files = comparison.get("files", [])
    if len(files) >= 300:
        raise RuntimeError("Changed-file listing may be truncated")
    for item in files:
        for name in (item.get("filename", ""), item.get("previous_filename", "")):
            if name.split("/", 1)[0] in ("Assets", "Packages", "ProjectSettings"):
                raise RuntimeError("Unity inputs changed since export: " + name)


def resolve(repo, run_id, current):
    if not re.fullmatch(r"[0-9]+", run_id):
        raise RuntimeError("Export run ID must be numeric")
    run = api(f"repos/{repo}/actions/runs/{run_id}")
    if run.get("head_repository", {}).get("full_name") != repo or run.get("path") != ".github/workflows/ios.yml":
        raise RuntimeError("Export must come from this repository's iOS workflow")
    source = run["head_sha"]
    if not re.fullmatch(r"[0-9a-f]{40}", source):
        raise RuntimeError("Invalid export source SHA")
    jobs = api(f"repos/{repo}/actions/runs/{run_id}/jobs")["jobs"]
    if not any(job["name"] == "unity" and job["conclusion"] == "success" for job in jobs):
        raise RuntimeError("Source run has no successful Unity export")
    number = run["run_number"]
    artifacts = api(f"repos/{repo}/actions/runs/{run_id}/artifacts")["artifacts"]
    if not any(a["name"] == f"xcode-project-{number}" and not a["expired"] for a in artifacts):
        raise RuntimeError("Source Xcode artifact missing or expired")
    validate_comparison(source, api(f"repos/{repo}/compare/{source}...{current}"))
    return source, number


if __name__ == "__main__":
    source, number = resolve(os.environ["GITHUB_REPOSITORY"], sys.argv[1], os.environ["GITHUB_SHA"])
    with Path(os.environ["GITHUB_OUTPUT"]).open("a") as output:
        output.write(f"source_sha={source}\nexport_number={number}\n")
    print(f"Reusing successful Unity source {source}, export number {number}; Unity inputs unchanged")
