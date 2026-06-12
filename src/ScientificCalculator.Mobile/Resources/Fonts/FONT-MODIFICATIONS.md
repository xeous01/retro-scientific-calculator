# 폰트 수정 기록

## DSEG7Classic-Bold.ttf → SegClassic RSC (2026-06-12)

원본: DSEG7 Classic Bold (keshikan, SIL OFL 1.1 — `DSEG-LICENSE.txt`)

### 수정 내용

| 항목 | 원본 | 수정 |
|---|---|---|
| `hhea.descent` | 0 | -240 (0.24em) |
| `OS/2.sTypoDescender` | 0 | -240 |
| `OS/2.usWinDescent` | 0 | 240 |
| 내부 패밀리명 | DSEG7 Classic | SegClassic RSC (OFL Reserved Font Name "DSEG" 준수) |

글리프 외곽선은 무변경. 파일명과 앱 코드의 폰트 별칭(`DSEG7Classic`)은 빌드 호환을 위해 유지한다(별칭은 앱 내부 식별자이며 폰트의 명칭이 아님).

### 수정 이유

원본은 7-seg 글리프가 베이스라인 위에만 있다는 전제로 descent=0을 선언한다. 그러나:
1. 콤마(,)는 이 폰트에 글리프가 없어 시스템 폰트로 폴백되고, 그 꼬리는 베이스라인 아래로 내려간다.
2. 숫자 하단 획의 안티앨리어싱도 베이스라인 아래로 1~3px 삐져나온다.
3. descent=0이면 텍스트 라인박스가 베이스라인에서 끝나, 일부 Android 렌더 경로
   (에뮬레이터 `xperia_1v_long_21x9`/`flagship_xxxhdpi` 가로에서 재현)는 라인박스 밖을
   잘라 **콤마가 점으로 보이고 숫자 하단이 깎였다**.

descent 0.24em(폴백 콤마 꼬리 실측 0.185em + AA 여유)을 선언하면 라인박스가 꼬리를
포함하므로 렌더 경로와 무관하게 잘릴 수 없다. 패딩/박스 높이/TranslationY 등 앱 코드
레버는 모두 실측으로 무효임이 확인됐다(라인박스는 폰트 선언값이라 앱에서 못 바꿈).

### 재현 방법 (fonttools)

```python
from fontTools.ttLib import TTFont
f = TTFont('DSEG7Classic-Bold.ttf')  # 원본
f['hhea'].descent = -240
f['OS/2'].sTypoDescender = -240
f['OS/2'].usWinDescent = 240
# name 테이블에서 'DSEG' 포함 레코드를 'SegClassic RSC' 계열로 치환 (OFL RFN)
f.save('DSEG7Classic-Bold.ttf')
```
