# 매뉴얼 → AR 시스템 (필립스 커피머신 프로토타입)

제품 이름 하나를 넣으면 공식 매뉴얼에서 **제품 패키지**(구조화 JSON)를 만들고, 질문에 답하면서 실제 제품의 3D 위치에 AR 콘텐츠를 띄우기 위한 시스템. 제안서(2026 창의자율과제, 「From Product Manuals to AR」)의 ①–⑤ 단계에 대응한다.

## 한 번에 실행

```
.venv\Scripts\python.exe -I tools\run_pipeline.py "필립스 커피머신"
```

등록되지 않은 제품 이름이면 멈추고 모델명을 물어본다(`PRODUCTS` 레지스트리).

## 단계와 파일

| 제안서 단계 | 모듈 | 하는 일 | 사람 손 |
|---|---|---|---|
| ① PDF 분석 | `extract_procedures.py` (구조) | 글꼴 크기·x 위치로 장 > 절차 > 번호 단계 > 기계 반응 | 없음 |
| ② 부품·기능·절차 추출 | `extract_procedures.py` (규칙) | Fig. A/B 목록 → 부품 사전, 명령문 → (주어, 행동, 대상) 트리플, 조건·금지·공간 관계 | 없음 (동사 사전은 코드) |
| ② 지식 | `build_qa_index.py` | 문제 해결 표(문제→원인→해결) 자동 추출, 질문 색인 | 한국어 어휘 사전 |
| ② 근거 | `build_evidence_walkthrough.py` | 사람이 검토한 29단계 80개 트리플 = 정답 세트 + 근거 페이지 | **수작업 (정답)** |
| ③ 콘텐츠 | `build_ar_scene.py`, `build_auto_content.py` | 규칙 C1–C9: 텍스트·그림·하이라이트·화살표·3D 도구·타이머·질문·금지·완료 확인 | 없음 |
| ④ 공간 정합 (오프라인) | `build_product_model.py` | Fig. A/B 지시선 끝점 → 그림 카메라(아핀) 역투영 → 제품 좌표 3D 앵커, 조작부 버튼 배열 | **그림마다 본체 모서리 4점 (총 8번 클릭)** |
| ④ 검증 | `check_crossview.py` | 3D 앵커를 두 그림에 다시 투영해 같은 부품에 놓이는지 확인 | 육안 판정 |
| 패키지 | `build_package.py` | 절차 + 3D 앵커 + 지식 + 콘텐츠 + 지표 → `product_package.json` | 없음 |
| ⑤ 시각화 (웹) | `build_anchor_viewer.py` | three.js 3D 뷰어: 질문 → 답 → AR 단계 | 없음 |
| ⑤ 시각화 (Quest 3) | `export_unity.py`, `unity/Scripts/*.cs` | Unity 좌표 JSON, 모서리 3–5점 정합(Horn 최소제곱), 단계별 콘텐츠 로더 | 기기에서 미검증 |

## 결과 (자동 계산, `product_package.json` → `metrics`)

| 항목 | 결과 | 제안서 목표 |
|---|---|---|
| 자동 추출 절차 | 25개 · 117단계 · 트리플 174개 | ≥ 5 |
| 자동 트리플 정확도 (사람이 만든 80개 기준) | P 0.82 · R 0.77 · **F1 0.79** | — |
| AR 콘텐츠가 있는 부품·기능 | 21개 (사람 검토 5개 작업) | ≥ 5 |
| 자동 절차 단계 중 3D 앵커 콘텐츠가 있는 단계 | 79/117 (68%) | — |
| 자동 콘텐츠 ↔ 사람 검토 콘텐츠의 앵커 일치 (29단계) | P 0.94 · R 0.75 · **F1 0.83** | 자동화 수준 평가 |
| 앵커 콘텐츠의 3D 위치 연결 | 55/55, 추출 신뢰도 ≥ 0.5: 55/55 | 80% (실물 측정 필요) |
| 교차 검증 (두 그림 재투영, 육안) | 14개 중 11개 일치 | — |
| 문제 해결 표 | 16건 자동 추출 | — |
| 질문 응답 | 예시 15문항 모두 첫 답이 맞는 항목 (직접 만든 문항) | — |
| 모서리 정합 오차 (모의, 5 mm 손떨림) | 3점 평균 9.8 mm / 4점 평균 4.4 mm (95% 8 mm) | — |

## 한계 (정직하게)

- **80% 연결 목표는 아직 측정 전**: 지금 수치는 추출기 자신의 신뢰도와 그림 간 일관성이다. 실제 기계에서 Quest 3로 앵커를 찍어 오차를 재야 한다.
- 그림 카메라는 **사람이 고른 모서리 8점**에 의존한다. 물탱크(빠진 상태로 그려짐)·서비스 도어(열린 상태)는 규칙으로 면에 붙였고, 물탱크 높이는 낮게 잡힌다.
- 추출 그룹 하위 부품(레버, PUSH 손잡이 등) 위치는 매뉴얼 문장의 위치 단어("on the side", "in the bottom")와 **추정 크기**로 정했다.
- 화살표 방향은 대부분 "면의 법선" 규칙이다. 그림 속 화살표에서 방향을 뽑는 모듈은 아직 없다 (커피 추출구만 사양의 높이 조절로 위·아래).
- 트리플 추출은 규칙 기반이다 (LLM/VLM 미사용, 설치된 모델 없음). 다른 제품·매뉴얼 형식에는 규칙 조정이 필요하다.
- 질문 응답은 키워드 방식이고, 한국어는 작은 어휘 사전에 의존한다.
- Unity 스크립트는 **컴파일·기기 검증 전**이다. 정합 수식은 Python으로 같은 계산을 재현해 검증했다.

## 웹

- 3D 뷰어: https://taejunson.github.io/assembly-sg-offline-9ab24b3690/coffee-machine/anchor3d.html
- 데이터 구조: https://taejunson.github.io/assembly-sg-offline-9ab24b3690/coffee-machine/ar-scene.html
- 근거 단계별 보기: https://taejunson.github.io/assembly-sg-offline-9ab24b3690/coffee-machine/evidence.html

## 추가: 제품 사진 단계 (A2b, 2026-12-11)

- `tools/photo_stage.py` (.venv): 공식 제품 사진(EP1220/04) → 흰 배경 윤곽 → 정면 mm 좌표(몸통 폭 246 mm), RapidOCR로 버튼 글자·PHILIPS 로고, 조작부 확대 → 정면 닮음 변환(잔차 0.17 px). 그림 기반 앵커와 10–17 mm 차이.
- `tools/recon_triposr.py` + `tools/align_recon.py` (.venv3d = sam2 conda env의 torch를 빌린 venv, TripoSR는 `third_party/TripoSR`, torchmcubes → PyMCubes로 교체): 대각선 사진 1장 → 메시 (RTX 5090 추론 1.7 s), z-위 규칙 + 컵 위치로 방향, 사양표 크기로 축별 스케일, 정면 윤곽 IoU 0.957. 앵커를 복원 표면에 광선 투사로 붙이면 조작부 버튼이 상자 앞면보다 5–7 cm 안쪽.
- 웹: `web_offline/coffee-machine/photo.html` (사진 원본 미게시, 마스크·좌표·색 없는 메시만).
