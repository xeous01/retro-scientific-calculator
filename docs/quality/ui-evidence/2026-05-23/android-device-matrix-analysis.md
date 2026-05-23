# Android 디바이스 매트릭스 숫자 분석

**생성:** 2026-05-23T19:06:27.3829369+09:00
**총평:** FAIL
**규칙:** 이 파일의 FAIL/WARN은 심각도 하한입니다. 이후 시각 검토에서 더 올릴 수는 있지만 OK로 낮추면 안 됩니다.

| 슬러그 | 모드 | 방향 | 총평 | LCD 클리핑 | 키 크기 | 겹침 | SCI+ 표시 | 키 최소(dp) | LCD 패딩(dp) | 이슈 |
|---|---|---|---|---|---|---|---|---|---|---|
| lowend_compact | basic | portrait | PASS | PASS | PASS | PASS | PASS | 73x51 | 8 |  |
| lowend_compact | sci | portrait | FAIL | PASS | FAIL | PASS | PASS | 57.5x37 | 8 | 키 최소 크기가 44dp 미만입니다: 가로=57.5dp 세로=37dp. |
| lowend_compact | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 71.5x20 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=71.5dp 세로=20dp. |
| lowend_compact | sci | landscape | FAIL | FAIL | FAIL | PASS | FAIL | 68x25 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=68dp 세로=25dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| pixel_7a_compact | basic | portrait | PASS | PASS | PASS | PASS | PASS | 73x54.3 | 8 |  |
| pixel_7a_compact | sci | portrait | FAIL | PASS | FAIL | PASS | PASS | 57.3x40.7 | 8 | 키 최소 크기가 44dp 미만입니다: 가로=57.3dp 세로=40.7dp. |
| pixel_7a_compact | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 74x20 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=74dp 세로=20dp. |
| pixel_7a_compact | sci | landscape | FAIL | FAIL | FAIL | PASS | FAIL | 70.3x25 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 최소 크기가 44dp 미만입니다: 가로=70.3dp 세로=25dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| pixel_8_standard | basic | portrait | WARN | PASS | WARN | PASS | PASS | 85.7x69.7 | 8 | 키 간격이 좁습니다: 3.8dp. |
| pixel_8_standard | sci | portrait | WARN | PASS | WARN | PASS | PASS | 67.8x44.2 | 8 | 키 최소 크기가 권장 48dp 미만입니다: 가로=67.8dp 세로=44.2dp.<br>키 간격이 좁습니다: 3.8dp. |
| pixel_8_standard | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 85.7x19.8 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=85.7dp 세로=19.8dp.<br>키 간격이 좁습니다: 3.8dp. |
| pixel_8_standard | sci | landscape | FAIL | FAIL | FAIL | PASS | FAIL | 82.3x35 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=82.3dp 세로=35dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| xperia_1v_long_21x9 | basic | portrait | WARN | PASS | WARN | PASS | PASS | 85.7x76.2 | 8 | 키 간격이 좁습니다: 3.8dp. |
| xperia_1v_long_21x9 | sci | portrait | WARN | PASS | WARN | PASS | PASS | 67.8x44.2 | 8 | 키 최소 크기가 권장 48dp 미만입니다: 가로=67.8dp 세로=44.2dp.<br>키 간격이 좁습니다: 3.8dp. |
| xperia_1v_long_21x9 | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 91x19.8 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=91dp 세로=19.8dp.<br>키 간격이 좁습니다: 3.8dp. |
| xperia_1v_long_21x9 | sci | landscape | FAIL | FAIL | FAIL | PASS | FAIL | 87.2x35 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=87.2dp 세로=35dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| zflip6_cover_square | basic | portrait | FAIL | FAIL | FAIL | PASS | PASS | 32x18.9 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=32dp 세로=18.9dp.<br>키 간격이 좁습니다: 3.7dp. |
| zflip6_cover_square | sci | portrait | FAIL | FAIL | FAIL | PASS | FAIL | 28.3x22 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=28.3dp 세로=22dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| zflip6_cover_square | basic | landscape | FAIL | PASS | FAIL | PASS | PASS | 63x0.5 | 6.8 | 키 최소 크기가 44dp 미만입니다: 가로=63dp 세로=0.5dp. |
| zflip6_cover_square | sci | landscape | FAIL | PASS | FAIL | PASS | FAIL | 63x6.8 | 6.8 | 키 최소 크기가 44dp 미만입니다: 가로=63dp 세로=6.8dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| zfold7_outer_narrow | basic | portrait | WARN | PASS | WARN | PASS | PASS | 77.1x70.9 | 7.4 | 키 간격이 좁습니다: 3.9dp. |
| zfold7_outer_narrow | sci | portrait | WARN | PASS | WARN | PASS | PASS | 60.7x44 | 7.4 | 키 최소 크기가 권장 48dp 미만입니다: 가로=60.7dp 세로=44dp.<br>키 간격이 좁습니다: 3.9dp. |
| zfold7_outer_narrow | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 86.8x19.9 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=86.8dp 세로=19.9dp.<br>키 간격이 좁습니다: 3.9dp. |
| zfold7_outer_narrow | sci | landscape | FAIL | FAIL | FAIL | PASS | FAIL | 83.3x28 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=83.3dp 세로=28dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| zfold7_inner_split | basic | portrait | FAIL | FAIL | WARN | PASS | PASS | 88.6x58.2 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 간격이 좁습니다: 3.9dp. |
| zfold7_inner_split | sci | portrait | FAIL | FAIL | FAIL | PASS | PASS | 69.7x43.6 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 최소 크기가 44dp 미만입니다: 가로=69.7dp 세로=43.6dp.<br>키 간격이 좁습니다: 3.9dp. |
| zfold7_inner_split | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 87.3x32.1 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 최소 크기가 44dp 미만입니다: 가로=87.3dp 세로=32.1dp.<br>키 간격이 좁습니다: 3.9dp. |
| zfold7_inner_split | sci | landscape | FAIL | FAIL | FAIL | PASS | FAIL | 83.9x35.5 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 최소 크기가 44dp 미만입니다: 가로=83.9dp 세로=35.5dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| tab_s9_tablet | basic | portrait | FAIL | FAIL | WARN | PASS | PASS | 99.9x134.9 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 간격이 좁습니다: 3.5dp. |
| tab_s9_tablet | sci | portrait | FAIL | FAIL | FAIL | PASS | PASS | 78.8x43.8 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 최소 크기가 44dp 미만입니다: 가로=78.8dp 세로=43.8dp.<br>키 간격이 좁습니다: 3.5dp. |
| tab_s9_tablet | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 147.2x32.1 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 최소 크기가 44dp 미만입니다: 가로=147.2dp 세로=32.1dp.<br>키 간격이 좁습니다: 3.5dp. |
| tab_s9_tablet | sci | landscape | FAIL | FAIL | WARN | PASS | FAIL | 143.6x45 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>LCD 결과 텍스트가 결과 영역 높이의 90%를 초과합니다: 1.<br>키 최소 크기가 권장 48dp 미만입니다: 가로=143.6dp 세로=45dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| samsung_s24_ultra_dense | basic | portrait | WARN | PASS | WARN | PASS | PASS | 97x81.4 | 7.9 | 키 간격이 좁습니다: 3.8dp. |
| samsung_s24_ultra_dense | sci | portrait | WARN | PASS | WARN | PASS | PASS | 76.7x44 | 7.9 | 키 최소 크기가 권장 48dp 미만입니다: 가로=76.7dp 세로=44dp.<br>키 간격이 좁습니다: 3.8dp. |
| samsung_s24_ultra_dense | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 95x32 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 44dp 미만입니다: 가로=95dp 세로=32dp.<br>키 간격이 좁습니다: 3.8dp. |
| samsung_s24_ultra_dense | sci | landscape | FAIL | FAIL | WARN | PASS | FAIL | 91.6x44 | 0 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=0dp.<br>키 최소 크기가 권장 48dp 미만입니다: 가로=91.6dp 세로=44dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
| galaxy_s22_ultra_user | basic | portrait | WARN | PASS | WARN | PASS | PASS | 85.7x61.7 | 8 | 키 간격이 좁습니다: 3.8dp. |
| galaxy_s22_ultra_user | sci | portrait | WARN | PASS | WARN | PASS | PASS | 67.8x44.2 | 8 | 키 최소 크기가 권장 48dp 미만입니다: 가로=67.8dp 세로=44.2dp.<br>키 간격이 좁습니다: 3.8dp. |
| galaxy_s22_ultra_user | basic | landscape | FAIL | FAIL | FAIL | PASS | PASS | 77x34.7 | 1.9 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=1.9dp.<br>키 최소 크기가 44dp 미만입니다: 가로=77dp 세로=34.7dp. |
| galaxy_s22_ultra_user | sci | landscape | FAIL | FAIL | FAIL | PASS | FAIL | 73.5x35 | 1.9 | LCD 결과 텍스트가 크롭 모서리에 너무 가깝습니다: 패딩=1.9dp.<br>키 최소 크기가 44dp 미만입니다: 가로=73.5dp 세로=35dp.<br>SCI+ 캡쳐에서 과학 키가 너무 적게 보입니다: 0개. |
