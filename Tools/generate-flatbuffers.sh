#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
SCHEMA_DIR="$ROOT/Schemas"
OUTPUT_DIR="$ROOT/Generated/Schemas"

if ! command -v flatc >/dev/null 2>&1; then
    echo "ERROR: flatc belum terpasang."
    exit 1
fi

VERSION="$(flatc --version)"

if [[ "$VERSION" != "flatc version 2.0.8" ]]; then
    echo "ERROR: Versi flatc tidak sesuai."
    echo "Ditemukan: $VERSION"
    echo "Dibutuhkan: flatc version 2.0.8"
    exit 1
fi

mkdir -p "$OUTPUT_DIR"

echo "========== GENERATING FLATBUFFERS =========="

flatc --csharp \
    -o "$OUTPUT_DIR" \
    "$SCHEMA_DIR/ProjectInfo.fbs" \
    "$SCHEMA_DIR/ProjectList.fbs"

echo
echo "========== APPLYING RUNTIME COMPATIBILITY =========="

find "$OUTPUT_DIR" -type f -name '*.cs' -print0 |
while IFS= read -r -d '' file; do
    sed -i \
        's/global::FlatBuffers/global::Google.FlatBuffers/g' \
        "$file"

    sed -i \
        's/public static void ValidateVersion() { FlatBufferConstants.FLATBUFFERS_2_0_8(); }/public static void ValidateVersion() { }/' \
        "$file"
done

echo
echo "========== GENERATED FILES =========="

find "$OUTPUT_DIR" -type f -name '*.cs' -print

echo
echo "BERHASIL: FlatBuffers berhasil dibuat."
