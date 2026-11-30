#!/usr/bin/env bash
# Run this on your own phone to create a PRIVATE repository with the extracted Unity project.
set -euo pipefail
cd "$(dirname "$0")"
test -d Assets && test -f ProjectSettings/ProjectVersion.txt
for exe in git gh; do
  if ! command -v "$exe" >/dev/null; then echo "Termux에서 pkg install git gh 를 먼저 실행하세요."; exit 1; fi
done
if ! gh auth status --hostname github.com >/dev/null 2>&1; then
  gh auth login --hostname github.com --git-protocol https --web
fi
owner="$(gh api user --jq '.login')"
uid="$(gh api user --jq '.id')"
repo=asakusa-1891-unity
if ! test -d .git; then git init -b main >/dev/null; fi
if test -z "$(git config --local user.name || true)"; then git config --local user.name "$owner"; fi
if test -z "$(git config --local user.email || true)"; then git config --local user.email "$uid+$owner@users.noreply.github.com"; fi
git add -- .
if ! git diff --cached --quiet; then git commit -qm 'Import Asakusa 1891 Unity project'; fi
gh auth setup-git --hostname github.com
if remote="$(git remote get-url origin 2>/dev/null)"; then
  case "$remote" in "https://github.com/$owner/$repo.git"|"https://github.com/$owner/$repo"|"git@github.com:$owner/$repo.git") ;; *) echo "다른 원격 저장소가 설정돼 있습니다. 작업을 중지했습니다."; exit 1;; esac
  test "$(gh repo view "$owner/$repo" --json visibility --jq .visibility)" = PRIVATE
  git push -u origin main
else
  if gh repo view "$owner/$repo" >/dev/null 2>&1; then
    echo "같은 이름의 저장소가 이미 있습니다. 기존 저장소 주소: https://github.com/$owner/$repo"
    echo "이 프로젝트 파일이 이미 올라갔는지 확인하세요. 이 스크립트는 기존 저장소를 덮어쓰지 않습니다."
    exit 1
  fi
  gh repo create "$owner/$repo" --private --source . --remote origin --push
fi
echo "Unity Manual setup > Git 에 입력할 주소"
echo "git@github.com:$owner/$repo.git"
echo "GitHub deploy key 등록 화면"
echo "https://github.com/$owner/$repo/settings/keys"
