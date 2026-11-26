"""Refresh public exact-version PyPI advisories with bounded TLS-verified curl."""
import concurrent.futures
import json
import os
from pathlib import Path
import re
import subprocess
import time

root = Path(__file__).resolve().parents[1]
rows = [line.split('==') for line in (root / 'src/protocol-mock/requirements.txt').read_text().splitlines() if '==' in line]

def check(pair):
    name, version = pair
    if not re.fullmatch(r'[A-Za-z0-9_.-]+', name) or not re.fullmatch(r'[A-Za-z0-9_.+-]+', version):
        raise ValueError('Only pinned public package names/versions are supported.')
    output = root / 'artifacts' / ('phase4-pypi-' + name + '.json')
    command = ['curl.exe' if os.name == 'nt' else 'curl', '--silent', '--show-error', '--fail', '--max-time', '10', '--max-filesize', '4194304', '--proto', '=https', '--tlsv1.2', '--output', str(output), 'https://pypi.org/pypi/' + name + '/' + version + '/json']
    try:
        process = subprocess.run(command, capture_output=True, timeout=12)
        if process.returncode:
            return {'name': name, 'version': version, 'status': 'BLOCKED', 'exitCode': process.returncode}
        data = json.loads(output.read_text(encoding='utf-8'))
        if data['info']['version'] != version:
            return {'name': name, 'version': version, 'status': 'BLOCKED', 'reason': 'version mismatch'}
        return {'name': name, 'version': version, 'status': 'PASS', 'vulnerabilities': [item['id'] for item in data.get('vulnerabilities', [])]}
    except (OSError, subprocess.TimeoutExpired, ValueError, KeyError):
        return {'name': name, 'version': version, 'status': 'BLOCKED', 'reason': 'fetch or metadata validation failed'}

(root / 'artifacts').mkdir(exist_ok=True)
started = time.monotonic()
with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
    checks = list(pool.map(check, rows))
report = {'source': 'Official public PyPI exact-version JSON over validated HTTPS using curl; no certificate bypass', 'checks': checks, 'elapsedSeconds': time.monotonic() - started}
(root / 'artifacts/phase4-python-curl-audit.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps(report, indent=2))
raise SystemExit(1 if any(item['status'] != 'PASS' or item['vulnerabilities'] for item in checks) else 0)
