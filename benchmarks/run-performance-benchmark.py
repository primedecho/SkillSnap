#!/usr/bin/env python3
"""Reproducible SkillSnap public-read benchmark.

Starts SkillSnap.Api against an isolated SQLite database, inserts a
representative portfolio dataset, then records response durations and
query counts for the public GET endpoints.
"""

from __future__ import annotations

import argparse
import json
import os
import sqlite3
import ssl
import statistics
import subprocess
import sys
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
API_PROJECT = ROOT / "SkillSnap.Api" / "SkillSnap.Api.csproj"
LEVELS = ("Beginner", "Intermediate", "Advanced", "Expert")


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser()
    parser.add_argument("--label", required=True, help="Measurement label, for example before or after")
    parser.add_argument("--port", type=int, default=7220)
    parser.add_argument("--profiles", type=int, default=40)
    parser.add_argument("--projects-per-profile", type=int, default=8)
    parser.add_argument("--skills-per-profile", type=int, default=6)
    parser.add_argument("--warmup", type=int, default=20)
    parser.add_argument("--iterations", type=int, default=80)
    parser.add_argument("--output", type=Path, required=True)
    return parser.parse_args()


def ssl_context() -> ssl.SSLContext:
    context = ssl.create_default_context()
    context.check_hostname = False
    context.verify_mode = ssl.CERT_NONE
    return context


def request(url: str) -> tuple[int, float, dict[str, str], bytes]:
    started = time.perf_counter()
    req = urllib.request.Request(url, method="GET")
    try:
        with urllib.request.urlopen(req, context=ssl_context(), timeout=15) as response:
            body = response.read()
            headers = {key.lower(): value for key, value in response.headers.items()}
            status = response.status
    except urllib.error.HTTPError as error:
        body = error.read()
        headers = {key.lower(): value for key, value in error.headers.items()}
        status = error.code
    elapsed_ms = (time.perf_counter() - started) * 1000
    return status, elapsed_ms, headers, body


def wait_for_api(base_url: str, timeout_seconds: float = 40) -> None:
    deadline = time.time() + timeout_seconds
    last_error = "API did not start."
    while time.time() < deadline:
        try:
            status, _, _, _ = request(f"{base_url}/api/projects/0")
            if status in (200, 400, 404):
                return
            last_error = f"Unexpected status {status}"
        except Exception as error:  # noqa: BLE001
            last_error = str(error)
        time.sleep(0.4)
    raise RuntimeError(last_error)


def seed_dataset(database_path: Path, profiles: int, projects_per_profile: int, skills_per_profile: int) -> dict[str, int]:
    connection = sqlite3.connect(database_path)
    try:
        cursor = connection.cursor()
        for profile_index in range(1, profiles + 1):
            cursor.execute(
                """
                INSERT INTO PortfolioUsers (Name, Bio, ProfileImageUrl)
                VALUES (?, ?, ?)
                """,
                (
                    f"Benchmark Profile {profile_index:02d}",
                    f"Representative portfolio {profile_index:02d} used for SkillSnap performance measurements.",
                    f"https://example.com/images/benchmark-{profile_index:02d}.png",
                ),
            )
            profile_id = cursor.lastrowid
            for project_index in range(1, projects_per_profile + 1):
                cursor.execute(
                    """
                    INSERT INTO Projects (Title, Description, ImageUrl, PortfolioUserId)
                    VALUES (?, ?, ?, ?)
                    """,
                    (
                        f"Project {profile_index:02d}-{project_index:02d}",
                        f"Benchmark project {project_index:02d} for profile {profile_index:02d} with enough description text.",
                        f"https://example.com/images/project-{profile_index:02d}-{project_index:02d}.png",
                        profile_id,
                    ),
                )
            for skill_index in range(1, skills_per_profile + 1):
                cursor.execute(
                    """
                    INSERT INTO Skills (Name, Level, PortfolioUserId)
                    VALUES (?, ?, ?)
                    """,
                    (
                        f"Skill {profile_index:02d}-{skill_index:02d}",
                        LEVELS[(skill_index - 1) % len(LEVELS)],
                        profile_id,
                    ),
                )
        connection.commit()
        counts = {
            "profiles": cursor.execute("SELECT COUNT(*) FROM PortfolioUsers").fetchone()[0],
            "projects": cursor.execute("SELECT COUNT(*) FROM Projects").fetchone()[0],
            "skills": cursor.execute("SELECT COUNT(*) FROM Skills").fetchone()[0],
        }
        return counts
    finally:
        connection.close()


def summarize(samples: list[float]) -> dict[str, float]:
    ordered = sorted(samples)
    p95_index = min(len(ordered) - 1, max(0, int(round(0.95 * (len(ordered) - 1)))))
    return {
        "count": len(samples),
        "minMs": round(min(samples), 3),
        "avgMs": round(statistics.fmean(samples), 3),
        "p50Ms": round(statistics.median(samples), 3),
        "p95Ms": round(ordered[p95_index], 3),
        "maxMs": round(max(samples), 3),
    }


