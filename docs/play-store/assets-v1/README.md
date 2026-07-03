# Google Play v1.0 업로드 자산

이 폴더는 `레트로 공학용 계산기` v1.0 무료 출시용 Play Console 등록 자산 후보입니다.

## 텍스트

- 앱 이름: `레트로 공학용 계산기`
- 짧은 설명:
  - `레트로 감성의 무료 공학용 계산기. 광고 없이 기본 계산과 과학 계산을 빠르게 사용할 수 있습니다.`
- 전체 설명:
  - [../listing-ko.md](../listing-ko.md)의 `전체 설명` 섹션을 사용합니다.
- 영어 등록정보를 추가하는 경우:
  - [../listing-en.md](../listing-en.md)를 사용합니다.

## 이미지 파일

전세계 배포에서는 언어별 등록정보를 나눕니다.

- 기본/영어 등록정보: `en-US/` 아래 영어 자산을 사용합니다.
- 한국어 등록정보: 이 폴더 루트의 `shot-*` 한글 자산을 사용합니다.

루트 스크린샷은 두 종류가 있습니다. **권장은 `shot-*` 스토어용 캡션 프레임 버전**이고, `phone-*`는 캡션 없는 실제 앱 화면 예비 후보입니다.

### 기본/영어 등록정보용

| Play Console 항목 | 규격 | 파일 |
|---|---|---|
| 앱 아이콘 | 512×512 | `en-US/app-icon-512.png` |
| Feature graphic | 1024×500 | `en-US/feature-graphic-1024x500-en.png` |
| 휴대전화 스크린샷 1 | 1080×1920 | `en-US/shot-en-01-basic-portrait.png` |
| 휴대전화 스크린샷 2 | 1080×1920 | `en-US/shot-en-02-scientific-portrait.png` |
| 휴대전화 스크린샷 3 | 1920×1080 | `en-US/shot-en-03-basic-landscape.png` |

### 한국어 등록정보용

| Play Console 항목 | 규격 | 권장 파일(캡션 프레임) | 예비 후보(순수 캡처) |
|---|---|---|---|
| 앱 아이콘 | 512×512 | `app-icon-512.png` | — |
| Feature graphic | 1024×500 | `feature-graphic-1024x500.png` | — |
| 휴대전화 스크린샷 1 | 1080×1920 | `shot-01-basic-portrait.png` | `phone-01-basic-portrait.png` |
| 휴대전화 스크린샷 2 | 1080×1920 | `shot-02-scientific-portrait.png` | `phone-02-scientific-portrait.png` |
| 휴대전화 스크린샷 3 | 1920×1080 | `shot-03-basic-landscape.png` | `phone-03-basic-landscape.png` |

- `app-icon-512.png`는 실제 앱 런처 아이콘(`Resources/AppIcon/appicon.svg` + `appiconfg.svg`)을 합성해 512로 렌더한 것이라 설치 후 아이콘과 동일합니다.
- `shot-*`는 실제 앱 화면을 기반으로 브랜드 배경, 한글 캡션, 폰 목업을 입힌 스토어용 버전입니다.
- `phone-*`는 실제 디바이스 캡처 원본입니다. 캡션 없는 순수 화면이 필요할 때 예비로 사용합니다.
- `feature-graphic-1024x500.png`와 `shot-*`는 HTML 템플릿(`_build/*.template.html`)으로 재생성할 수 있습니다.

## 업로드 순서

1. Play Console > Store presence > Main store listing으로 이동합니다.
2. 기본 언어를 영어로 둘 경우 `listing-en.md`와 `en-US/` 이미지를 먼저 입력합니다.
3. 한국어 등록정보를 추가할 경우 `listing-ko.md`와 루트 `shot-*` 이미지를 입력합니다.
4. `Phone screenshots`에는 각 언어별로 최소 2장을 올립니다.
5. `Feature graphic`도 언어별로 각각 맞춰 올립니다.

> 캡션 없는 실제 화면만 쓰고 싶으면 `phone-*`를 대신 올려도 됩니다.

## 주의

- 그래픽 안에는 `Best`, `#1`, 할인, 순위, 과장 문구를 넣지 않습니다.
- v1.0은 무료/광고 없음/결제 없음이지만, 그래픽에는 가격성 문구보다 기능 중심 문구를 쓰는 편이 안전합니다.
- 개인정보처리방침 URL은 별도 App content/Privacy policy 항목에 아래 URL로 입력합니다.

```text
https://xeous01.github.io/retro-scientific-calculator/privacy-policy.html
```
