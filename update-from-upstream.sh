#!/usr/bin/env bash
# Rebase main-perish onto the latest upstream master, then test and package.
# After resolving a conflict, run it again to finish the tests and packaging.
set -euo pipefail
cd "$(dirname "$0")"

branch=main-perish

if [[ "$(git branch --show-current)" != "$branch" ]]; then
    echo "Not on $branch (or a rebase is still in progress)." >&2
    exit 1
fi
if [[ -n "$(git status --porcelain --untracked-files=no)" ]]; then
    echo "Uncommitted changes; commit or stash them first." >&2
    exit 1
fi

git fetch upstream

if git merge-base --is-ancestor upstream/master HEAD; then
    echo "Already based on the latest upstream master."
else
    git log --oneline HEAD..upstream/master
    backup="backup/$branch-$(date +%Y%m%d-%H%M%S)"
    git branch --no-track "$backup"
    echo "Previous state saved as $backup"
    if ! git rebase upstream/master; then
        cat >&2 <<MSG

Rebase stopped. Either:
  fix the files, git add them, then: git rebase --continue
  drop the commit (e.g. the 1.22 port, if upstream did its own): git rebase --skip
  give up: git rebase --abort
Then run this script again.
MSG
        exit 1
    fi
fi

# master is a plain mirror of upstream; this refuses anything but a fast-forward.
git fetch . upstream/master:master

dotnet test ChestOrganizer.Tests/
./build.sh

echo "Packaged:"
ls Releases/*.zip
echo "Check ctrl+click sort in game before pushing (git push --force-with-lease)."
