# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 환경

- Unity 6.3 LTS (6000.3.26f1), URP 2D
- 입력은 Input System
- Unity 스킬, Unity Pipeline 패키지 사용

## 폴더

- 스크립트: `Assets/Scripts/`
- 문서: `docs/` 아래 영문 kebab-case, 주제별로 파일 분리

## 확인 방법

- 코드 수정 후 `unity recompile --project-path .` → `unity command console get --project-path . --level error`
- 에러 0개를 확인한 뒤 완료 보고

## 작업 규칙

- 이슈마다 브랜치: `feature/<번호>-<slug>`, `fix/<번호>-<slug>`
- PR 본문에 `Closes #<번호>`. `main`에 직접 커밋하지 않음

## 아트·사운드

- 아트 작업은 docs/art-style-guide.md, 사운드 작업은 docs/sound-style-guide.md를 먼저 읽고 따른다

## 하지 말 것

- `.meta` 파일, 씬·프리팹 파일을 텍스트로 직접 수정
- `ProjectSettings/`, `Packages/packages-lock.json` 직접 수정
