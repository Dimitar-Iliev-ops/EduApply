"""Validate tracked project Markdown without reading private configuration."""
from pathlib import Path
import re
import subprocess
import urllib.parse

root = Path(__file__).resolve().parents[1]
paths = [root / name for name in subprocess.check_output(['git', 'ls-files', '--cached', '--others', '--exclude-standard'], cwd=root).decode('utf-8').splitlines()
         if name.endswith('.md') and (name in ('AGENTS.md', 'README.md') or name.startswith('docs/'))]
errors = []

def anchors(text):
    found = set()
    counts = {}
    for heading in re.findall(r'^#{1,6} +(.+)$', text, re.MULTILINE):
        slug = re.sub(r'[^\w -]', '', heading.lower()).replace(' ', '-')
        occurrence = counts.get(slug, 0)
        counts[slug] = occurrence + 1
        found.add(slug + ('-' + str(occurrence) if occurrence else ''))
    return found

for path in paths:
    try:
        text = path.read_text(encoding='utf-8-sig')
    except UnicodeError:
        errors.append(str(path.relative_to(root)) + ': invalid UTF-8')
        continue
    if '\ufffd' in text or '\x00' in text:
        errors.append(str(path.relative_to(root)) + ': replacement/null character')
    for destination in re.findall(r'(?<!!)\[[^\]]+\]\(([^)]+)\)', text):
        destination = destination.split(' "', 1)[0].strip('<>')
        if re.match(r'^[a-zA-Z][\w+.-]*:', destination):
            continue
        local, _, fragment = urllib.parse.unquote(destination).partition('#')
        target = (path.parent / local).resolve() if local else path
        if not target.is_file():
            errors.append(str(path.relative_to(root)) + ': missing link ' + destination)
        elif fragment and target.suffix == '.md' and fragment not in anchors(target.read_text(encoding='utf-8-sig')):
            errors.append(str(path.relative_to(root)) + ': missing anchor ' + destination)
    width = None
    for number, line in enumerate(text.splitlines(), 1):
        if line.startswith('|') and line.endswith('|'):
            columns = len(re.split(r'(?<!\\)\|', line)) - 2
            if width is None:
                width = columns
            elif columns != width:
                errors.append(str(path.relative_to(root)) + ':' + str(number) + ': table column mismatch')
        else:
            width = None
trace = (root / 'docs/REQUIREMENTS_TRACEABILITY.md').read_text(encoding='utf-8')
ids = re.findall(r'^\| ([A-Z]\d{2}) \|', trace, re.MULTILINE)
if len(ids) != 115 or len(set(ids)) != 115:
    errors.append('Traceability must retain all 115 unique baseline requirement IDs.')
if errors:
    raise SystemExit('\n'.join(errors))
print('PASS: ' + str(len(paths)) + ' Markdown files; UTF-8, local links/anchors, tables and 115 unique traceability requirements.')
