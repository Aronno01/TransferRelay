"""Integration checks against the real Kestrel server on a private test adapter."""
import hashlib
import http.client
import os
from pathlib import Path
import subprocess
import tempfile
from urllib.parse import urlsplit
from playwright.sync_api import sync_playwright


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').digest()


def start(paths):
    global host, url, token
    host = subprocess.Popen(['dotnet', 'Tests/bin/Debug/net10.0/TransferRelay.Tests.dll',
                             '--share', *paths], stdin=subprocess.PIPE,
                            stdout=subprocess.PIPE, text=True)
    url, token = host.stdout.readline().strip().split('#')


def stop():
    host.communicate('\n', timeout=15)
    assert host.returncode == 0


with tempfile.TemporaryDirectory() as folder, sync_playwright() as pw:
    root = Path(folder)
    Path('dist/preview').mkdir(parents=True, exist_ok=True)
    source = root/'ছবি #1 & summer.bin'
    source.write_bytes(os.urandom(32*1048576+19))
    empty = root/'empty.txt'
    empty.touch()
    large = root/'sparse.bin'
    with large.open('wb') as f:
        f.seek(51*1024**3)
        f.write(b'tail')
    paths = [source, empty, large]
    for i in range(110):
        file = root/f'{i}.txt'
        file.write_text(str(i))
        paths.append(file)
    browser = pw.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH', '/usr/bin/chromium'), args=['--no-proxy-server'])
    page = browser.new_page(viewport={'width': 320, 'height': 640}, has_touch=True)
    errors = []
    page.on('pageerror', lambda e: errors.append(e))
    client = pw.request.new_context()
    try:
        start(paths)
        auth = {'Authorization': 'Bearer '+token}
        assert client.post(url+'pair').status == 401
        assert client.post(url+'start', headers=auth).status == 403
        pairing = client.post(url+'pair', headers=auth)
        assert str(root) not in pairing.text()
        entries = pairing.json()['downloads']
        assert len(entries) == len(paths)
        def link(i):
            return url.rstrip('/') + entries[i]['url']
        assert pw.request.new_context().get(link(0)).status == 401
        assert client.get(link(0), headers={'Origin': 'https://example.org'}).status == 403
        assert client.get(url+'download/unknown').status == 404
        assert client.head(link(0)).headers['content-length'] == str(source.stat().st_size)
        assert client.get(link(0), headers={'Range': 'bytes=999999999-'}).status == 416
        tail = client.get(link(2), headers={'Range': f'bytes={51*1024**3}-'})
        assert tail.status == 206 and tail.body() == b'tail'
        def stream():
            conn = http.client.HTTPConnection(urlsplit(url).netloc, timeout=10)
            conn.request('GET', entries[0]['url'], headers={'Cookie': pairing.headers['set-cookie'].split(';')[0]})
            return conn, conn.getresponse()
        conn, res = stream()
        partial = hashlib.sha256(res.read(3000001))
        res.close()
        conn.close()
        rest = client.get(link(0), headers={'Range': 'bytes=3000001-', 'If-Range': res.headers['ETag']})
        assert rest.status == 206
        partial.update(rest.body())
        assert partial.digest() == digest(source)
        print('Interrupted download matched SHA-256. Range beyond 50 GiB passed.', flush=True)
        page.goto(url+'#'+token)
        page.wait_for_selector('article a')
        assert page.url == url and not page.locator('#choose').is_visible()
        assert page.locator('article').count() == 8
        assert page.evaluate('document.documentElement.scrollWidth<=innerWidth')
        page.set_viewport_size({'width': 740, 'height': 360})
        assert page.evaluate('document.documentElement.scrollWidth<=innerWidth')
        page.set_viewport_size({'width': 320, 'height': 640})
        page.tap('#nextPage')
        assert page.locator('article div').first.inner_text().startswith('5.txt')
        page.tap('#backPage')
        for i in (0, 1):
            with page.expect_download() as event:
                page.locator('article a').nth(i).tap()
            download = event.value
            assert download.suggested_filename == paths[i].name
            assert digest(download.path()) == digest(paths[i])
        assert not errors
        page.set_viewport_size({'width': 390, 'height': 844})
        page.screenshot(path='dist/preview/downloads.png', full_page=True)
        conn, res = stream()
        res.read(1)
        stop()
        try:
            res.read()
            raise AssertionError('Stop did not interrupt download')
        except (http.client.IncompleteRead, ConnectionResetError):
            pass
        conn.close()
        start(paths)
        assert client.post(url+'pair', headers=auth).status == 401
        assert client.get(link(0)).status == 401
        client.post(url+'pair', headers={'Authorization':'Bearer '+token})
        assert client.get(link(0)).status == 404
        print('Mobile downloads, pagination, isolation and stop/restart passed.')
    finally:
        browser.close()
        if host.poll() is None:
            stop()