def measure_endpoint(url: str, warmup: int, iterations: int) -> dict[str, object]:
    for _ in range(warmup):
        status, _, _, _ = request(url)
        if status != 200:
            return {"url": url, "available": False, "status": status}

    durations: list[float] = []
    query_counts: list[int] = []
    cache_states: list[str] = []
    payload_bytes = 0
    for _ in range(iterations):
        status, elapsed_ms, headers, body = request(url)
        if status != 200:
            return {"url": url, "available": False, "status": status}
        durations.append(elapsed_ms)
        payload_bytes = len(body)
        if "x-skillsnap-query-count" in headers:
            query_counts.append(int(headers["x-skillsnap-query-count"]))
        if "x-skillsnap-cache" in headers:
            cache_states.append(headers["x-skillsnap-cache"])

    result: dict[str, object] = {
        "url": url,
        "available": True,
        "status": 200,
        "payloadBytes": payload_bytes,
        "duration": summarize(durations),
    }
    if query_counts:
        result["queryCount"] = {
            "min": min(query_counts),
            "max": max(query_counts),
            "avg": round(statistics.fmean(query_counts), 3),
        }
    if cache_states:
        result["cacheStates"] = {
            "hit": cache_states.count("HIT"),
            "miss": cache_states.count("MISS"),
            "bypass": cache_states.count("BYPASS"),
        }
    return result


def count_logged_queries(log_path: Path) -> int:
    if not log_path.exists():
        return 0
    text = log_path.read_text(encoding="utf-8", errors="replace")
    return text.count("Executed DbCommand")


def main() -> int:
    args = parse_args()
    work_dir = Path(os.environ.get("TEMP", "/tmp")) / f"skillsnap-bench-{args.label}-{os.getpid()}"
    work_dir.mkdir(parents=True, exist_ok=True)
    database_path = work_dir / "skillsnap-bench.db"
    log_path = work_dir / "api.log"
    base_url = f"https://localhost:{args.port}"

    env = os.environ.copy()
    env["ASPNETCORE_ENVIRONMENT"] = "Development"
    env["ASPNETCORE_URLS"] = base_url
    env["ConnectionStrings__SkillSnap"] = f"Data Source={database_path}"
    env["Logging__LogLevel__Default"] = "Information"
    env["Logging__LogLevel__Microsoft.AspNetCore"] = "Warning"
    env["Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command"] = "Information"

    log_file = log_path.open("w", encoding="utf-8")
    process = subprocess.Popen(
        ["dotnet", "run", "--project", str(API_PROJECT), "--no-launch-profile", "--no-build"],
        cwd=str(ROOT),
        env=env,
        stdout=log_file,
        stderr=subprocess.STDOUT,
    )

    try:
        wait_for_api(base_url)
        counts = seed_dataset(
            database_path,
            args.profiles,
            args.projects_per_profile,
            args.skills_per_profile,
        )

        endpoints = [
            f"{base_url}/api/projects",
            f"{base_url}/api/projects/1",
            f"{base_url}/api/skills",
            f"{base_url}/api/skills/1",
            f"{base_url}/api/profiles/1",
            f"{base_url}/api/projects?portfolioUserId=1",
            f"{base_url}/api/skills?portfolioUserId=1&level=Advanced",
        ]

        log_file.flush()
        queries_before = count_logged_queries(log_path)
        miss_measurements = [measure_endpoint(url, warmup=0, iterations=1) for url in endpoints]
        measurements = [measure_endpoint(url, args.warmup, args.iterations) for url in endpoints]
        log_file.flush()
        queries_after = count_logged_queries(log_path)

        first_profile = request(f"{base_url}/api/profiles/1")
        second_profile = request(f"{base_url}/api/profiles/1")

        payload = {
            "label": args.label,
            "measuredAtUtc": datetime.now(timezone.utc).isoformat(),
            "machine": os.environ.get("COMPUTERNAME") or os.uname().nodename,
            "dataset": counts,
            "warmup": args.warmup,
            "iterations": args.iterations,
            "loggedQueryCountDuringMeasurements": queries_after - queries_before,
            "profileCacheProbe": {
                "firstCache": first_profile[2].get("x-skillsnap-cache"),
                "secondCache": second_profile[2].get("x-skillsnap-cache"),
                "firstQueryCount": first_profile[2].get("x-skillsnap-query-count"),
                "secondQueryCount": second_profile[2].get("x-skillsnap-query-count"),
            },
            "cacheMisses": miss_measurements,
            "endpoints": measurements,
        }
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(json.dumps(payload, indent=2), encoding="utf-8")
        print(json.dumps(payload, indent=2))
        return 0
    finally:
        process.terminate()
        try:
            process.wait(timeout=10)
        except subprocess.TimeoutExpired:
            process.kill()
        log_file.close()


if __name__ == "__main__":
    sys.exit(main())
