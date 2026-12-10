#!/bin/sh
# Copies the Swift sources of the given HapticlabsIO/swift-hapticlabs-player version into
# Plugins/iOS/HapticlabsPlayer/, and those of the HapticlabsIO/swift-haptics-engine version its
# podspec depends on into Plugins/iOS/HapticsEngine/, with the .meta files Unity needs. CocoaPods
# trunk is read-only, so the package can't depend on their pods, and Unity has no package manager
# for Swift.
#
# HAPTICLABS_PLAYER_DIR and HAPTICS_ENGINE_DIR name checkouts to copy from instead of the
# releases, for changes not released yet.
set -eu
version="${1:?usage: $0 <HapticlabsPlayer version, e.g. 0.3.0>}"
ios_dir="$(cd "$(dirname "$0")/../Plugins/iOS" && pwd)"
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

# Puts the sources and podspecs of a version of a repository into $work/<repository>: those of
# the checkout in the given directory, if there is one, otherwise of the tag of the version
fetch() { # repository version checkout
  mkdir -p "$work/$1"
  if [ -n "$3" ]; then
    cp -R "$3/Sources" "$work/$1/Sources"
    cp "$3"/*.podspec "$work/$1/"
  else
    curl -fsSL "https://github.com/HapticlabsIO/$1/archive/refs/tags/v$2.tar.gz" | tar -xz -C "$work/$1" --strip-components=1
  fi
}

# Prints a Unity GUID for a path of the package, the same on every run, so that re-vendoring keeps
# the assets' identities
guid_of() { # path
  if command -v md5sum >/dev/null 2>&1; then
    printf 'io.hapticlabs.unityplayer/%s' "$1" | md5sum | cut -c1-32
  else
    printf 'io.hapticlabs.unityplayer/%s' "$1" | md5 | cut -c1-32
  fi
}

# Copies the Swift sources of a target of a fetched repository into Plugins/iOS/<target>, each with
# a header naming its origin and a .meta file, and the directory's .meta file
vendor() { # repository version target
  rm -rf "$ios_dir/$3" "$ios_dir/$3.meta"
  mkdir -p "$ios_dir/$3"
  printf 'fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' \
    "$(guid_of "Plugins/iOS/$3")" > "$ios_dir/$3.meta"
  for source in "$work/$1/Sources/$3"/*.swift; do
    name=$(basename "$source")
    {
      printf '// HapticlabsIO/%s v%s, copied by Tools~/vendor-hapticlabs-player.sh: change it there, not here.\n\n' "$1" "$2"
      cat "$source"
    } > "$ios_dir/$3/$name"
    printf 'fileFormatVersion: 2\nguid: %s\n' "$(guid_of "Plugins/iOS/$3/$name")" > "$ios_dir/$3/$name.meta"
  done
}

fetch swift-hapticlabs-player "$version" "${HAPTICLABS_PLAYER_DIR:-}"
engine_version=$(sed -n "s/.*s\.dependency 'HapticsEngine', '~> \([0-9.]*\)'.*/\1/p" "$work/swift-hapticlabs-player/HapticlabsPlayer.podspec")
if [ -z "$engine_version" ]; then
  echo "HapticlabsPlayer.podspec doesn't name the HapticsEngine version it depends on" >&2
  exit 1
fi
fetch swift-haptics-engine "$engine_version" "${HAPTICS_ENGINE_DIR:-}"
vendor swift-hapticlabs-player "$version" HapticlabsPlayer
vendor swift-haptics-engine "$engine_version" HapticsEngine
echo "Copied HapticlabsPlayer $version and HapticsEngine $engine_version into $ios_dir"
