# Android 디바이스 매트릭스 숫자 분석

**생성:** 2026-05-24T04:27:40.3599045+09:00
**총평:** FAIL
**규칙:** 이 파일의 FAIL/WARN은 심각도 하한입니다. 이후 시각 검토에서 더 올릴 수는 있지만 OK로 낮추면 안 됩니다.

| 슬러그 | 모드 | 방향 | 총평 | LCD 클리핑 | 키 크기 | 겹침 | SCI+ 표시 | 키 최소(dp) | LCD 패딩(dp) | 이슈 |
|---|---|---|---|---|---|---|---|---|---|---|
| galaxy_s22_ultra_user | basic | portrait | WARN | PASS | WARN | PASS | PASS | 85.7x61.7 | 8 | 키 간격이 좁습니다: 3.8dp. |
| galaxy_s22_ultra_user | sci | portrait | WARN | PASS | WARN | PASS | PASS | 67.8x44.2 | 8 | 키 최소 크기가 권장 48dp 미만입니다: 가로=67.8dp 세로=44.2dp.<br>키 간격이 좁습니다: 3.8dp. |
| galaxy_s22_ultra_user | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 77x34.7 | 1.9 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=1.9dp.<br>키 최소 크기가 44dp 미만입니다: 가로=77dp 세로=34.7dp. |
| galaxy_s22_ultra_user | sci | landscape | FAIL | FAIL | FAIL | PASS | FAIL | 73.5x35 | 1.9 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=1.9dp.<br>키 최소 크기가 44dp 미만입니다: 가로=73.5dp 세로=35dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
