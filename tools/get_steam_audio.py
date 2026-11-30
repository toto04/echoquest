#!/usr/bin/env python3
"""Fetch the pinned official Steam Audio Unity package and verify it before import.
Usage: python3 tools/get_steam_audio.py [--archive /path/to/already-downloaded.zip]
Prints the package path to import with Unity's AssetDatabase.ImportPackage(path, false).
"""
import argparse
import hashlib
from pathlib import Path
import tempfile
import urllib.request
import zipfile

VERSION = '4.8.1'
SHA256 = '9b7e3689561670e6b4b8e0c579a2d951bb4a0589f7d46c23bc9df923d62940f0'
URL = f'https://github.com/ValveSoftware/steam-audio/releases/download/v{VERSION}/steamaudio_unity_{VERSION}.zip'
MEMBER = 'steamaudio_unity/unity/SteamAudio.unitypackage'


def verified_package(archive, destination):
    with archive.open('rb') as source:
        digest = hashlib.file_digest(source, 'sha256').hexdigest()
    if digest != SHA256:
        raise ValueError('Steam Audio checksum mismatch. Do not import this archive.')
    destination.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(archive) as bundle:
        package = destination / 'SteamAudio.unitypackage'
        package.write_bytes(bundle.read(MEMBER))
        (destination / 'THIRDPARTY.md').write_bytes(bundle.read('steamaudio_unity/THIRDPARTY.md'))
    return package


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--archive', type=Path)
    args = parser.parse_args()
    cache = Path(tempfile.gettempdir()) / f'echoquest-steam-audio-{VERSION}'
    cache.mkdir(parents=True, exist_ok=True)
    archive = args.archive or cache / f'steamaudio_unity_{VERSION}.zip'
    if not archive.exists():
        with urllib.request.urlopen(URL, timeout=60) as response, archive.open('wb') as output:
            while block := response.read(1024 * 1024):
                output.write(block)
    print(verified_package(archive, cache))


if __name__ == '__main__':
    main()
