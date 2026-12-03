#!/usr/bin/env python3
"""Verify arm64 ELF load segments in an APK or a set of APK splits."""

import struct
import sys
import zipfile

PAGE_SIZE = 16384
ELF_HEADER = struct.Struct("<16sHHIQQQIHHHHHH")
PROGRAM_HEADER = struct.Struct("<IIQQQQQQ")


def verify_library(stream):
    ident, *fields = ELF_HEADER.unpack(stream.read(ELF_HEADER.size))
    if ident[:6] != b"\x7fELF\x02\x01" or fields[1] != 183:
        raise ValueError("expected an arm64 ELF64 library")
    offset, entry_size, count = fields[4], fields[8], fields[9]
    if offset < ELF_HEADER.size or entry_size != PROGRAM_HEADER.size:
        raise ValueError("invalid ELF program header table")
    stream.seek(offset)
    found_load = False
    for _ in range(count):
        kind, _, file_offset, address, _, _, _, alignment = PROGRAM_HEADER.unpack(
            stream.read(entry_size)
        )
        if kind == 1:  # PT_LOAD
            found_load = True
            if alignment < PAGE_SIZE or (address - file_offset) % PAGE_SIZE:
                raise ValueError(f"LOAD segment is incompatible with 16 KB (p_align={alignment})")
    if not found_load:
        raise ValueError("no LOAD segments")


def main(apks):
    checked = 0
    for apk in apks:
        with zipfile.ZipFile(apk) as archive:
            for entry in archive.infolist():
                if entry.filename.startswith("lib/arm64-v8a/") and entry.filename.endswith(".so"):
                    try:
                        with archive.open(entry) as library:
                            verify_library(library)
                    except (ValueError, struct.error) as error:
                        sys.exit(f"{apk}: {entry.filename}: {error}")
                    checked += 1
    if not checked:
        sys.exit("No arm64 native libraries in APKs")
    print(f"Verified 16 KB ELF alignment in {checked} arm64 libraries")


if __name__ == "__main__":
    main(sys.argv[1:])
